using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 게임 이벤트를 듣고 <see cref="SoundCatalog"/>의 효과음·BGM을 낸다. 규칙은 docs/sound-style-guide.md.
/// </summary>
/// <remarks>
/// 판정·상태는 바꾸지 않고 듣기만 한다. 음량은 <see cref="SoundVolume"/>(효과음·BGM)에 카탈로그의 음량 순서를 곱한다.
/// 지연 재생은 실제 시간(<c>WaitForSecondsRealtime</c>)이라 판매·일시정지로 시간이 멈춰도 소리는 난다.
/// </remarks>
public class SoundPlayer : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private Dropper dropper;
    [SerializeField] private SoundCatalog catalog;
    [Tooltip("웨딩케이크 배달 연출 (앞발이 케이크를 잡을 때 멍멍)")]
    [SerializeField] private DeliveryButtonView delivery;
    [Tooltip("특수 이벤트 알림 (#89). 글씨가 뜰 때 알림 효과음을 낸다")]
    [SerializeField] private EventAnnouncer announcer;
    [Tooltip("앞발 드래그 (#89). 앞발이 조각을 잡을 때 강아지 \"멍멍\"")]
    [SerializeField] private PieceDragController pieceDrag;
    [Tooltip("생쥐를 짓밟는 순간 쿵 소리 (#91). 없어도 된다")]
    [SerializeField] private MouseRaid mouseRaid;
    [Tooltip("주문 완료 연출 (#24). 있으면 판매음·새 주문음을 조각이 카드에 다 담길 때(손님이 받아 감)에 맞춘다")]
    [SerializeField] private OrderCardsView orderCards;
    [Tooltip("효과음 동시 재생 수")]
    [SerializeField] private int voices = 16;
    [Tooltip("공통 클릭음을 붙이지 않는 버튼 (자기 소리가 따로 있는 버튼: 주문 카드·판매·배달·일시정지·계속하기)")]
    [SerializeField] private Button[] silentButtons = new Button[0];

    // 플레이 중 스크립트가 다시 컴파일되면 직렬화되지 않는 필드(소스 목록·클릭음 버튼 목록 등)는 비고
    // Awake·Start는 다시 불리지 않는다. OnEnable에서 EnsureSources·RegisterButtonClicks로 다시 채운다.
    // 붙여 둔 AudioSource 컴포넌트는 남아 있으므로 새로 붙이지 않고 다시 모은다.
    private readonly List<AudioSource> sfxSources = new List<AudioSource>();
    private AudioSource bgmSource;
    private int nextVoice;
    private float bgmDuck = 1f;
    private Coroutine duckRoutine;

    // 같은 클립 개수 제한: 클립별 최근 재생 시각.
    private readonly Dictionary<AudioClip, List<float>> recentPlays = new Dictionary<AudioClip, List<float>>();

    // 경계선 경고 반복.
    private float nextWarningTime;

    // 판매 상태 비교용.
    private int lastSellingSlot = -1;
    private int lastSelectedCount;
    private bool lastCanSell;
    private bool soldJustNow;

    // 주문 시간 임박: 이미 재촉한 주문.
    private readonly HashSet<CustomerOrder> hurried = new HashSet<CustomerOrder>();

    private GameManager.GameState lastState;
    private readonly List<Button> clickButtons = new List<Button>();

    private void Awake()
    {
        EnsureSources();
    }

    // 효과음 소스 voices개와 BGM 소스 하나를 둔다. 이미 붙어 있는 소스(플레이 중 재컴파일 전)가 있으면 다시 모으고,
    // 모자란 만큼만 새로 붙인다. BGM 소스는 loop가 켜진 소스다.
    private void EnsureSources()
    {
        if (bgmSource != null && sfxSources.Count >= voices) return;

        var existing = GetComponents<AudioSource>();
        if (bgmSource == null) bgmSource = System.Array.Find(existing, s => s.loop);
        if (bgmSource == null)
        {
            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.playOnAwake = false;
            bgmSource.loop = true;
            bgmSource.ignoreListenerPause = true;
        }

        sfxSources.Clear();
        foreach (var source in existing)
        {
            if (source != bgmSource) sfxSources.Add(source);
        }
        while (sfxSources.Count < voices)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.ignoreListenerPause = true;
            sfxSources.Add(source);
        }
        nextVoice = 0;
    }

    private void OnEnable()
    {
        EnsureSources();
        RegisterButtonClicks();
        SoundVolume.Changed += OnVolumeChanged;
        if (dropper != null) dropper.Dropped += OnDropped;
        if (delivery != null) delivery.PawGrabbed += OnPawGrabbed;
        if (announcer != null) announcer.Announced += OnEventAnnounced;
        if (pieceDrag != null) pieceDrag.PawGrabbed += OnPawGrabbed;
        if (mouseRaid != null) mouseRaid.Stomped += OnMouseStomped;
        if (orderCards != null) orderCards.OrderHandedOver += OnOrderHandedOver;
        if (game == null) return;
        game.Merged += OnMerged;
        game.WhipCreamChanged += OnWhipCreamChanged;
        game.DoughBaked += OnDoughBaked;
        game.PieceImpact += OnPieceImpact;
        game.StateChanged += OnStateChanged;
        game.SellingChanged += OnSellingChanged;
        game.OrderCompleted += OnOrderCompleted;
        game.OrderFailed += OnOrderFailed;
        game.HeartLost += OnHeartLost;
        game.Delivered += OnDelivered;
        game.Restarted += OnRestarted;
    }

    private void OnDisable()
    {
        SoundVolume.Changed -= OnVolumeChanged;
        if (dropper != null) dropper.Dropped -= OnDropped;
        if (delivery != null) delivery.PawGrabbed -= OnPawGrabbed;
        if (announcer != null) announcer.Announced -= OnEventAnnounced;
        if (pieceDrag != null) pieceDrag.PawGrabbed -= OnPawGrabbed;
        if (mouseRaid != null) mouseRaid.Stomped -= OnMouseStomped;
        if (orderCards != null) orderCards.OrderHandedOver -= OnOrderHandedOver;
        foreach (var button in clickButtons) if (button != null) button.onClick.RemoveListener(OnButtonClicked);
        clickButtons.Clear();
        if (game == null) return;
        game.Merged -= OnMerged;
        game.WhipCreamChanged -= OnWhipCreamChanged;
        game.DoughBaked -= OnDoughBaked;
        game.PieceImpact -= OnPieceImpact;
        game.StateChanged -= OnStateChanged;
        game.SellingChanged -= OnSellingChanged;
        game.OrderCompleted -= OnOrderCompleted;
        game.OrderFailed -= OnOrderFailed;
        game.HeartLost -= OnHeartLost;
        game.Delivered -= OnDelivered;
        game.Restarted -= OnRestarted;
    }

    private void Start()
    {
        if (game != null) lastState = game.State;
        RefreshBgm();
    }

    // 씬의 모든 버튼(꺼진 것 포함)에 공통 클릭음. 자기 소리가 있는 버튼은 뺀다.
    // OnEnable마다 붙이고 OnDisable에서 뗀다 (플레이 중 재컴파일은 OnDisable → OnEnable만 다시 부른다).
    private void RegisterButtonClicks()
    {
        var silent = new HashSet<Button>(silentButtons);
        foreach (var button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (silent.Contains(button)) continue;
            button.onClick.RemoveListener(OnButtonClicked);
            button.onClick.AddListener(OnButtonClicked);
            clickButtons.Add(button);
        }
    }

    private void Update()
    {
        if (game == null || catalog == null) return;
        UpdateDeadLineWarning();
        UpdateOrderHurry();
    }

    // ── 재생 ─────────────────────────────────────────────

    /// <summary>효과음 하나를 낸다. pitch는 칩 클립에만 적용한다 (겹치는 실제 소리는 원래 피치).</summary>
    public void Play(SoundCatalog.Sfx sfx, float pitch = 1f, float volumeScale = 1f)
    {
        if (sfx == null || sfx.IsEmpty || catalog == null) return;
        float volume = SoundVolume.Sfx * catalog.VolumeOf(sfx.priority) * sfx.volume * volumeScale;
        if (volume <= 0f) return;
        if (sfx.clip != null && !AllowPlay(sfx.clip)) return;
        if (sfx.clip != null) PlayClip(sfx.clip, volume, pitch);
        if (sfx.layer != null) PlayClip(sfx.layer, volume * sfx.layerVolume, 1f);
    }

    private void PlayClip(AudioClip clip, float volume, float pitch)
    {
        // 쉬는 소스를 먼저 찾고, 없으면 돌아가며 가장 오래된 것을 빼앗는다.
        AudioSource source = null;
        for (int i = 0; i < sfxSources.Count; i++)
        {
            var candidate = sfxSources[(nextVoice + i) % sfxSources.Count];
            if (!candidate.isPlaying) { source = candidate; break; }
        }
        if (source == null) source = sfxSources[nextVoice];
        nextVoice = (sfxSources.IndexOf(source) + 1) % sfxSources.Count;

        source.Stop();
        source.clip = clip;
        source.volume = volume;
        source.pitch = pitch;
        source.Play();
    }

    // 같은 클립이 sameClipWindow 안에 maxSameClip개를 넘으면 생략.
    private bool AllowPlay(AudioClip clip)
    {
        float now = Time.unscaledTime;
        if (!recentPlays.TryGetValue(clip, out var times))
        {
            times = new List<float>();
            recentPlays[clip] = times;
        }
        times.RemoveAll(t => now - t > catalog.sameClipWindow);
        if (times.Count >= catalog.maxSameClip) return false;
        times.Add(now);
        return true;
    }

    private void PlayLater(SoundCatalog.Sfx sfx, float delay) => StartCoroutine(PlayAfter(sfx, delay));

    private IEnumerator PlayAfter(SoundCatalog.Sfx sfx, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        Play(sfx);
    }

    // ── BGM ──────────────────────────────────────────────

    private AudioClip CurrentBgm()
    {
        if (catalog == null || game == null) return null;
        if (!game.HasStarted) return catalog.menuBgm;
        if (game.ReputationEnabled && catalog.shopBgm != null) return catalog.shopBgm;
        return catalog.classicBgm;
    }

    // 영업 모드는 같은 곡을 빠르게 (shopBgmPitch).
    private float CurrentBgmPitch() =>
        catalog != null && game != null && game.HasStarted && game.ReputationEnabled ? catalog.shopBgmPitch : 1f;

    private void RefreshBgm()
    {
        var clip = CurrentBgm();
        ApplyBgmVolume();
        bgmSource.pitch = CurrentBgmPitch();
        if (bgmSource.clip == clip && (clip == null || bgmSource.isPlaying)) return;
        bgmSource.clip = clip;
        if (clip != null) bgmSource.Play();
        else bgmSource.Stop();
    }

    private void ApplyBgmVolume()
    {
        if (catalog == null) return;
        bgmSource.volume = SoundVolume.Bgm * catalog.bgmVolume * bgmDuck;
    }

    // 웨딩케이크 팡파레 동안만 BGM을 낮췄다가 되돌린다 (BGM이 게임 상황에 반응하는 유일한 예외).
    private IEnumerator DuckBgm(float duration)
    {
        const float fade = 0.15f;
        for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
        {
            bgmDuck = Mathf.Lerp(1f, catalog.fanfareDuck, t / fade);
            ApplyBgmVolume();
            yield return null;
        }
        bgmDuck = catalog.fanfareDuck;
        ApplyBgmVolume();
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, duration - fade));
        for (float t = 0f; t < fade * 3f; t += Time.unscaledDeltaTime)
        {
            bgmDuck = Mathf.Lerp(catalog.fanfareDuck, 1f, t / (fade * 3f));
            ApplyBgmVolume();
            yield return null;
        }
        bgmDuck = 1f;
        ApplyBgmVolume();
        duckRoutine = null;
    }

    private void OnVolumeChanged(SoundVolume.Channel channel, float value)
    {
        if (channel == SoundVolume.Channel.Bgm) ApplyBgmVolume();
    }

    // ── 반복 판정 ────────────────────────────────────────

    // 경계선 위에서 시간이 쌓이는 동안 "삐"를 반복한다. 게이지가 찰수록 간격이 짧다.
    // 판정이 멈춘 동안(판매 중, 일시정지, 하트 잃은 뒤 유예, 유예 중인 조각만 있음)은 울리지 않는다.
    private void UpdateDeadLineWarning()
    {
        bool counting = game.IsPlaying && !game.InHeartLossGrace
            && game.DeadLineStatus == DeadLineJudge.LineStatus.Counting;
        if (!counting)
        {
            nextWarningTime = 0f;
            return;
        }
        if (Time.time < nextWarningTime) return;
        Play(catalog.deadLineWarning);
        float interval = Mathf.Lerp(catalog.warningIntervalMax, catalog.warningIntervalMin, game.DeadLineProgress);
        nextWarningTime = Time.time + interval;
    }

    // 주문 남은 시간이 orderHurrySeconds 아래로 처음 떨어질 때 한 번 재촉한다.
    private void UpdateOrderHurry()
    {
        if (!game.OrdersEnabled || !game.IsPlaying) return;
        foreach (var order in game.Orders)
        {
            if (order.Remaining > catalog.orderHurrySeconds || order.Remaining <= 0f) continue;
            if (order.TimeLimit <= catalog.orderHurrySeconds) continue;
            if (hurried.Add(order)) Play(catalog.orderHurry);
        }
    }

    // ── 이벤트 ───────────────────────────────────────────

    private void OnDropped(DropSpec spec)
    {
        float pitch = 1f + Random.Range(-catalog.dropPitchJitter, catalog.dropPitchJitter);
        float volume = 1f - Random.Range(0f, catalog.dropVolumeJitter);
        Play(catalog.drop, pitch, volume);
    }

    // 충돌: 약한 접촉은 무시, 세게 부딪힐수록 크게, 큰 조각일수록 낮게.
    private void OnPieceImpact(Piece piece, float speed)
    {
        if (speed < catalog.impactMinSpeed || game.Config == null) return;
        float strength = Mathf.InverseLerp(catalog.impactMinSpeed, catalog.impactMaxSpeed, speed);
        float volume = Mathf.Lerp(catalog.impactMinVolume, 1f, strength);
        float smallest = game.Config.RadiusOf(DropSpec.Normal(0));
        float largest = game.Config.RadiusOf(DropSpec.Normal(game.Config.MaxTier));
        float size = Mathf.InverseLerp(smallest, largest, piece.Radius);
        Play(catalog.impact, Mathf.Lerp(catalog.impactPitchSmall, catalog.impactPitchLarge, size), volume);
    }

    private void OnMerged(int tier, bool fromDough, Vector2 position)
    {
        if (fromDough)
        {
            Play(catalog.doughPie);
            return;
        }
        if (game.Config != null && tier == game.Config.MaxTier)
        {
            Play(catalog.weddingFanfare);
            var clip = catalog.weddingFanfare.clip;
            if (clip != null)
            {
                if (duckRoutine != null) StopCoroutine(duckRoutine);
                duckRoutine = StartCoroutine(DuckBgm(clip.length));
            }
            return;
        }
        Play(catalog.merge, SoundCatalog.MergePitch(tier));
    }

    // 강아지 발이 생쥐를 내리친다: 출몰 때와 같은 생쥐 효과음 + 낮고 무거운 쿵 + 멍
    private void OnMouseStomped()
    {
        Play(catalog.alertMouse);
        Play(catalog.impact, 0.55f, 1f);
        PlayLater(catalog.dogBark, 0.12f);
    }

    private void OnWhipCreamChanged(int tier) => Play(catalog.whipCream);

    private void OnDoughBaked(int tier, Vector2 position)
    {
        Play(catalog.ovenDing);
        Play(catalog.BakePuffOf(tier));
    }

    private void OnStateChanged(GameManager.GameState state)
    {
        var previous = lastState;
        lastState = state;

        if (state == GameManager.GameState.Paused) Play(catalog.pauseOpen);
        else if (previous == GameManager.GameState.Paused && state == GameManager.GameState.Playing) Play(catalog.pauseClose);

        if (state == GameManager.GameState.GameOver)
        {
            Play(game.ReputationEnabled ? catalog.shopClosed : catalog.gameOver);
            if (game.IsNewRecord) PlayLater(catalog.newRecord, catalog.newRecordDelay);
        }

        RefreshBgm();
    }

    // 판매 상태를 직전과 비교해 시작·취소·고름·해제·준비 소리를 고른다.
    private void OnSellingChanged()
    {
        int slot = game.SellingSlot;
        int count = game.SelectedPieces.Count;
        bool canSell = game.CanSell;

        if (slot >= 0 && slot != lastSellingSlot) Play(catalog.sellStart);
        else if (slot < 0 && lastSellingSlot >= 0)
        {
            if (!soldJustNow) Play(catalog.sellCancel);
        }
        else if (slot >= 0)
        {
            if (count > lastSelectedCount) Play(canSell && !lastCanSell ? catalog.sellReady : catalog.pieceSelect);
            else if (count < lastSelectedCount) Play(catalog.pieceDeselect);
        }

        lastSellingSlot = slot;
        lastSelectedCount = count;
        lastCanSell = canSell;
        soldJustNow = false;
    }

    private void OnOrderCompleted(int slot, CustomerOrder order, int bonus)
    {
        soldJustNow = true;
        if (orderCards != null) return; // 손님이 받아 갈 때 (OnOrderHandedOver)
        OnOrderHandedOver();
    }

    private void OnOrderHandedOver()
    {
        Play(catalog.sold);
        PlayLater(catalog.newOrder, catalog.newOrderDelay);
    }

    // 주문 실패에는 따로 소리가 없다. 하트 감소음이 알린다 (HeartLost). 새 주문 딩동만 뒤따른다.
    private void OnOrderFailed(int slot, CustomerOrder order) => PlayLater(catalog.newOrder, catalog.newOrderDelay);

    private void OnHeartLost(GameManager.HeartLossCause cause, int hearts) => Play(catalog.heartLost);

    private void OnPawGrabbed() => Play(catalog.dogBark);

    private void OnEventAnnounced(EventAlert alert) => Play(catalog.AlertOf(alert));

    private void OnDelivered(int score, bool heart)
    {
        Play(catalog.delivered);
        if (heart) PlayLater(catalog.heartGained, catalog.heartAfterDeliveryDelay);
    }

    private void OnRestarted()
    {
        hurried.Clear();
        nextWarningTime = 0f;
        lastSellingSlot = -1;
        lastSelectedCount = 0;
        lastCanSell = false;
        soldJustNow = false;
        // 영업 모드는 판을 시작할 때마다 가게 문을 연다.
        if (game.ReputationEnabled) Play(catalog.shopBell);
        RefreshBgm();
    }

    private void OnButtonClicked() => Play(catalog.button);
}

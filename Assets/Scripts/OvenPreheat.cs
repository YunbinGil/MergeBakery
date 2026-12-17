using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 액티브 스킬 "오븐 예열" (#93, 규칙 세트에서 켠다: 클래식·영업). 판의 도넛~홀케이크 하나를 강아지 앞발로 오븐에 넣으면
/// 예열이 시작되고, 예열이 끝나는 순간 판의 굽기 전 반죽이 모두 바로 구워진다.
/// 오븐 표시는 <see cref="OvenView"/>, 시간은 <see cref="EventTimers"/>(게임 시간), 앞발 드래그는 <see cref="PieceDragController"/>가 맡는다.
/// </summary>
/// <remarks>
/// 켜기: 켤 수 있을 때(오븐이 평소 상태 = 고장 아님·예열 중 아님·쿨다운 아님)만 해당 조각이 빛나고 집을 수 있다.
/// 넣은 조각은 점수 없이 사라진다. 예열 시간은 넣은 단계로 정해진다 (<see cref="RuleSet.PreheatTimeOf"/>: 도넛 12·머핀 9·파이 6·홀케이크 3초).
/// 풀무질: 예열 중에만 오븐 옆에 풀무가 나타나고, 누를 때마다 <see cref="RuleSet.BellowsCut"/>초씩 줄어든다.
/// 줄일 수 있는 총량은 원래 예열 시간의 <see cref="RuleSet.BellowsMaxCutRatio"/>까지. 풀무질은 시간을 멈추지 않는다.
/// 완료: <see cref="RuleSet.PreheatBakeDuration"/>(5초) 동안 반죽이 바로 구워진다 (<see cref="GameManager.SetInstantBaking"/>: 판의 반죽도, 새로 나오는 반죽도.
/// 발현 가중치는 평소대로). 그게 끝나면 쿨다운(<see cref="RuleSet.PreheatCooldown"/>)에 들어간다.
/// 오븐이 고장 나면 예열은 취소되고 (넣은 디저트는 돌려받지 않음) 고장 중엔 켤 수 없다. 쿨다운은 고장과 상관없이 계속 흐른다.
/// 앞발 드래그 필터는 고장 때만 <see cref="OvenBreakdown"/>이 쥔다: 고장이 나면 그쪽이 덮어쓰고, 수리되어 평소로 돌아오면 여기서 다시 건다.
/// </remarks>
public class OvenPreheat : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private OvenView oven;
    [SerializeField] private Camera worldCamera;
    [Tooltip("Gameplay/Aim (포인터 위치)")]
    [SerializeField] private InputActionReference pointAction;
    [Tooltip("Gameplay/Drop (풀무를 누른다)")]
    [SerializeField] private InputActionReference clickAction;

    [Header("게이지 색 (오븐 아래 게이지)")]
    [Tooltip("예열: 남은 시간이 줄어드는 게이지")]
    [SerializeField] private Color preheatGaugeColor = new Color32(0xE8, 0x50, 0x3A, 0xFF);
    [Tooltip("예열 후 바로 굽기: 남은 시간이 줄어드는 게이지")]
    [SerializeField] private Color bakeGaugeColor = new Color32(0xD9, 0xA4, 0x41, 0xFF);

    [Header("풀무 (예열 중에만 보임)")]
    [SerializeField] private SpriteRenderer bellows;
    [Tooltip("그림 둘레로 얼마나 넓게 누르는 자리로 칠지 (월드 단위)")]
    [SerializeField, Min(0f)] private float bellowsMargin = 0.25f;
    [Tooltip("누를 때 풀무가 찌그러지는 가로 배율")]
    [SerializeField, Range(0.3f, 1f)] private float pumpSquash = 0.8f;
    [SerializeField, Min(0.01f)] private float pumpDuration = 0.12f;

    private int preheatTimer;
    private int cooldownTimer;
    private int bakeTimer;
    private float pumpTime = -1f;
    private Vector3 bellowsScale = Vector3.one;
    private bool scaleCaptured;

    /// <summary>예열 중인지.</summary>
    public bool IsPreheating { get; private set; }
    /// <summary>예열이 끝나 반죽이 바로 구워지는 중인지.</summary>
    public bool IsInstantBaking { get; private set; }
    /// <summary>바로 굽기가 끝날 때까지 남은 게임 시간(초). 바로 굽기 중이 아니면 -1.</summary>
    public float InstantBakeRemaining => IsInstantBaking ? game.Timers.RemainingOf(bakeTimer) : -1f;
    /// <summary>쿨다운 중인지.</summary>
    public bool IsCoolingDown { get; private set; }
    /// <summary>이번 예열의 원래 시간(초). 예열 중이 아니면 0.</summary>
    public float PreheatTotal { get; private set; }
    /// <summary>이번 예열에서 풀무로 줄인 시간(초).</summary>
    public float CutSoFar { get; private set; }
    /// <summary>이번 판의 규칙이 오븐 예열을 켰는지.</summary>
    public bool IsEnabledByRules => game != null && game.Rules != null && game.Rules.OvenPreheat;
    /// <summary>예열이 끝날 때까지 남은 게임 시간(초). 예열 중이 아니면 -1.</summary>
    public float PreheatRemaining => IsPreheating ? game.Timers.RemainingOf(preheatTimer) : -1f;
    /// <summary>쿨다운이 끝날 때까지 남은 게임 시간(초). 쿨다운 중이 아니면 -1.</summary>
    public float CooldownRemaining => IsCoolingDown ? game.Timers.RemainingOf(cooldownTimer) : -1f;
    /// <summary>지금 예열을 켤 수 있는지: 규칙이 켜져 있고, 고장·예열 중·쿨다운이 아니다.</summary>
    public bool CanStart => IsEnabledByRules && game.IsPlaying && !IsPreheating && !IsInstantBaking && !IsCoolingDown && oven.State == OvenState.Normal;
    /// <summary>풀무가 지금 화면에 보이는지.</summary>
    public bool IsBellowsShown => bellows != null && bellows.gameObject.activeSelf;

    private void OnEnable()
    {
        if (game == null) return;
        game.Restarted += OnRestarted;
        game.PieceDragEnded += OnPieceDragEnded;
        if (oven != null) oven.StateChanged += OnOvenStateChanged;
        if (clickAction != null) clickAction.action.performed += OnClick;
        if (IsEnabledByRules) InstallFilter();
        RefreshBellows();
    }

    private void OnDisable()
    {
        if (game == null) return;
        game.Restarted -= OnRestarted;
        game.PieceDragEnded -= OnPieceDragEnded;
        if (oven != null) oven.StateChanged -= OnOvenStateChanged;
        if (clickAction != null) clickAction.action.performed -= OnClick;
    }

    /// <summary>이 조각을 앞발로 집어 오븐에 넣어 예열을 켤 수 있는지: 지금 켤 수 있고, 예열 시간이 정해진 단계의 일반 조각.</summary>
    public bool IsStarter(Piece piece) =>
        piece != null && piece.Kind == PieceKind.Normal && CanStart && game.Rules.PreheatTimeOf(piece.Tier) > 0f;

    /// <summary>화면 위치가 지금 보이는 풀무 위인지. Dropper가 이 클릭을 드롭으로 쓰지 않으려고 본다.</summary>
    public bool IsBellowsAt(Vector2 screenPosition) =>
        IsPreheating && worldCamera != null && BellowsContains(worldCamera.ScreenToWorldPoint(screenPosition));

    /// <summary>
    /// tier 단계의 디저트를 넣은 것으로 예열을 켠다 (앞발이 오븐에 넣으면 불리고, 테스트·스크립트용으로도 쓴다).
    /// 지금 켤 수 없거나 그 단계로는 켤 수 없으면 false.
    /// </summary>
    public bool Begin(int tier)
    {
        if (!CanStart) return false;
        float time = game.Rules.PreheatTimeOf(tier);
        if (time <= 0f) return false;

        IsPreheating = true;
        PreheatTotal = time;
        CutSoFar = 0f;
        preheatTimer = game.Timers.After(time, Complete);
        oven.SetState(OvenState.Preheating);
        RefreshBellows();
        return true;
    }

    /// <summary>
    /// 풀무를 한 번 누른다 (클릭이 부르고, 테스트·스크립트용으로도 쓴다). 예열 중이 아니거나 줄일 수 있는 총량을 다 썼으면 false.
    /// 시간은 멈추지 않는다.
    /// </summary>
    public bool Pump()
    {
        if (!IsPreheating) return false;
        pumpTime = 0f;
        float room = PreheatTotal * game.Rules.BellowsMaxCutRatio - CutSoFar;
        float cut = Mathf.Min(game.Rules.BellowsCut, room);
        if (cut <= 0.0001f) return false;
        CutSoFar += cut;
        game.Timers.Reduce(preheatTimer, cut);
        return true;
    }

    /// <summary>예열을 취소한다 (고장·테스트·스크립트용). 예열 중이 아니면 false. 넣은 디저트는 돌려받지 않고 쿨다운도 없다.</summary>
    public bool Cancel()
    {
        if (!IsPreheating) return false;
        game.Timers.Cancel(preheatTimer);
        IsPreheating = false;
        PreheatTotal = CutSoFar = 0f;
        RefreshBellows();
        if (oven.State == OvenState.Preheating) oven.SetState(OvenState.Normal);
        return true;
    }

    // 예열이 끝났다: 잠시 반죽이 바로 구워지고, 그 뒤 쿨다운에 들어간다.
    private void Complete()
    {
        if (!IsPreheating) return;
        IsPreheating = false;
        PreheatTotal = CutSoFar = 0f;
        RefreshBellows();

        float burst = game.Rules.PreheatBakeDuration;
        if (burst <= 0f)
        {
            game.BakeAllDoughNow();
            StartCooldown();
            return;
        }
        IsInstantBaking = true;
        game.SetInstantBaking(true);
        game.BakeAllDoughNow();
        bakeTimer = game.Timers.After(burst, EndInstantBaking);
    }

    private void EndInstantBaking()
    {
        if (!IsInstantBaking) return;
        IsInstantBaking = false;
        game.SetInstantBaking(false);
        StartCooldown();
    }

    private void StartCooldown()
    {
        float cooldown = game.Rules.PreheatCooldown;
        if (cooldown > 0f)
        {
            IsCoolingDown = true;
            cooldownTimer = game.Timers.After(cooldown, EndCooldown);
            oven.SetState(OvenState.Cooldown);
        }
        else oven.SetState(OvenState.Normal);
    }

    private void EndCooldown()
    {
        IsCoolingDown = false;
        if (oven.State == OvenState.Cooldown) oven.SetState(OvenState.Normal);
    }

    private void OnRestarted()
    {
        IsPreheating = false;
        IsInstantBaking = false;
        IsCoolingDown = false;
        PreheatTotal = CutSoFar = 0f;
        preheatTimer = cooldownTimer = bakeTimer = 0;
        RefreshBellows();
        if (oven != null)
        {
            oven.SetStatusText(string.Empty);
            oven.SetCooldownOverlay(0f);
        }
        if (IsEnabledByRules) InstallFilter();
    }

    private void OnPieceDragEnded(Piece piece, bool inOven)
    {
        if (inOven && IsStarter(piece)) Begin(piece.Tier);
    }

    private void OnOvenStateChanged(OvenState state)
    {
        if (!IsEnabledByRules) return;
        if (state == OvenState.Broken)
        {
            // 고장: 예열은 취소된다 (넣은 디저트는 돌려받지 않는다). 드래그 필터는 고장 이벤트가 쥔다.
            if (IsPreheating)
            {
                game.Timers.Cancel(preheatTimer);
                IsPreheating = false;
                PreheatTotal = CutSoFar = 0f;
                RefreshBellows();
            }
            // 바로 굽기 중이었다면 거기서 끝내고 쿨다운을 시작한다.
            if (IsInstantBaking)
            {
                game.Timers.Cancel(bakeTimer);
                IsInstantBaking = false;
                game.SetInstantBaking(false);
                IsCoolingDown = true;
                cooldownTimer = game.Timers.After(game.Rules.PreheatCooldown, EndCooldown);
            }
            return;
        }
        // 수리되어 평소로 돌아왔는데 쿨다운이 남았으면 쿨다운으로 돌아간다.
        if (state == OvenState.Normal && IsCoolingDown)
        {
            oven.SetState(OvenState.Cooldown);
            return;
        }
        InstallFilter();
    }

    // 앞발로 집을 수 있는 조각의 조건. 켤 수 없을 땐 IsStarter가 false라 아무것도 빛나지 않는다.
    private void InstallFilter() => game.SetDragFilter(IsStarter);

    private void RefreshBellows()
    {
        if (bellows == null) return;
        if (bellows.gameObject.activeSelf != IsPreheating) bellows.gameObject.SetActive(IsPreheating);
        pumpTime = -1f;
        if (!scaleCaptured) { bellowsScale = bellows.transform.localScale; scaleCaptured = true; }
        bellows.transform.localScale = bellowsScale;
    }

    private bool BellowsContains(Vector2 world)
    {
        if (bellows == null) return false;
        var b = bellows.bounds;
        b.Expand(new Vector3(bellowsMargin * 2f, bellowsMargin * 2f, 0f));
        return world.x >= b.min.x && world.x <= b.max.x && world.y >= b.min.y && world.y <= b.max.y;
    }

    private void OnClick(InputAction.CallbackContext _)
    {
        if (!IsPreheating || !game.IsPlaying || worldCamera == null) return;
        Vector2 screen = pointAction.action.ReadValue<Vector2>();
        if (UiPointer.IsOverUi(screen)) return;
        if (BellowsContains(worldCamera.ScreenToWorldPoint(screen))) Pump();
    }

    private void Update()
    {
        if (oven == null || game == null) return;

        // 글자(초)와 게이지. 예열은 줄어들고(풀무로 줄일 수 있는 끝에 표시), 바로 굽기도 줄어들며, 쿨다운은 차오른다.
        if (IsPreheating)
        {
            float remaining = Mathf.Max(0f, PreheatRemaining);
            oven.SetStatusText("HEAT " + Mathf.CeilToInt(remaining) + "s");
            oven.SetGauge(PreheatTotal > 0f ? remaining / PreheatTotal : 0f, preheatGaugeColor, 1f - game.Rules.BellowsMaxCutRatio);
        }
        else if (IsInstantBaking)
        {
            float remaining = Mathf.Max(0f, InstantBakeRemaining);
            float total = Mathf.Max(0.01f, game.Rules.PreheatBakeDuration);
            oven.SetStatusText("BAKE " + Mathf.CeilToInt(remaining) + "s");
            oven.SetGauge(remaining / total, bakeGaugeColor);
        }
        else if (IsCoolingDown)
        {
            float remaining = Mathf.Max(0f, CooldownRemaining);
            float total = Mathf.Max(0.01f, game.Rules.PreheatCooldown);
            oven.SetStatusText("COOL " + Mathf.CeilToInt(remaining) + "s");
            oven.HideGauge();
            oven.SetCooldownOverlay(remaining / total);   // 푸른 막이 12시부터 시계 방향으로 걷힌다
        }
        else
        {
            oven.SetStatusText(string.Empty);
            oven.HideGauge();
        }
        if (!IsCoolingDown) oven.SetCooldownOverlay(0f);

        // 풀무 누름: 가로로 찌그러졌다 돌아온다 (실제 시간).
        if (bellows != null && pumpTime >= 0f)
        {
            pumpTime += game.IsPaused ? 0f : Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(pumpTime / pumpDuration);
            float squash = Mathf.Lerp(pumpSquash, 1f, k);
            bellows.transform.localScale = new Vector3(bellowsScale.x * squash, bellowsScale.y, bellowsScale.z);
            if (k >= 1f) pumpTime = -1f;
        }
    }
}

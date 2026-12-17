using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 보상 이벤트 "휘핑 소나기" (#92, 규칙 세트에서 켠다: 영업). 판매(주문 완료)를 6건 할 때마다 한 번, 판 위 무작위 자리에서
/// 휘핑크림 4개가 5초에 걸쳐 하나씩 떨어진다. 배달은 세지 않는다.
/// 주문 목록 리본 옆 원형 게이지가 판매마다 1/6씩 360도로 차오르고, 꽉 차면 반짝이며 소나기가 시작되고 게이지는 비워진다.
/// 알림은 <see cref="EventAnnouncer"/>(글씨 "휘핑 소나기!"·밝은 효과음), 시간은 <see cref="EventTimers"/>(게임 시간)를 쓴다.
/// </summary>
/// <remarks>
/// 소나기 중에도 플레이어 드롭은 평소대로 이어진다. 떨어진 휘핑크림은 드롭으로 나온 휘핑크림과 같은 일반 규칙을 따른다.
/// 판매 중·일시정지·앞발 드래그·온도 맞추기처럼 게임 시간이 멈출 때는 소나기도 멈춘다. 판이 끝나거나 다시 시작하면 진행도와 소나기를 지운다.
/// 소나기 중에 6건을 또 채워도 소나기를 겹치지 않고 진행도만 쌓아 두었다가 끝난 뒤 시작한다.
/// 수치는 규칙 세트(RuleSet 인스펙터)에, 게이지 그림과 떨어지는 자리는 이 컴포넌트에 있다.
/// </remarks>
public class WhipShower : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private EventAnnouncer announcer;

    [Header("게이지 (HUD 캔버스, 주문 목록 리본 옆. 영업 모드에서만 보인다)")]
    [Tooltip("게이지 묶음 (평소엔 꺼 둔다. 규칙이 켜진 판에서 켠다)")]
    [SerializeField] private GameObject gaugeRoot;
    [Tooltip("채움 (Filled · Radial 360, 12시부터 시계 방향)")]
    [SerializeField] private Image gaugeFill;
    [Tooltip("꽉 찼을 때 반짝이는 이미지 (없어도 된다)")]
    [SerializeField] private Image gaugeGlow;
    [SerializeField] private Color fillColor = new Color(0.94f, 0.70f, 0.23f, 1f);
    [SerializeField] private Color flashColor = new Color(1f, 0.97f, 0.78f, 1f);
    [Tooltip("꽉 찬 뒤 반짝이는 시간 (초, 실제 시간)")]
    [SerializeField, Min(0f)] private float flashSeconds = 0.6f;

    [Header("휘핑크림이 떨어지는 줄 (월드, 컨테이너 안쪽 — Dropper의 드롭 범위와 같게 둔다)")]
    [SerializeField] private float minX = -3.5f;
    [SerializeField] private float maxX = 3.5f;
    [Tooltip("판 위쪽 (Dropper의 드롭 높이)")]
    [SerializeField] private float spawnY = 4.3f;

    private int sales;          // 지금 게이지에 찬 판매 수 (0 ~ WhipShowerSales)
    private int pendingShowers; // 소나기 중에 채워 두었다가 끝난 뒤 시작할 횟수
    private int dropTimer;
    private int droppedThisShower;
    private float flashTime = -1f;

    /// <summary>이번 판의 규칙이 휘핑 소나기를 켰는지.</summary>
    public bool IsEnabledByRules => game != null && game.Rules != null && game.Rules.WhipShower;
    /// <summary>게이지에 찬 판매 수 (0 ~ 6 미만. 6번째 판매에서 소나기가 시작되고 0으로 비워진다).</summary>
    public int Sales => sales;
    /// <summary>게이지가 찬 정도 (0~1).</summary>
    public float Progress => IsEnabledByRules ? (float)sales / game.Rules.WhipShowerSales : 0f;
    /// <summary>소나기가 지금 내리는 중인지.</summary>
    public bool IsShowering => dropTimer != 0 && game.Timers.IsActive(dropTimer);
    /// <summary>이번 판에서 일어난 소나기 횟수.</summary>
    public int ShowerCountThisGame { get; private set; }
    /// <summary>게이지가 지금 보이는지.</summary>
    public bool IsGaugeShown => gaugeRoot != null && gaugeRoot.activeSelf;

    private void OnEnable()
    {
        if (game == null) return;
        game.Restarted += OnRestarted;
        game.OrderCompleted += OnOrderCompleted;
        game.StateChanged += OnStateChanged;
        Refresh();
    }

    private void OnDisable()
    {
        if (game == null) return;
        game.Restarted -= OnRestarted;
        game.OrderCompleted -= OnOrderCompleted;
        game.StateChanged -= OnStateChanged;
    }

    /// <summary>
    /// 판매를 한 건 센다 (주문 완료가 부르고, 테스트·스크립트용으로도 쓴다). 규칙이 꺼져 있으면 false.
    /// WhipShowerSales건째면 게이지를 비우고 소나기를 시작한다 (이미 내리는 중이면 끝난 뒤).
    /// </summary>
    public bool CountSale()
    {
        if (!IsEnabledByRules || !game.IsPlaying && !game.IsSelling) return false;

        sales++;
        if (sales >= game.Rules.WhipShowerSales)
        {
            sales = 0;
            flashTime = 0f;
            if (IsShowering) pendingShowers++;
            else BeginShower();
        }
        Refresh();
        return true;
    }

    /// <summary>
    /// 휘핑 소나기를 바로 시작한다 (판매 수와 상관없이, 테스트·스크립트용). 규칙이 꺼져 있거나 이미 내리는 중이거나 플레이 중이 아니면 false.
    /// 알림 "휘핑 소나기!"·밝은 효과음 → WhipShowerSeconds 동안 WhipShowerCount개가 같은 간격으로 하나씩 떨어진다.
    /// </summary>
    public bool BeginShower()
    {
        if (!IsEnabledByRules || IsShowering) return false;

        var rules = game.Rules;
        ShowerCountThisGame++;
        droppedThisShower = 0;
        announcer.Announce(EventAlert.WhipShower);
        // k번째는 (k + 0.5) × 간격 뒤: 알림이 먼저 뜨고, 마지막 휘핑크림도 소나기 시간 안에 떨어진다.
        float spacing = rules.WhipShowerSeconds / rules.WhipShowerCount;
        dropTimer = game.Timers.Every(spacing, spacing * 0.5f, DropOne);
        return true;
    }

    private void DropOne()
    {
        if (!game.IsPlaying && !game.IsSelling) return;

        var rules = game.Rules;
        float r = game.Config.RadiusOf(DropSpec.WhipCream);
        float x = Random.Range(minX + r, maxX - r);
        game.SpawnPiece(DropSpec.WhipCream, new Vector2(x, spawnY));

        droppedThisShower++;
        if (droppedThisShower < rules.WhipShowerCount) return;

        game.Timers.Cancel(dropTimer);
        dropTimer = 0;
        if (pendingShowers > 0)
        {
            pendingShowers--;
            BeginShower();
        }
    }

    private void OnOrderCompleted(int slot, CustomerOrder order, int bonus) => CountSale();

    private void OnRestarted()
    {
        sales = 0;
        pendingShowers = 0;
        dropTimer = 0;
        droppedThisShower = 0;
        ShowerCountThisGame = 0;
        flashTime = -1f;
        Refresh();
    }

    private void OnStateChanged(GameManager.GameState state)
    {
        if (state == GameManager.GameState.Title || state == GameManager.GameState.Ready) Refresh();
    }

    private void Update()
    {
        if (flashTime < 0f) return;

        flashTime += Time.unscaledDeltaTime;
        if (flashTime >= flashSeconds) flashTime = -1f;
        Refresh();
    }

    // 게이지 모양: 규칙이 꺼져 있으면 통째로 숨기고, 켜져 있으면 채움 비율(반짝이는 동안은 가득 + 색 깜빡임)을 보인다.
    private void Refresh()
    {
        bool on = IsEnabledByRules && game.State != GameManager.GameState.Title && game.State != GameManager.GameState.Ready;
        if (gaugeRoot != null && gaugeRoot.activeSelf != on) gaugeRoot.SetActive(on);
        if (!on) return;

        bool flashing = flashTime >= 0f;
        if (gaugeFill != null)
        {
            gaugeFill.fillAmount = flashing ? 1f : Progress;
            gaugeFill.color = flashing && Mathf.FloorToInt(flashTime * 12f) % 2 == 0 ? flashColor : fillColor;
        }
        if (gaugeGlow != null) gaugeGlow.enabled = flashing;
    }
}

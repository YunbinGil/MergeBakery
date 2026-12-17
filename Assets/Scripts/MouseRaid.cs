using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 위기 이벤트 "생쥐 출몰" (#91, 규칙 세트에서 켠다: 클래식·영업). 45~75초에 한 번 무작위로 생쥐가 나타나
/// 판 위에서 단계가 가장 높은 조각을 물고 가장자리로 끌고 나간다. 3초 안에 생쥐를 클릭하면 도망가고 조각은 그 자리에 남는다.
/// 알림은 <see cref="EventAnnouncer"/>, 시간은 <see cref="EventTimers"/>(게임 시간)를 쓴다.
/// </summary>
/// <remarks>
/// 노리는 조각: 일반 조각(<see cref="PieceKind.Normal"/>)만, 웨딩케이크 포함. 굽기 전 반죽·휘핑크림·소나기 반죽·머지 중인 조각은 대상이 아니다.
/// 단계가 가장 높은 것, 같은 단계면 가장자리(좌우 벽)에 더 가까운 것. 대상이 없으면 그 회차는 건너뛰고 다음 시각을 다시 잡는다.
/// 흐름: 나타남(알림 "생쥐다!" + 찍찍) → 대상 쪽 가장자리에서 달려옴(<see cref="RuleSet.MouseApproachSeconds"/>) → 조각을 물고
/// 출구 쪽으로 달리며 가장자리로 끌고 감(<see cref="RuleSet.MouseDragSeconds"/>, 조각은 <see cref="GameManager.BeginSnatch"/>로 판 물리·판정에서 빠짐)
/// → 판 밖까지 끌고 가면 조각은 점수 없이 사라짐(하트는 그대로).
/// 달려오는 중이나 끌고 가는 중에 생쥐를 클릭하면 놀라 도망가고(<see cref="Scare"/>) 물었던 조각은 있던 줄 위에서 다시 판 물리를 받는다.
/// 생쥐는 게임 시간(Time.deltaTime)으로 움직이고 플레이 중에만 흘러, 판매 중·일시정지·앞발 드래그·온도 맞추기 동안은 멈춘다.
/// 수치는 모두 규칙 세트(RuleSet 인스펙터)에 있다. 판이 끝나거나 다시 시작하면 생쥐는 사라진다 (물고 있던 조각은 GameManager가 정리).
/// </remarks>
public class MouseRaid : MonoBehaviour
{
    /// <summary>Idle: 없음. Approach: 달려오는 중. Drag: 조각을 끌고 가는 중. Flee: 쫓겨 도망가는 중.</summary>
    public enum MousePhase { Idle, Approach, Drag, Flee }

    [SerializeField] private GameManager game;
    [SerializeField] private EventAnnouncer announcer;
    [SerializeField] private Camera worldCamera;
    [Tooltip("Gameplay/Aim (포인터 위치)")]
    [SerializeField] private InputActionReference pointAction;
    [Tooltip("Gameplay/Drop (생쥐를 누르면 쫓아낸다)")]
    [SerializeField] private InputActionReference clickAction;

    [Header("생쥐 그림 (오른쪽을 보는 그림, 왼쪽을 볼 땐 뒤집는다)")]
    [Tooltip("HUD 캔버스의 이미지. 주문 카드 같은 UI보다 위에 보이게 UI로 그린다 (월드 위치를 카메라로 화면에 옮겨 놓는다)")]
    [SerializeField] private Image mouse;
    [Tooltip("달리기 그림들 (차례로 보여 준다)")]
    [SerializeField] private Sprite[] runFrames = new Sprite[0];
    [Tooltip("쫓겨날 때 놀란 그림")]
    [SerializeField] private Sprite fleeSprite;
    [Tooltip("달리기 그림이 바뀌는 초당 횟수")]
    [SerializeField, Min(1f)] private float runFps = 8f;

    [Header("판 (월드, 컨테이너 안쪽 — Dropper의 드롭 범위와 같게 둔다)")]
    [SerializeField] private float minX = -3.5f;
    [SerializeField] private float maxX = 3.5f;
    [Tooltip("생쥐가 시작하는 곳이 판 벽에서 얼마나 바깥인지 (월드)")]
    [SerializeField, Min(0f)] private float spawnOutside = 1.8f;
    [Tooltip("조각 가장자리와 생쥐 가운데 사이 간격 (월드). 생쥐 꼬리 끝이 조각에 닿는 거리")]
    [SerializeField, Min(0f)] private float holdGap = 1.3f;
    [Tooltip("생쥐 그림 가운데가 조각 바닥보다 얼마나 위인지 (월드). 그림 높이의 절반쯤")]
    [SerializeField, Min(0f)] private float standHeight = 0.9f;
    [Tooltip("생쥐를 누를 수 있는 자리를 그림보다 얼마나 넓게 칠지 (월드)")]
    [SerializeField, Min(0f)] private float clickMargin = 0.35f;

    [Header("쫓겨남")]
    [Tooltip("도망가는 속도 (월드/초)")]
    [SerializeField, Min(0.1f)] private float fleeSpeed = 12f;
    [Tooltip("도망가는 시간 (초). 지나면 사라진다")]
    [SerializeField, Min(0.1f)] private float fleeSeconds = 0.8f;
    [Tooltip("놀란 그림을 보여 주는 시간 (초). 그 뒤 달리기 그림")]
    [SerializeField, Min(0f)] private float startleSeconds = 0.25f;

    private int raidTimer;
    private float phaseTime;
    private float animTime;
    private float dir = 1f;          // 대상 쪽 가장자리 (+1 오른쪽, -1 왼쪽)
    private float startX;            // 달려오기 시작하는 곳
    private float exitX;             // 조각 가운데가 끌려가 닿는 곳
    private int scaredFrame = -1;
    private float dragFromX;        // 끌기 시작할 때 조각 가운데 X
    private Vector2 worldPos;       // 생쥐 그림 가운데 (월드)
    private bool flipped;

    /// <summary>생쥐의 지금 단계.</summary>
    public MousePhase Phase { get; private set; } = MousePhase.Idle;
    /// <summary>노리는(물고 있는) 조각. 없으면 null.</summary>
    public Piece Target { get; private set; }
    /// <summary>이번 판에서 생쥐가 조각을 가져간(놓친) 횟수.</summary>
    public int StolenCount { get; private set; }
    /// <summary>이번 판에서 쫓아낸 횟수.</summary>
    public int ChasedAwayCount { get; private set; }
    /// <summary>이번 판의 규칙이 생쥐 출몰을 켰는지.</summary>
    public bool IsEnabledByRules => game != null && game.Rules != null && game.Rules.MouseRaid;
    /// <summary>다음 생쥐까지 남은 게임 시간(초). 걸려 있지 않으면 -1.</summary>
    public float SecondsUntilRaid => game.Timers.RemainingOf(raidTimer);
    /// <summary>생쥐가 화면에 있는지.</summary>
    public bool IsActive => Phase != MousePhase.Idle;
    /// <summary>생쥐 그림의 월드 가운데. 없으면 0.</summary>
    public Vector2 MousePosition => worldPos;

    private void Awake() => HideMouse();

    private void OnEnable()
    {
        if (game == null) return;
        game.Restarted += OnRestarted;
        game.StateChanged += OnStateChanged;
        if (clickAction != null) clickAction.action.performed += OnClick;
    }

    private void OnDisable()
    {
        if (game == null) return;
        game.Restarted -= OnRestarted;
        game.StateChanged -= OnStateChanged;
        if (clickAction != null) clickAction.action.performed -= OnClick;
        Reset();
    }

    /// <summary>
    /// 지금 이 조각이 생쥐의 먹이가 될 수 있는지: 일반 조각이고(반죽·휘핑크림·소나기 반죽 아님) 머지 중이 아니다.
    /// </summary>
    public static bool IsPrey(Piece piece) =>
        piece != null && piece.Kind == PieceKind.Normal && !piece.IsDebris && !piece.IsMerging;

    /// <summary>
    /// 생쥐가 노릴 조각을 고른다: 먹이 중 단계가 가장 높은 것, 같은 단계면 가장자리(좌우 벽)에 더 가까운 것. 없으면 null.
    /// </summary>
    public Piece PickTarget()
    {
        Piece best = null;
        float bestEdge = 0f;
        foreach (var piece in game.Pieces)
        {
            if (!IsPrey(piece)) continue;
            float edge = Mathf.Max(Mathf.Abs(minX), Mathf.Abs(maxX)) - Mathf.Abs(piece.Body.position.x); // 작을수록 가장자리에 가깝다
            if (best == null || piece.Tier > best.Tier || (piece.Tier == best.Tier && edge < bestEdge))
            {
                best = piece;
                bestEdge = edge;
            }
        }
        return best;
    }

    /// <summary>
    /// 생쥐를 내보낸다 (무작위 시각에 불리고, 테스트·스크립트용으로도 쓴다). 알림 "생쥐다!"(찍찍)과 함께 달려온다.
    /// 노릴 조각이 없거나, 이미 생쥐가 있거나, 플레이 중이 아니면 false (이 회차는 건너뜀).
    /// </summary>
    public bool Appear()
    {
        if (Phase != MousePhase.Idle || !IsEnabledByRules || !game.IsPlaying) return false;
        var target = PickTarget();
        if (target == null) return false;

        Target = target;
        dir = target.Body.position.x >= 0f ? 1f : -1f;
        float edge = dir > 0f ? maxX : -minX; // 벽까지의 거리 (양수)
        startX = dir * (edge + spawnOutside);
        exitX = dir * (edge + target.Radius + 0.3f);
        Phase = MousePhase.Approach;
        phaseTime = 0f;
        animTime = 0f;
        Place(GrabPoint(target, startX));
        Face(-dir);
        mouse.sprite = RunSprite();
        mouse.enabled = true;
        announcer.Announce(EventAlert.MouseAppears);
        return true;
    }

    /// <summary>
    /// 생쥐를 쫓아낸다 (클릭이 부르고, 테스트·스크립트용으로도 쓴다). 달려오는 중이거나 끌고 가는 중이 아니면 false.
    /// 물고 있던 조각은 있던 자리(벽 안쪽)에서 다시 판 물리를 받고, 생쥐는 놀라 가장자리로 도망간다.
    /// </summary>
    public bool Scare()
    {
        if (Phase != MousePhase.Approach && Phase != MousePhase.Drag) return false;

        if (game.SnatchedPiece != null)
        {
            var piece = game.SnatchedPiece;
            float r = piece.Radius;
            float x = Mathf.Clamp(piece.transform.position.x, minX + r, maxX - r);
            game.EndSnatch(true, new Vector2(x, piece.transform.position.y));
        }
        ChasedAwayCount++;
        scaredFrame = Time.frameCount;
        BeginFlee();
        return true;
    }

    /// <summary>화면 위치가 쫓아낼 수 있는 생쥐 위인지. Dropper·PieceDragController가 이 클릭을 드롭·집기로 쓰지 않으려고 본다.</summary>
    public bool IsMouseAt(Vector2 screenPosition)
    {
        bool clickable = Phase == MousePhase.Approach || Phase == MousePhase.Drag || scaredFrame == Time.frameCount;
        if (!clickable || mouse == null || worldCamera == null) return false;
        Vector2 world = worldCamera.ScreenToWorldPoint(screenPosition);
        Vector2 half = (Vector2)mouse.sprite.bounds.size * 0.5f + Vector2.one * clickMargin;
        return Mathf.Abs(world.x - worldPos.x) <= half.x && Mathf.Abs(world.y - worldPos.y) <= half.y;
    }

    private void OnClick(InputAction.CallbackContext _)
    {
        if (!game.IsPlaying || (Phase != MousePhase.Approach && Phase != MousePhase.Drag)) return;
        Vector2 screen = pointAction.action.ReadValue<Vector2>();
        if (UiPointer.IsOverUi(screen) || !IsMouseAt(screen)) return;
        Scare();
    }

    private void OnRestarted()
    {
        Reset();
        StolenCount = 0;
        ChasedAwayCount = 0;
        raidTimer = 0;
        if (IsEnabledByRules) ScheduleRaid();
    }

    // 모드 선택·타이틀로 나가면 생쥐를 지운다 (물고 있던 조각은 GameManager가 판을 비울 때 함께 지웠다).
    private void OnStateChanged(GameManager.GameState state)
    {
        if (state == GameManager.GameState.Title || state == GameManager.GameState.Ready) Reset();
    }

    private void Reset()
    {
        Phase = MousePhase.Idle;
        Target = null;
        HideMouse();
    }

    private void HideMouse()
    {
        if (mouse != null) mouse.enabled = false;
    }

    private void ScheduleRaid()
    {
        var rules = game.Rules;
        raidTimer = game.Timers.After(Random.Range(rules.MouseMinDelay, rules.MouseMaxDelay), OnRaidTime);
    }

    private void OnRaidTime()
    {
        if (!Appear()) ScheduleRaid(); // 노릴 조각이 없다: 이 회차는 건너뛴다
    }

    private void Update()
    {
        if (Phase == MousePhase.Idle || !game.IsPlaying) return;

        float dt = Time.deltaTime;
        phaseTime += dt;
        animTime += dt;

        switch (Phase)
        {
            case MousePhase.Approach: UpdateApproach(); break;
            case MousePhase.Drag: UpdateDrag(); break;
            case MousePhase.Flee: UpdateFlee(); break;
        }
    }

    // 가장자리에서 조각 옆까지 달려온다. 그동안 조각이 움직이거나 사라질 수 있어 매번 지금 자리를 따라간다.
    private void UpdateApproach()
    {
        if (!IsPrey(Target) || !game.Pieces.Contains(Target))
        {
            BeginFlee(); // 먹이가 머지·판매 등으로 사라졌다
            return;
        }

        float k = Mathf.Clamp01(phaseTime / game.Rules.MouseApproachSeconds);
        float ease = 1f - (1f - k) * (1f - k);
        var grab = GrabPoint(Target, 0f);
        Place(new Vector2(Mathf.Lerp(startX, grab.x, ease), grab.y));
        Face(-dir);
        mouse.sprite = RunSprite();

        if (k < 1f) return;
        if (game.BeginSnatch(Target))
        {
            Phase = MousePhase.Drag;
            phaseTime = 0f;
            dragFromX = Target.transform.position.x;
        }
        else
        {
            BeginFlee();
        }
    }

    // 조각을 물고 출구 쪽으로 달려 가장자리까지 끌고 간다. 조각은 가로로만 움직이고, 다 끌어내면 점수 없이 사라진다.
    private void UpdateDrag()
    {
        var piece = game.SnatchedPiece;
        if (piece == null)
        {
            Reset(); // 판이 비워졌다
            return;
        }

        float k = Mathf.Clamp01(phaseTime / game.Rules.MouseDragSeconds);
        float x = Mathf.Lerp(dragFromX, exitX, k);
        float y = piece.transform.position.y;
        game.MoveSnatched(new Vector2(x, y));
        Place(new Vector2(x + dir * (piece.Radius + holdGap), y - piece.Radius + standHeight));
        Face(dir); // 출구 쪽을 보고 달리며 조각을 뒤로 끌고 간다
        mouse.sprite = RunSprite();

        if (k < 1f) return;
        game.EndSnatch(false);
        StolenCount++;
        Reset();
        ScheduleRaid();
    }

    private void BeginFlee()
    {
        Phase = MousePhase.Flee;
        phaseTime = 0f;
        Target = null;
        Face(dir);
        if (fleeSprite != null) mouse.sprite = fleeSprite;
    }

    private void UpdateFlee()
    {
        worldPos.x += dir * fleeSpeed * Time.deltaTime;
        if (phaseTime >= startleSeconds || fleeSprite == null) mouse.sprite = RunSprite();
        if (phaseTime < fleeSeconds) return;

        Reset();
        ScheduleRaid();
    }

    // 조각 옆에서 앞발이 조각에 닿는 생쥐 자리. 조각 바닥에 발이 닿고 가장자리 쪽에 선다.
    private Vector2 GrabPoint(Piece piece, float x)
    {
        var pos = piece.Body.position;
        if (x == 0f) x = pos.x + dir * (piece.Radius + holdGap);
        return new Vector2(x, pos.y - piece.Radius + standHeight);
    }

    private void Place(Vector2 world) => worldPos = world;

    private void Face(float facing) => flipped = facing < 0f;

    // 월드 위치를 카메라로 HUD 캔버스 위 자리로 옮긴다. 카메라 흔들림과 맞게 매 프레임 마지막에.
    private void LateUpdate()
    {
        if (mouse == null || !mouse.enabled || worldCamera == null || mouse.sprite == null) return;

        var canvasRect = (RectTransform)mouse.canvas.rootCanvas.transform;
        Vector2 Local(Vector2 world)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, worldCamera.WorldToScreenPoint(world), null, out var local);
            return local;
        }
        Vector2 center = Local(worldPos);
        float unit = Vector2.Distance(Local(worldPos + Vector2.right), center); // 월드 1유닛이 캔버스에서 차지하는 길이
        var rt = mouse.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = (Vector2)mouse.sprite.bounds.size * unit;
        rt.anchoredPosition = center;
        rt.localScale = new Vector3(flipped ? -1f : 1f, 1f, 1f);
    }

    private Sprite RunSprite()
    {
        if (runFrames == null || runFrames.Length == 0) return mouse.sprite;
        return runFrames[(int)(animTime * runFps) % runFrames.Length];
    }
}

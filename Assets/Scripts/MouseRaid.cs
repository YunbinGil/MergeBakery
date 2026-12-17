using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 위기 이벤트 "생쥐 출몰" (#91, 규칙 세트에서 켠다: 클래식·영업). 45~75초에 한 번 무작위로 생쥐가 나타나
/// 판 위에서 단계가 가장 높은 조각을 물고 가장자리로 끌고 나간다. 3초 안에 생쥐를 클릭하면 강아지 발이 아래에서 올라와 쾅 치고, 생쥐는 도망가며 조각은 그 자리에 남는다.
/// 알림은 <see cref="EventAnnouncer"/>, 시간은 <see cref="EventTimers"/>(게임 시간)를 쓴다.
/// </summary>
/// <remarks>
/// 노리는 조각: 일반 조각(<see cref="PieceKind.Normal"/>)만, 웨딩케이크 포함. 굽기 전 반죽·휘핑크림·소나기 반죽·머지 중인 조각은 대상이 아니다.
/// 단계가 가장 높은 것, 같은 단계면 가장자리(좌우 벽)에 더 가까운 것. 대상이 없으면 그 회차는 건너뛰고 다음 시각을 다시 잡는다.
/// 흐름: 나타남(알림 "생쥐다!" + 찍찍) → 대상 쪽 가장자리에서 달려옴(<see cref="RuleSet.MouseApproachSeconds"/>) → 조각을 물고
/// 출구 쪽으로 달리며 판 가장자리까지 끌고 감(<see cref="RuleSet.MouseDragSeconds"/>, 조각은 <see cref="GameManager.BeginSnatch"/>로 판 물리·판정에서 빠짐)
/// → 그 시간 안에 못 쫓으면 빠르게 화면 밖까지 달려 나가고(<see cref="MousePhase.Escape"/>, 이때는 클릭해도 못 잡는다) 조각은 점수 없이 사라짐(하트는 그대로).
/// 달려오는 중이나 끌고 가는 중에 생쥐를 누르면(<see cref="Scare"/>) 앞발 드래그·배달 때처럼 화면 밖(오른쪽 아래)에서 흰 팔이 쭉 뻗어 와
/// 생쥐를 쾅 친다(화면 흔들림·쿵, 생쥐 둘레로 원형 파동이 퍼지며 조각들이 한 번 떠올랐다 내려앉음). 짜부된 생쥐가 잠깐 보인 뒤 놀라 화면 밖으로 뛰어나간다. 물었던 조각은 끌려가던 자리(벽 안쪽)에서 다시 판 물리를 받는다.
/// 생쥐·끌려가는 조각·발은 HUD 캔버스의 이미지로 그려 주문 카드 같은 UI보다 위에 보이고 (월드 위치를 카메라로 옮겨 놓는다),
/// 생쥐 이미지는 누를 수 있는 동안만 레이캐스트를 받아 아래 UI를 막는다 (<see cref="MouseClickTarget"/>).
/// 생쥐는 게임 시간(Time.deltaTime)으로 움직이고 플레이 중에만 흘러, 판매 중·일시정지·앞발 드래그·온도 맞추기 동안은 멈춘다.
/// 수치는 규칙 세트(RuleSet 인스펙터)와 이 컴포넌트의 연출 값에 있다. 판이 끝나거나 다시 시작하면 생쥐는 사라진다 (물고 있던 조각은 GameManager가 정리).
/// </remarks>
public class MouseRaid : MonoBehaviour
{
    /// <summary>Idle: 없음. Approach: 달려오는 중. Drag: 조각을 끌고 가는 중. Escape: 못 쫓아서 화면 밖으로 빠르게 달아나는 중. Stomp: 발에 짓밟히는 중. Flee: 짓밟힌 뒤 도망가는 중.</summary>
    public enum MousePhase { Idle, Approach, Drag, Escape, Stomp, Flee }

    [SerializeField] private GameManager game;
    [SerializeField] private EventAnnouncer announcer;
    [SerializeField] private CameraShake cameraShake;
    [SerializeField] private Camera worldCamera;

    [Header("그림 (HUD 캔버스의 이미지. 오른쪽을 보는 그림, 왼쪽을 볼 땐 뒤집는다)")]
    [SerializeField] private Image mouse;
    [Tooltip("물고 가는 조각 (조각 그림을 복사해 UI 위에 그린다). 생쥐 바로 아래 순서")]
    [SerializeField] private Image carried;
    [Tooltip("치는 강아지 발 (ui_paw, 9-slice, 피벗 위 가운데). 화면 밖 고정점에서 팔이 늘어나 생쥐를 친다. 생쥐 바로 위 순서")]
    [SerializeField] private Image stompPaw;
    [Tooltip("달리기 그림들 (차례로 보여 준다)")]
    [SerializeField] private Sprite[] runFrames = new Sprite[0];
    [Tooltip("놀란 그림 (짓밟힌 뒤 일어나 달아날 때 잠깐)")]
    [SerializeField] private Sprite fleeSprite;
    [Tooltip("짓밟힌 짜부 그림")]
    [SerializeField] private Sprite squashSprite;
    [Tooltip("달리기 그림이 바뀌는 초당 횟수")]
    [SerializeField, Min(1f)] private float runFps = 8f;
    [Tooltip("그림 크기 배율. 생쥐 그림은 조각보다 도트가 촘촘해(96도트 폭) 0.75배로 그려 1080p에서 도트 하나가 3px이 된다")]
    [SerializeField, Min(0.1f)] private float spriteScale = 0.75f;

    [Header("판 (월드, 컨테이너 안쪽 — Dropper의 드롭 범위와 같게 둔다)")]
    [SerializeField] private float minX = -3.5f;
    [SerializeField] private float maxX = 3.5f;
    [Tooltip("생쥐가 시작하는 곳이 판 벽에서 얼마나 바깥인지 (월드)")]
    [SerializeField, Min(0f)] private float spawnOutside = 1.8f;
    [Tooltip("조각 가장자리와 생쥐 가운데 사이 간격 (월드). 생쥐 꼬리 끝이 조각에 닿는 거리")]
    [SerializeField, Min(0f)] private float holdGap = 1.3f;
    [Tooltip("생쥐 그림 가운데가 조각 바닥보다 얼마나 위인지 (월드). 그림 높이의 절반쯤")]
    [SerializeField, Min(0f)] private float standHeight = 0.9f;

    [Header("달아남 (못 쫓았을 때)")]
    [Tooltip("끌기 시간이 끝난 뒤 화면 밖으로 달리는 속도 (월드/초)")]
    [SerializeField, Min(0.1f)] private float escapeSpeed = 22f;

    [Header("강아지 발 치기 (쫓았을 때)")]
    [Tooltip("발이 화면 밖에서 뻗어 와 생쥐를 치는 시간 (초)")]
    [SerializeField, Min(0.01f)] private float stompDown = 0.12f;
    [Tooltip("발이 생쥐를 누르고 있는 시간 (초). 이 동안 생쥐는 발에 가려진다")]
    [SerializeField, Min(0f)] private float stompHold = 0.3f;
    [Tooltip("발이 다시 빠지는 시간 (초). 빠지며 짜부된 생쥐가 드러난다")]
    [SerializeField, Min(0.01f)] private float stompUp = 0.25f;
    [Tooltip("발이 빠진 뒤 짜부된 생쥐가 남아 있는 시간 (초)")]
    [SerializeField, Min(0f)] private float squashedAfter = 0.45f;
    [Tooltip("치는 순간 카메라 흔들림 (조각 도트 수, 0이면 안 흔듦)")]
    [SerializeField, Min(0f)] private float stompShakeDots = 5f;
    [SerializeField, Min(0f)] private float stompShakeSeconds = 0.3f;
    [Tooltip("팔이 뻗어 나오는 화면 밖 고정점 (뷰포트 좌표, 0~1 밖). 앞발 드래그와 같게 둔다")]
    [SerializeField] private Vector2 pawAnchorViewport = new Vector2(1.12f, -0.4f);
    [Tooltip("발이 닿는 높이: 생쥐 그림 높이의 몇 배 위치 (0이 발바닥, 0.5가 가운데)")]
    [SerializeField, Range(0f, 1f)] private float pawAimHeight = 0.5f;

    [Header("원형 파동 (치는 순간 생쥐 둘레로 퍼지며 조각을 한 번 띄운다)")]
    [Tooltip("파동이 닿는 거리 (월드)")]
    [SerializeField, Min(0.1f)] private float waveRadius = 10f;
    [Tooltip("파동이 퍼지는 속도 (월드/초)")]
    [SerializeField, Min(0.1f)] private float waveSpeed = 16f;
    [Tooltip("가운데에서 조각이 위로 튀어 오르는 속도 (월드/초). 멀수록 약해진다")]
    [SerializeField, Min(0f)] private float waveLift = 7f;
    [Tooltip("가운데에서 조각이 바깥으로 밀리는 속도 (월드/초)")]
    [SerializeField, Min(0f)] private float waveSpread = 1.5f;
    [Tooltip("파동 세기 배율. 띄우는 힘과 밀어내는 힘 둘 다에 곱한다 (0이면 조각이 안 뜸, 1이면 기존 세기, 기본 0.6)")]
    [SerializeField, Min(0f)] private float waveIntensity = 0.6f;
    [Tooltip("거리에 따른 약해짐 정도. 1이 기본 (가장자리에서 0), 클수록 가운데 가까운 조각만 세게 띄우고, 0이면 닿는 조각 모두 똑같이 띄운다")]
    [SerializeField, Min(0f)] private float waveFalloff = 1f;

    [Tooltip("놀란 그림을 보여 주는 시간 (초). 그 뒤 달리기 그림")]
    [SerializeField, Min(0f)] private float startleSeconds = 0.3f;
    [Tooltip("일어난 뒤 화면 밖으로 도망가는 속도 (월드/초)")]
    [SerializeField, Min(0.1f)] private float fleeSpeed = 16f;

    [Tooltip("화면 밖으로 나갔다고 볼 때 여유 (월드)")]
    [SerializeField, Min(0f)] private float offscreenMargin = 0.5f;

    private int raidTimer;
    private float phaseTime;
    private float animTime;
    private float dir = 1f;          // 대상 쪽 가장자리 (+1 오른쪽, -1 왼쪽)
    private float startX;            // 달려오기 시작하는 곳
    private float exitX;             // 조각 가운데가 끌려가 닿는 곳
    private float dragFromX;         // 끌기 시작할 때 조각 가운데 X
    private float groundY;           // 짓밟힐 때 생쥐 발 바닥 (월드)
    private Vector2 worldPos;        // 생쥐 그림 가운데 (월드)
    private bool flipped;
    private int scaredFrame = -1;
    private bool stompImpacted;
    private Vector2 pawBase;
    private bool waveActive;
    private float waveTime;
    private Vector2 waveCenter;
    private readonly HashSet<Piece> waveHit = new HashSet<Piece>();
    private bool startled;
    private readonly List<Renderer> hiddenRenderers = new List<Renderer>();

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
    /// <summary>생쥐를 누를 수 있는 때 (달려오는 중이거나 끌고 가는 중).</summary>
    public bool IsClickable => Phase == MousePhase.Approach || Phase == MousePhase.Drag;
    /// <summary>강아지 발이 지금 화면에 보이는지.</summary>
    public bool IsPawShown => stompPaw != null && stompPaw.enabled;
    /// <summary>생쥐 그림이 지금 보이는 그림 (테스트용).</summary>
    public Sprite ShownSprite => mouse != null ? mouse.sprite : null;
    /// <summary>짓밟는 순간 (소리용).</summary>
    public event Action Stomped;

    private void Awake()
    {
        if (stompPaw != null) pawBase = stompPaw.rectTransform.sizeDelta;
        HideAll();
    }

    private void OnEnable()
    {
        if (game == null) return;
        game.Restarted += OnRestarted;
        game.StateChanged += OnStateChanged;
    }

    private void OnDisable()
    {
        if (game == null) return;
        game.Restarted -= OnRestarted;
        game.StateChanged -= OnStateChanged;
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
        startled = false;
        Place(GrabPoint(target, startX));
        Face(-dir);
        mouse.sprite = RunSprite();
        mouse.enabled = true;
        mouse.raycastTarget = true;
        announcer.Announce(EventAlert.MouseAppears);
        return true;
    }

    /// <summary>
    /// 생쥐를 쫓아낸다 (누르면 불리고, 테스트·스크립트용으로도 쓴다). 달려오는 중이거나 끌고 가는 중이 아니면 false.
    /// 물고 있던 조각은 있던 자리(벽 안쪽)에서 다시 판 물리를 받고, 강아지 발이 내리쳐 생쥐를 짓밟는다.
    /// </summary>
    public bool Scare()
    {
        if (!IsClickable) return false;

        if (game.SnatchedPiece != null)
        {
            var piece = game.SnatchedPiece;
            float r = piece.Radius;
            float x = Mathf.Clamp(piece.transform.position.x, minX + r, maxX - r);
            ShowCarried(null);
            game.EndSnatch(true, new Vector2(x, piece.transform.position.y));
        }
        Target = null;
        ChasedAwayCount++;
        scaredFrame = Time.frameCount;
        Phase = MousePhase.Stomp;
        phaseTime = 0f;
        stompImpacted = false;
        mouse.raycastTarget = false;
        groundY = worldPos.y - RunHalfHeight();
        return true;
    }

    /// <summary>화면 위치가 쫓아낼 수 있는 생쥐 위인지. Dropper·PieceDragController가 이 클릭을 드롭·집기로 쓰지 않으려고 본다.</summary>
    public bool IsMouseAt(Vector2 screenPosition)
    {
        bool clickable = IsClickable || scaredFrame == Time.frameCount;
        if (!clickable || mouse == null || mouse.sprite == null || worldCamera == null) return false;
        Vector2 world = worldCamera.ScreenToWorldPoint(screenPosition);
        Vector2 half = (Vector2)mouse.sprite.bounds.size * (0.5f * spriteScale);
        return Mathf.Abs(world.x - worldPos.x) <= half.x && Mathf.Abs(world.y - worldPos.y) <= half.y;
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
        hiddenRenderers.Clear();
        waveActive = false;
        HideAll();
    }

    private void HideAll()
    {
        if (mouse != null)
        {
            mouse.enabled = false;
            mouse.raycastTarget = false;
        }
        if (carried != null) carried.enabled = false;
        if (stompPaw != null) stompPaw.enabled = false;
    }

    private void ScheduleRaid()
    {
        var rules = game.Rules;
        raidTimer = game.Timers.After(UnityEngine.Random.Range(rules.MouseMinDelay, rules.MouseMaxDelay), OnRaidTime);
    }

    private void OnRaidTime()
    {
        if (!Appear()) ScheduleRaid(); // 노릴 조각이 없다: 이 회차는 건너뛴다
    }

    private void Update()
    {
        if (!game.IsPlaying) return;
        TickWave(Time.deltaTime);
        if (Phase == MousePhase.Idle) return;

        float dt = Time.deltaTime;
        phaseTime += dt;
        animTime += dt;

        switch (Phase)
        {
            case MousePhase.Approach: UpdateApproach(); break;
            case MousePhase.Drag: UpdateDrag(); break;
            case MousePhase.Escape: UpdateEscape(); break;
            case MousePhase.Stomp: UpdateStomp(); break;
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
            ShowCarried(Target);
        }
        else
        {
            BeginFlee();
        }
    }

    // 조각을 물고 출구 쪽으로 달려 판 가장자리까지 끌고 간다. 조각은 가로로만 움직인다.
    private void UpdateDrag()
    {
        var piece = game.SnatchedPiece;
        if (piece == null)
        {
            Reset(); // 판이 비워졌다
            return;
        }

        float k = Mathf.Clamp01(phaseTime / game.Rules.MouseDragSeconds);
        MoveCarried(piece, Mathf.Lerp(dragFromX, exitX, k));
        Face(dir); // 출구 쪽을 보고 달리며 조각을 뒤로 끌고 간다
        mouse.sprite = RunSprite();

        if (k < 1f) return;
        Phase = MousePhase.Escape;
        phaseTime = 0f;
        mouse.raycastTarget = false; // 이제는 눌러도 못 잡는다
    }

    // 시간 안에 못 쫓았다: 빠르게 화면 밖까지 달려 나간다. 조각이 화면 밖으로 나가면 점수 없이 사라진다.
    private void UpdateEscape()
    {
        var piece = game.SnatchedPiece;
        if (piece == null)
        {
            Reset();
            return;
        }

        MoveCarried(piece, piece.transform.position.x + dir * escapeSpeed * Time.deltaTime);
        mouse.sprite = RunSprite();
        if (!IsOffscreen(piece.transform.position.x, piece.Radius)) return;

        ShowCarried(null, false); // 조각은 곧 지워지니 숨긴 그림을 되살리지 않는다
        game.LoseSnatchedPiece();
        StolenCount++;
        Reset();
        ScheduleRaid();
    }

    // 강아지 발이 화면 밖에서 뻗어 와 생쥐를 친다. 발이 누르는 동안 생쥐는 가려지고, 발이 빠지며 짜부된 생쥐가 드러난다.
    private void UpdateStomp()
    {
        float t = phaseTime;
        if (!stompImpacted && t >= stompDown)
        {
            stompImpacted = true;
            mouse.sprite = squashSprite != null ? squashSprite : mouse.sprite;
            Face(dir);
            if (cameraShake != null && stompShakeDots > 0f) cameraShake.ShakeDots(stompShakeDots, stompShakeSeconds);
            StartWave();
            Stomped?.Invoke();
        }
        if (stompImpacted && squashSprite != null)
            Place(new Vector2(worldPos.x, groundY + squashSprite.bounds.size.y * 0.5f * spriteScale));

        if (t >= stompDown + stompHold + stompUp + squashedAfter) BeginFlee();
    }

    // 짓밟힌 뒤(또는 먹이가 사라졌을 때) 놀라 출구 쪽 화면 밖으로 뛰어나간다.
    private void BeginFlee()
    {
        Phase = MousePhase.Flee;
        phaseTime = 0f;
        Target = null;
        startled = fleeSprite != null;
        Face(dir);
        mouse.raycastTarget = false;
        if (stompPaw != null) stompPaw.enabled = false;
        if (startled) mouse.sprite = fleeSprite;
        // 짜부 그림에서 일어날 때 달리기 그림의 발 바닥을 같은 바닥에 맞춘다
        if (stompImpacted) Place(new Vector2(worldPos.x, groundY + RunHalfHeight()));
    }

    private void UpdateFlee()
    {
        worldPos.x += dir * fleeSpeed * Time.deltaTime;
        startled = startled && phaseTime < startleSeconds;
        mouse.sprite = startled ? fleeSprite : RunSprite();
        if (!IsOffscreen(worldPos.x, mouse.sprite.bounds.size.x * 0.5f * spriteScale)) return;

        Reset();
        ScheduleRaid();
    }

    // 치는 순간 생쥐를 가운데로 원형 파동이 퍼진다: 파동이 닿는 조각은 거리에 따라 약해지는 속도로 위로 튀었다가 물리로 내려앉는다.
    private void StartWave()
    {
        waveActive = true;
        waveTime = 0f;
        waveCenter = worldPos;
        waveHit.Clear();
    }

    private void TickWave(float dt)
    {
        if (!waveActive) return;
        waveTime += dt;
        float reach = Mathf.Min(waveTime * waveSpeed, waveRadius);
        foreach (var piece in game.Pieces)
        {
            if (piece == null || waveHit.Contains(piece) || !piece.Body.simulated) continue;
            Vector2 offset = piece.Body.position - waveCenter;
            float d = offset.magnitude;
            if (d > reach) continue;
            waveHit.Add(piece);
            float k = Mathf.Clamp01(d / waveRadius);
            float strength = waveIntensity * Mathf.Pow(1f - k * k, waveFalloff);   // 가운데는 세게, 멀수록 약하게
            Vector2 away = d > 0.01f ? offset / d : Vector2.zero;
            piece.Body.linearVelocity += Vector2.up * (waveLift * strength) + new Vector2(away.x * waveSpread * strength, 0f);
        }
        if (waveTime * waveSpeed >= waveRadius) waveActive = false;
    }

    // 조각 옆에서 앞발이 조각에 닿는 생쥐 자리. 조각 바닥에 발이 닿고 가장자리 쪽에 선다.
    private Vector2 GrabPoint(Piece piece, float x)
    {
        var pos = piece.Body.position;
        if (x == 0f) x = pos.x + dir * (piece.Radius + holdGap);
        return new Vector2(x, pos.y - piece.Radius + standHeight);
    }

    // 끌려가는 조각을 x로 옮기고, 생쥐는 그 앞(출구 쪽)에 둔다.
    private void MoveCarried(Piece piece, float x)
    {
        float y = piece.transform.position.y;
        game.MoveSnatched(new Vector2(x, y));
        Place(new Vector2(x + dir * (piece.Radius + holdGap), y - piece.Radius + standHeight));
    }

    // 화면(카메라가 보는 범위) 밖으로 완전히 나갔는지. dir 쪽 가장자리 기준, halfExtent는 물체의 반폭.
    private bool IsOffscreen(float worldX, float halfExtent)
    {
        float halfWidth = worldCamera.orthographicSize * worldCamera.aspect;
        return dir * (worldX - worldCamera.transform.position.x) - halfExtent > halfWidth + offscreenMargin;
    }

    private float RunHalfHeight() =>
        runFrames != null && runFrames.Length > 0 ? runFrames[0].bounds.size.y * 0.5f * spriteScale : standHeight;

    private void Place(Vector2 world) => worldPos = world;

    private void Face(float facing) => flipped = facing < 0f;

    private Sprite RunSprite()
    {
        if (runFrames == null || runFrames.Length == 0) return mouse.sprite;
        return runFrames[(int)(animTime * runFps) % runFrames.Length];
    }

    // 끌려가는 조각을 UI 위에 그린다: 조각의 그림을 복사해 이미지로 보이고 원래 그림은 숨긴다 (null이면 이미지를 끄고 숨긴 그림을 되살린다).
    private void ShowCarried(Piece piece, bool restoreHidden = true)
    {
        if (restoreHidden) foreach (var r in hiddenRenderers) if (r != null) r.enabled = true;
        hiddenRenderers.Clear();
        if (carried == null) return;
        if (piece == null)
        {
            carried.enabled = false;
            return;
        }

        var sr = piece.Visual.GetComponent<SpriteRenderer>();
        foreach (var r in piece.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            r.enabled = false;
            hiddenRenderers.Add(r);
        }
        carried.sprite = sr.sprite;
        carried.color = sr.color;
        carried.enabled = true;
    }

    private void LateUpdate()
    {
        if (mouse == null || worldCamera == null) return;

        if (!mouse.enabled)
        {
            if (carried != null) carried.enabled = false;
            if (stompPaw != null) stompPaw.enabled = false;
            return;
        }

        var canvasRect = (RectTransform)mouse.canvas.rootCanvas.transform;
        Vector2 LocalOfScreen(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out var local);
            return local;
        }
        Vector2 Local(Vector2 world) => LocalOfScreen(worldCamera.WorldToScreenPoint(world));
        Vector2 center = Local(worldPos);
        float unit = Vector2.Distance(Local(worldPos + Vector2.right), center); // 월드 1유닛이 캔버스에서 차지하는 길이

        // 생쥐
        mouse.sprite = mouse.sprite != null ? mouse.sprite : RunSprite();
        var rt = mouse.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = (Vector2)mouse.sprite.bounds.size * (unit * spriteScale);
        rt.anchoredPosition = center;
        rt.localScale = new Vector3(flipped ? -1f : 1f, 1f, 1f);

        // 끌려가는 조각
        var piece = game.SnatchedPiece;
        if (carried != null && carried.enabled && piece != null)
        {
            var crt = carried.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = (Vector2)carried.sprite.bounds.size * (unit * piece.Visual.lossyScale.x);
            crt.anchoredPosition = Local(piece.transform.position);
            crt.localRotation = Quaternion.Euler(0f, 0f, piece.transform.eulerAngles.z);
        }
        else if (carried != null)
        {
            carried.enabled = false;
        }

        // 발: 앞발 드래그·배달 때처럼 화면 밖 고정점에서 팔이 늘어나 생쥐를 친다 (발끝이 생쥐에 닿고 팔은 고정점까지 이어진다)
        if (stompPaw == null) return;
        bool paw = Phase == MousePhase.Stomp && phaseTime < stompDown + stompHold + stompUp;
        stompPaw.enabled = paw;
        if (!paw) return;

        float t = phaseTime;
        float reach;
        if (t < stompDown) { float u = t / stompDown; reach = 1f - (1f - u) * (1f - u) * (1f - u); }  // 쭉 뻗어 옴 (끝에서 느려짐)
        else if (t < stompDown + stompHold) reach = 1f;                                                 // 누르고 있음
        else { float u = (t - stompDown - stompHold) / stompUp; reach = 1f - u * u; }                  // 빠짐
        Vector2 anchor = LocalOfScreen(new Vector2(pawAnchorViewport.x * Screen.width, pawAnchorViewport.y * Screen.height));
        Vector2 aim = Local(new Vector2(worldPos.x, groundY + RunHalfHeight() * 2f * pawAimHeight));
        Vector2 toAim = aim - anchor;
        Vector2 pawDir = toAim.sqrMagnitude > 1f ? toAim.normalized : Vector2.up;
        Vector2 tip = anchor + toAim * reach;
        var prt = stompPaw.rectTransform;
        prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
        prt.pivot = new Vector2(0.5f, 1f);
        prt.anchoredPosition = tip;
        prt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(pawDir.y, pawDir.x) * Mathf.Rad2Deg - 90f);
        prt.sizeDelta = new Vector2(pawBase.x, Mathf.Max(pawBase.y, Vector2.Distance(anchor, tip)));
    }
}

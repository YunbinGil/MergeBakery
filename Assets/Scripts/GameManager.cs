using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 한 판을 조율한다: 상태, 판 위 조각 목록, 재시작.
/// 머지 판정은 MergeRule, 점수는 ScoreKeeper, 게임오버 판정은 DeadLineJudge, 드롭 단계 뽑기는 DropPicker,
/// 손님 주문은 OrderBoard, 반죽 굽기는 OvenBaker, 영업 모드 하트는 ShopReputation이 맡는다.
/// 실행하면 Title(타이틀 화면)에서 시작해, ShowModeSelect로 Ready(모드 선택)가 되고, StartGame(모드의 규칙 세트)으로 한 판을 시작한다.
/// 재시작은 같은 규칙 세트로 한다. 화면 사이 이동·전환 효과·키 입력(R, Esc)은 ScreenFlow가 맡는다.
/// </summary>
public class GameManager : MonoBehaviour
{
    /// <summary>
    /// Title: 타이틀 화면. Ready: 모드 선택을 기다리는 중. 둘 다 판이 비어 있고 드롭·머지·판정·굽기·주문 시간이 쉰다.
    /// Selling: 주문 카드를 골라 판매할 조각을 고르는 중. 시간이 멈추고 드롭·머지·판정이 쉰다.
    /// Paused: 일시정지. 시간이 멈추고 드롭·머지·판정·굽기·주문 시간이 쉰다. Playing에서만 들어간다.
    /// Dragging: 강아지 앞발로 판의 조각을 끌고 있는 중 (#89). 시간이 멈추고 드롭·머지·판정·굽기·주문·이벤트 시간이 쉰다. Playing에서만 들어간다.
    /// Minigame: 오븐 수리 온도 맞추기 중 (#90). 시간이 멈추고 드롭·머지·판정·굽기·주문·이벤트 시간이 쉰다. Playing에서만 들어간다.
    /// </summary>
    public enum GameState { Title, Ready, Playing, Selling, Paused, GameOver, Dragging, Minigame }

    [SerializeField] private PieceTierConfig config;
    [Tooltip("이 판에 켤 변형 규칙. 비어 있으면 모든 규칙이 꺼진 기본 규칙. 모드를 고르면 그 모드의 규칙 세트로 바뀐다")]
    [SerializeField] private RuleSet ruleSet;
    [SerializeField] private Piece piecePrefab;
    [SerializeField] private Transform pieceRoot;
    [SerializeField] private Transform deadLine;

    [Header("게임오버")]
    [Tooltip("드롭·머지 직후 이 시간 동안은 경계선 판정에서 뺀다")]
    [SerializeField] private float spawnGraceTime = 1f;
    [Tooltip("조각이 경계선 위에 이 시간 이상 머무르면 게임오버")]
    [SerializeField] private float gameOverDelay = 2f;

    [Header("손님 주문 판매")]
    [Tooltip("판매 중 고를 수 있는 조각의 밝기 (고른 조각은 1)")]
    [SerializeField, Range(0f, 1f)] private float selectableBrightness = 0.7f;
    [Tooltip("판매 중 고를 수 없는 조각의 밝기")]
    [SerializeField, Range(0f, 1f)] private float unselectableBrightness = 0.3f;

    private readonly List<Piece> pieces = new List<Piece>();
    private readonly DeadLineJudge deadLineJudge = new DeadLineJudge();
    private ScoreKeeper scoreKeeper;
    private OrderBoard orderBoard;
    private Piece delivering;
    private OvenBaker ovenBaker;
    private ShopReputation reputation;
    private readonly List<Piece> bakedThisFrame = new List<Piece>();
    private readonly List<Piece> selected = new List<Piece>();
    private float timeScaleBeforeSelling = 1f;
    private float timeScaleBeforePause = 1f;
    private float timeScaleBeforeDrag = 1f;
    private float timeScaleBeforeMinigame = 1f;
    private readonly EventTimers eventTimers = new EventTimers();
    private Func<Piece, bool> dragFilter;
    private bool dragGlowShown;
    private Piece dragging;
    private Vector2 dragHomePosition;
    private float dragHomeAngle;
    private int dragHomeIndex;
    private Piece snatched;

    // 다른 컴포넌트(Hud 등)의 OnEnable이 이 오브젝트의 Awake보다 먼저 Score를 읽을 수 있어 처음 쓸 때 만든다.
    private ScoreKeeper Scores
    {
        get
        {
            if (scoreKeeper == null)
            {
                scoreKeeper = new ScoreKeeper(config);
                scoreKeeper.Changed += score => ScoreChanged?.Invoke(score);
            }
            return scoreKeeper;
        }
    }

    // Scores와 같은 이유로 처음 쓸 때 만든다. 손님 주문이 꺼져 있으면 null.
    private OrderBoard Board
    {
        get
        {
            if (orderBoard == null && OrdersEnabled)
            {
                orderBoard = new OrderBoard(config, ruleSet);
                orderBoard.Failed += OnOrderFailed;
                orderBoard.Arrived += OnOrderArrived;
            }
            return orderBoard;
        }
    }

    // Scores와 같은 이유로 처음 쓸 때 만든다. 가게 평판이 꺼져 있으면 null.
    private ShopReputation Reputation
    {
        get
        {
            if (reputation == null && ReputationEnabled)
            {
                reputation = new ShopReputation(ruleSet);
                reputation.Changed += hearts => HeartsChanged?.Invoke(hearts);
            }
            return reputation;
        }
    }

    // 규칙 세트가 없어도 직접 만든 반죽이 구워지도록 항상 만든다 (값은 RuleSet 기본값).
    private OvenBaker Oven => ovenBaker ??= new OvenBaker(config, ruleSet);

    public GameState State { get; private set; } = GameState.Title;
    public bool IsPlaying => State == GameState.Playing;
    /// <summary>모드를 골라 판이 시작됐는지 (타이틀·모드 선택 화면이 아님). 일시정지·판매·게임오버 중에도 true.</summary>
    public bool HasStarted => State != GameState.Title && State != GameState.Ready;
    public bool IsPaused => State == GameState.Paused;
    public int Score => Scores.Score;
    public PieceTierConfig Config => config;
    /// <summary>이 판의 변형 규칙. null이면 모든 규칙이 꺼져 있다.</summary>
    public RuleSet Rules => ruleSet;
    public IReadOnlyList<Piece> Pieces => pieces;
    /// <summary>경계선 판정 상태 (선 위 조각 없음 / 유예 중인 조각만 / 시간 쌓는 중).</summary>
    public DeadLineJudge.LineStatus DeadLineStatus => deadLineJudge.Status;
    /// <summary>경계선 위에 머문 시간 / gameOverDelay (0~1).</summary>
    public float DeadLineProgress => deadLineJudge.Progress;
    public Transform DeadLine => deadLine;
    /// <summary>이 판에 손님 주문 규칙이 켜져 있는지. 모드 선택 전(Title, Ready)에는 꺼져 있다.</summary>
    public bool OrdersEnabled => HasStarted && ruleSet != null && ruleSet.CustomerOrders;
    /// <summary>슬롯 순서(화면 위 카드부터)의 주문 목록. 손님 주문이 꺼져 있으면 비어 있다.</summary>
    public IReadOnlyList<CustomerOrder> Orders => Board != null ? Board.Orders : Array.Empty<CustomerOrder>();
    /// <summary>이 판에 가게 평판(하트) 규칙이 켜져 있는지. 모드 선택 전(Title, Ready)에는 꺼져 있다.</summary>
    public bool ReputationEnabled => HasStarted && ruleSet != null && ruleSet.ShopReputation;
    /// <summary>남은 하트 수. 가게 평판이 꺼져 있으면 0.</summary>
    public int Hearts => Reputation != null ? Reputation.Hearts : 0;
    /// <summary>최대 하트 수. 가게 평판이 꺼져 있으면 0.</summary>
    public int MaxHearts => Reputation != null ? Reputation.MaxHearts : 0;
    /// <summary>하트를 잃은 직후 경계선 판정을 쉬는 중인지.</summary>
    public bool InHeartLossGrace => Reputation != null && Reputation.InGrace;
    /// <summary>지금 웨딩케이크를 배달할 수 있는지: 가게 평판이 켜져 있고, 플레이 중이며, 판에 웨딩케이크가 있다.</summary>
    public bool CanDeliver => IsPlaying && Reputation != null && delivering == null && FindDeliverable() != null;
    /// <summary>배달 연출로 끌려가는 중인 웨딩케이크 (BeginDelivery ~ CompleteDelivery). 없으면 null.</summary>
    public Piece DeliveringPiece => delivering;
    /// <summary>지금 배달하면 하트 +1도 받는지 (하트가 최대보다 적음). 배달 점수는 항상 받는다.</summary>
    public bool DeliveryGivesHeart => Reputation != null && Reputation.Hearts < Reputation.MaxHearts;
    /// <summary>배달 한 번에 받는 점수. 가게 평판이 꺼져 있으면 0.</summary>
    public int DeliveryScore => Reputation != null ? Scores.DeliveryScoreOf(ruleSet.DeliveryScoreMultiplier) : 0;
    /// <summary>화면에 점수 대신 쓰는 이름 (영업 "매출", 클래식 "혈당"). 모드를 고르기 전이나 규칙 세트가 없으면 "점수".</summary>
    public string ScoreName => ruleSet != null ? ruleSet.ScoreName : "점수";
    /// <summary>이 주문을 판매하면 받는 보너스 점수. 손님 주문이 꺼져 있으면 0.</summary>
    public int OrderBonusOf(CustomerOrder order) => ruleSet != null ? Scores.OrderBonusOf(order, ruleSet.OrderBonusMultiplier) : 0;
    /// <summary>
    /// 이 모드의 최고 점수. 판이 끝나 기록을 깬 뒤에는 새 기록. 플레이 중에는 저장된 기록 그대로다
    /// (화면의 BEST는 현재 점수와 큰 쪽을 보여 준다).
    /// </summary>
    public int BestScore { get; private set; }
    /// <summary>방금 끝난 판이 이 모드의 신기록인지 (GameOver일 때만 의미 있음).</summary>
    public bool IsNewRecord { get; private set; }
    /// <summary>방금 끝난 판이 하트 소진이 아니라 플레이어가 매장 문 닫기로 마감한 판인지 (GameOver일 때만 의미 있음).</summary>
    public bool ClosedByPlayer { get; private set; }
    /// <summary>모드(규칙 세트)별로 기기에 저장된 최고 점수. 모드 선택 화면용.</summary>
    public int BestScoreOf(RuleSet rules) => BestScores.Get(rules);
    public bool IsSelling => State == GameState.Selling;
    /// <summary>강아지 앞발로 조각을 끌고 있는 중인지 (#89).</summary>
    public bool IsDragging => State == GameState.Dragging;
    /// <summary>오븐 수리 온도 맞추기 중인지 (#90).</summary>
    public bool IsMinigame => State == GameState.Minigame;
    /// <summary>
    /// 오븐이 고장 나 굽기가 멈춘 중인지 (#90): 반죽 굽기 타이머가 서고 반죽끼리 머지하지 않는다. 판이 끝나면 꺼진다.
    /// </summary>
    public bool BakingHalted { get; private set; }
    /// <summary>오븐 예열이 끝난 뒤 반죽이 바로 구워지는 중인지 (#93).</summary>
    public bool InstantBaking { get; private set; }
    /// <summary>끌려가는 중인 조각 (BeginPieceDrag ~ EndPieceDrag). 없으면 null.</summary>
    public Piece DraggingPiece => dragging;
    /// <summary>끌고 있는 조각을 집었던 자리 (월드). 놓은 곳이 오븐이 아니면 조각이 돌아가는 곳.</summary>
    public Vector2 DraggedHome => dragHomePosition;
    /// <summary>
    /// 특수 이벤트의 시간 기준 타이머. 플레이 중에만 흐르므로 판매·일시정지·조각 드래그 중에는 멈추고,
    /// 판이 끝나면(다시 시작·모드 선택·타이틀) 모두 지워진다 (#89).
    /// </summary>
    public EventTimers Timers => eventTimers;
    /// <summary>판매 중인 주문 슬롯. 판매 중이 아니면 -1.</summary>
    public int SellingSlot { get; private set; } = -1;
    /// <summary>판매할 조각으로 고른 조각들 (판매 중일 때만).</summary>
    public IReadOnlyList<Piece> SelectedPieces => selected;
    /// <summary>판매 중인 주문의 품목을 모두 골랐는지.</summary>
    public bool CanSell => IsSelling && selected.Count == Orders[SellingSlot].ItemCount;

    public event Action<int> ScoreChanged;
    public event Action<GameState> StateChanged;
    public event Action Restarted;
    /// <summary>주문 목록이 바뀜 (판매·실패로 새 주문, 재시작). 남은 시간은 매 프레임 Orders에서 읽는다.</summary>
    public event Action OrdersChanged;
    /// <summary>판매 상태가 바뀜 (판매 시작·취소·카드 바꿈, 조각 선택·해제, 판매).</summary>
    public event Action SellingChanged;
    /// <summary>주문 판매 완료 (슬롯, 판매한 주문, 받은 보너스). 슬롯에는 이미 새 주문이 들어가 있다.</summary>
    public event Action<int, CustomerOrder, int> OrderCompleted;
    /// <summary>판매하는 순간, 조각을 판에서 없애기 직전 (판매한 슬롯, 팔린 조각들). 손님에게 나가는 연출이 위치·모양을 읽는다.</summary>
    public event Action<int, IReadOnlyList<Piece>> PiecesSold;
    /// <summary>주문 실패: 제한 시간 초과 (슬롯, 실패한 주문). 슬롯에는 이미 새 주문이 들어가 있다. 영업 모드에서는 하트 -1.</summary>
    public event Action<int, CustomerOrder> OrderFailed;
    /// <summary>하트 수가 바뀜 (잃음, 회복, 재시작). 가게 평판이 켜져 있을 때만.</summary>
    public event Action<int> HeartsChanged;
    /// <summary>하트를 잃음 (원인, 남은 하트). HeartsChanged보다 뒤에 온다. 남은 하트가 0이면 바로 폐점(GameOver)이 이어진다.</summary>
    public event Action<HeartLossCause, int> HeartLost;
    /// <summary>웨딩케이크 배달로 하트를 회복함 (회복한 뒤 하트). HeartsChanged보다 뒤에 온다.</summary>
    public event Action<int> HeartGained;
    /// <summary>웨딩케이크를 배달함 (받은 점수, 하트를 회복했는지).</summary>
    public event Action<int, bool> Delivered;
    /// <summary>앞발로 조각을 집음 (집은 조각). 이 순간 시간이 멈추고 조각은 판 물리에서 빠진다.</summary>
    public event Action<Piece> PieceDragStarted;
    /// <summary>
    /// 앞발 드래그가 끝남 (조각, 오븐에 넣었는지). 넣었으면 이 이벤트가 끝난 직후 조각이 사라지므로 종류·단계는 이때 읽는다.
    /// 넣지 않았으면 조각은 집었던 자리로 돌아가 있다. 이 이벤트 시점에는 이미 시간이 다시 흐른다 (State == Playing).
    /// </summary>
    public event Action<Piece, bool> PieceDragEnded;
    /// <summary>두 조각이 머지됨 (결과 단계, 반죽끼리 머지였는지, 결과 조각이 생긴 자리). 소리·파티클용.</summary>
    public event Action<int, bool, Vector2> Merged;
    /// <summary>휘핑크림이 처음 닿은 조각의 단계로 바뀜 (바뀐 단계). 소리용.</summary>
    public event Action<int> WhipCreamChanged;
    /// <summary>생쥐에게 조각을 뺏겨 점수를 잃음 (잃은 점수, 1 이상일 때만).</summary>
    public event Action<int> StolenPenalty;
    /// <summary>반죽이 구워져 일반 조각이 됨 (발현 단계, 구워진 조각의 자리). 소리·파티클용.</summary>
    public event Action<int, Vector2> DoughBaked;
    /// <summary>조각이 다른 조각·벽·바닥에 부딪힘 (조각, 부딪힌 상대 속도). 머지된 충돌은 빠진다. 소리용.</summary>
    public event Action<Piece, float> PieceImpact;

    /// <summary>하트를 잃은 원인.</summary>
    public enum HeartLossCause { OrderFailed, OverLine }

    private void OnDisable()
    {
        if (IsSelling) Time.timeScale = timeScaleBeforeSelling;
        if (IsPaused) Time.timeScale = timeScaleBeforePause;
        if (IsDragging) Time.timeScale = timeScaleBeforeDrag;
        if (IsMinigame) Time.timeScale = timeScaleBeforeMinigame;
    }

    private void Start()
    {
        Scores.Notify();
        StateChanged?.Invoke(State);
    }

    /// <summary>
    /// 모드의 규칙 세트로 새 판을 시작한다 (시작 화면에서 모드를 골랐을 때). 이후 재시작(R)은 같은 규칙 세트를 쓴다.
    /// </summary>
    public void StartGame(RuleSet rules)
    {
        LeaveTimeStop();
        // 손님 주문·굽기는 처음 쓸 때 그때의 규칙 세트로 만들어 두므로, 규칙 세트가 바뀌면 버리고 새로 만든다.
        if (orderBoard != null) { orderBoard.Failed -= OnOrderFailed; orderBoard.Arrived -= OnOrderArrived; }
        orderBoard = null;
        ovenBaker = null;
        reputation = null;
        ruleSet = rules;
        Restart();
    }

    /// <summary>
    /// 판을 비우고 모드 선택 화면(Ready)으로 간다 (타이틀에서 넘어올 때, 게임오버 뒤나 일시정지 중 모드 선택으로 돌아갈 때).
    /// 규칙 세트는 다음 StartGame에서 바뀐다. 끝나지 않은 판의 점수는 최고 점수에 제출하지 않는다.
    /// </summary>
    public void ShowModeSelect() => LeaveBoard(GameState.Ready);

    /// <summary>판을 비우고 타이틀 화면(Title)으로 간다 (일시정지 중 타이틀로 돌아갈 때). 끝나지 않은 판의 점수는 제출하지 않는다.</summary>
    public void ShowTitle() => LeaveBoard(GameState.Title);

    // 판을 비우고 판 밖 화면(타이틀·모드 선택)으로 간다. 최고 점수는 EndGame에서만 제출하므로 여기서 버린 판은 기록되지 않는다.
    private void LeaveBoard(GameState next)
    {
        LeaveTimeStop();
        ClearBoard();
        IsNewRecord = false;
        ClosedByPlayer = false;
        Scores.Reset();
        State = next;
        StateChanged?.Invoke(State);
    }

    /// <summary>일시정지한다: 시간을 멈추고 드롭·머지·판정·굽기·주문 시간을 쉰다. 플레이 중일 때만 (판매 중에는 안 됨).</summary>
    public bool Pause()
    {
        if (!IsPlaying) return false;
        timeScaleBeforePause = Time.timeScale;
        Time.timeScale = 0f;
        State = GameState.Paused;
        StateChanged?.Invoke(State);
        return true;
    }

    /// <summary>일시정지를 풀고 이어서 플레이한다. 일시정지 중일 때만.</summary>
    public bool Resume()
    {
        if (!IsPaused) return false;
        Time.timeScale = timeScaleBeforePause;
        State = GameState.Playing;
        StateChanged?.Invoke(State);
        return true;
    }

    /// <summary>
    /// 영업 모드에서 플레이어가 매장 문을 닫는다: 지금 매출 그대로 폐점(GameOver)하고 최고 점수에 제출한다.
    /// 일시정지 메뉴에서만 부르므로 일시정지 중이고 가게 평판이 켜져 있을 때만.
    /// </summary>
    public bool CloseShop()
    {
        if (!IsPaused || !ReputationEnabled) return false;
        LeaveTimeStop();
        ClosedByPlayer = true;
        EndGame();
        return true;
    }

    /// <summary>지금 점수가 이 모드의 최고 점수보다 높아 끝내면 기록이 저장되는지 (일시정지 메뉴 버튼 글자용).</summary>
    public bool WouldSetRecord => HasStarted && Score > BestScores.Get(ruleSet);

    /// <summary>
    /// 클래식 모드(가게 평판 없음)에서 플레이어가 죽기 전에 판을 끝낸다: 게임오버 화면으로 가고,
    /// 최고 점수는 신기록일 때만 저장된다 (EndGame의 제출이 같거나 낮은 점수는 저장하지 않는다). 일시정지 중일 때만.
    /// </summary>
    public bool EndRun()
    {
        if (!IsPaused || ReputationEnabled) return false;
        LeaveTimeStop();
        ClosedByPlayer = true;
        EndGame();
        return true;
    }

    // 판매·일시정지로 멈춘 시간을 되돌린다 (다른 화면으로 갈 때). 상태는 부르는 쪽이 바로 정한다.
    private void LeaveTimeStop()
    {
        if (IsSelling) EndSelling();
        if (IsPaused) Time.timeScale = timeScaleBeforePause;
        if (IsDragging) Time.timeScale = timeScaleBeforeDrag; // 끌던 조각은 ClearBoard가 버린다
        if (IsMinigame) Time.timeScale = timeScaleBeforeMinigame;
    }

    private void ClearBoard()
    {
        DiscardDelivery();
        DiscardDrag();
        EndSnatch(false);
        dragFilter = null;
        BakingHalted = false;
        InstantBaking = false;
        eventTimers.Clear();
        foreach (var piece in pieces) Destroy(piece.gameObject);
        pieces.Clear();
        swallowedSince.Clear();
        deadLineJudge.Reset();
    }

    public Piece SpawnPiece(int tier, Vector2 position) => SpawnPiece(DropSpec.Normal(tier), position);

    public Piece SpawnPiece(DropSpec spec, Vector2 position)
    {
        var piece = Instantiate(piecePrefab, position, Quaternion.identity, pieceRoot);
        piece.Setup(this, config, spec);
        if (spec.Kind == PieceKind.Dough) piece.StartBaking(Oven.BakeTime);
        pieces.Add(piece);
        RefreshSelectionLookIfSelling();
        return piece;
    }

    /// <summary>Piece가 머지 없이 부딪혔을 때 부른다. 플레이 중일 때만 알린다.</summary>
    public void ReportImpact(Piece piece, float speed)
    {
        if (!IsPlaying) return;
        PieceImpact?.Invoke(piece, speed);
    }

    /// <summary>Piece가 다른 조각과 닿았을 때 부른다. 머지되면 두 조각을 지우고 결과 조각을 만든다.</summary>
    public void RequestMerge(Piece a, Piece b)
    {
        if (!IsPlaying) return;
        // 소나기 반죽은 어떤 조각과도 머지하지 않고 휘핑크림도 바꾸지 않는다 (#90).
        if (a.IsDebris || b.IsDebris) return;

        // 휘핑크림: 처음 닿은 조각과 같은 단계로만 바꾼다. 머지는 계속 닿아 있는 동안 오는
        // 다음 접촉 콜백이 일반 판정으로 처리한다. 바뀐 뒤에는 휘핑크림이 아니므로 다른 접촉은 무시된다.
        if (MergeRule.TryGetWhipCreamTarget(a, b, config, out var whipCream, out int targetTier))
        {
            whipCream.BecomeTier(config, targetTier);
            RefreshSelectionLookIfSelling();
            WhipCreamChanged?.Invoke(targetTier);
            return;
        }

        // 오븐이 고장 나면 반죽끼리도 머지하지 않는다 (#90).
        if (BakingHalted && a.Kind == PieceKind.Dough && b.Kind == PieceKind.Dough) return;
        if (!MergeRule.TryGetResult(a, b, config, Oven.DoughMergeTier, out int newTier)) return;

        a.IsMerging = true;
        b.IsMerging = true;

        bool fromDough = a.Kind == PieceKind.Dough && b.Kind == PieceKind.Dough;
        Vector2 position = (a.Body.position + b.Body.position) * 0.5f;
        Vector2 velocity = (a.Body.linearVelocity + b.Body.linearVelocity) * 0.5f;

        RemovePiece(a);
        RemovePiece(b);

        var merged = SpawnPiece(newTier, position);
        merged.Body.linearVelocity = velocity;
        merged.BeginInflate(a.Radius, merged.MergeInflateDuration);
        merged.PlayMergePop();

        Scores.AddMergeScore(newTier);
        Merged?.Invoke(newTier, fromDough, position);
    }

    /// <summary>
    /// 손님 주문 판매를 시작한다: slot 카드를 고르고 시간을 멈춘다. 이미 판매 중이면 카드만 바꾸고 선택을 비운다.
    /// 플레이 중(또는 판매 중)이고 손님 주문이 켜져 있을 때만.
    /// </summary>
    public bool BeginSelling(int slot)
    {
        if (Board == null || slot < 0 || slot >= Orders.Count) return false;
        if (State == GameState.Playing)
        {
            timeScaleBeforeSelling = Time.timeScale;
            Time.timeScale = 0f;
            State = GameState.Selling;
            StateChanged?.Invoke(State);
        }
        else if (!IsSelling) return false;

        SellingSlot = slot;
        selected.Clear();
        RefreshSelectionLook();
        SellingChanged?.Invoke();
        return true;
    }

    /// <summary>판매를 그만두고 플레이로 돌아간다. 고른 조각은 판에 그대로 남는다.</summary>
    public void CancelSelling()
    {
        if (!IsSelling) return;
        EndSelling();
        SellingChanged?.Invoke();
    }

    /// <summary>판매 중인 주문이 원하고, 같은 단계를 아직 고르지 않은 일반 조각이면 true.</summary>
    public bool CanSelect(Piece piece)
    {
        if (!IsSelling || piece == null || piece.Kind != PieceKind.Normal || !pieces.Contains(piece)) return false;
        if (!Orders[SellingSlot].Contains(piece.Tier)) return false;
        foreach (var p in selected) if (p.Tier == piece.Tier) return false;
        return true;
    }

    /// <summary>판매할 조각을 고르거나, 이미 골랐으면 해제한다. 바뀌었으면 true.</summary>
    public bool ToggleSelect(Piece piece)
    {
        if (!IsSelling) return false;
        if (!selected.Remove(piece))
        {
            if (!CanSelect(piece)) return false;
            selected.Add(piece);
        }
        RefreshSelectionLook();
        SellingChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// 고른 조각을 팔아 주문을 완료한다: 조각은 손님에게 나가며 판에서 사라지고, 보너스를 받고, 그 자리에 새 주문이 뜬다.
    /// 품목을 모두 고르지 않았으면 false.
    /// </summary>
    public bool Sell()
    {
        if (!CanSell) return false;

        int slot = SellingSlot;
        // RemovePiece가 selected에서도 빼므로 복사본으로 돈다.
        var sold = selected.ToArray();
        PiecesSold?.Invoke(slot, sold);
        foreach (var piece in sold) RemovePiece(piece);

        var order = Board.Complete(slot);
        int bonus = Scores.AddOrderBonus(order, ruleSet.OrderBonusMultiplier);
        EndSelling();

        OrderCompleted?.Invoke(slot, order, bonus);
        OrdersChanged?.Invoke();
        SellingChanged?.Invoke();
        return true;
    }

    private void EndSelling()
    {
        selected.Clear();
        SellingSlot = -1;
        Time.timeScale = timeScaleBeforeSelling;
        State = GameState.Playing;
        RefreshSelectionLook();
        StateChanged?.Invoke(State);
    }

    // 판매 중: 고른 조각은 그대로, 고를 수 있는 조각은 조금, 나머지는 많이 어둡게.
    // 외곽선은 고를 수 있는 조각이 깜빡이고 고른 조각은 계속 켜진다 (#75). 판매 중이 아니면 모두 원래대로, 외곽선은 꺼짐.
    private void RefreshSelectionLook()
    {
        foreach (var piece in pieces)
        {
            bool chosen = IsSelling && selected.Contains(piece);
            bool selectable = IsSelling && !chosen && CanSelect(piece);
            float brightness = !IsSelling || chosen ? 1f : selectable ? selectableBrightness : unselectableBrightness;
            piece.SetBrightness(brightness);
            piece.SetSellGlow(chosen ? Piece.SellGlow.Selected : selectable ? Piece.SellGlow.Selectable : Piece.SellGlow.Off);
        }
    }

    // 판매 중에 조각이 생기거나 바뀌면(머지·굽기·휘핑크림 변신) 고를 수 있는지 다시 칠한다.
    // 지금은 판매 중에 시간이 멈춰 일어나지 않지만, 규칙이 바뀌어도 표시가 어긋나지 않게 둔다.
    private void RefreshSelectionLookIfSelling()
    {
        if (IsSelling) RefreshSelectionLook();
    }

    // 쿨타임이 끝나 새 주문이 붙음: 카드가 새로 나타나도록 알린다.
    private void OnOrderArrived(int slot) => OrdersChanged?.Invoke();

    private void OnOrderFailed(int slot, CustomerOrder order)
    {
        OrderFailed?.Invoke(slot, order);
        OrdersChanged?.Invoke();
        if (Reputation != null) LoseHeart(HeartLossCause.OrderFailed);
    }

    // 하트 하나를 잃고 판정 유예를 시작한다. 0이 되면 폐점(게임오버).
    private void LoseHeart(HeartLossCause cause)
    {
        if (!IsPlaying || Reputation.IsClosed) return;
        Reputation.Lose();
        HeartLost?.Invoke(cause, Reputation.Hearts);
        if (Reputation.IsClosed) EndGame();
    }

    /// <summary>
    /// 웨딩케이크 하나를 바로 배달한다 (영업 모드, 연출 없음): BeginDelivery 다음 바로 CompleteDelivery.
    /// 배달할 수 없으면 false.
    /// </summary>
    public bool Deliver()
    {
        var cake = BeginDelivery();
        return cake != null && CompleteDelivery(cake);
    }

    /// <summary>
    /// 배달 연출을 시작한다: 판에 가장 먼저 생긴 웨딩케이크를 판에서 빼서(조각 목록·경계선 판정·다음 배달에서 제외)
    /// 물리를 끄고 돌려준다. 케이크를 옮기는 건 연출 쪽이 한다. 보상은 CompleteDelivery에서 받는다.
    /// 배달할 수 없거나 이미 배달 중이면 null.
    /// </summary>
    public Piece BeginDelivery()
    {
        if (!CanDeliver) return null;
        var cake = FindDeliverable();
        pieces.Remove(cake);
        selected.Remove(cake);
        cake.Body.simulated = false;
        delivering = cake;
        return cake;
    }

    /// <summary>
    /// 배달을 끝낸다: 끌려가던 케이크를 지우고 배달 점수를 받고, 하트가 최대보다 적으면 하트 +1도 받는다.
    /// 그사이 판이 끝나서(게임오버·다시 시작·판 나가기) 케이크가 버려졌으면 false.
    /// </summary>
    public bool CompleteDelivery(Piece cake)
    {
        if (cake == null || cake != delivering || !IsPlaying) return false;
        delivering = null;
        Destroy(cake.gameObject);

        int score = Scores.AddDeliveryScore(ruleSet.DeliveryScoreMultiplier);
        bool heart = Reputation.Recover();
        if (heart) HeartGained?.Invoke(Reputation.Hearts);
        Delivered?.Invoke(score, heart);
        return true;
    }

    // ---- 앞발 드래그 (#89) ----

    /// <summary>
    /// 앞발로 집을 수 있는 조각을 정한다. 호출하는 쪽(오븐 고장·예열 같은 이벤트)이 "지금 무엇을 오븐에 넣을 수 있는지"를 정해 넘기고,
    /// 넣을 수 없게 되면 null로 거둔다. 넘기는 동안 집을 수 있는 조각은 외곽선이 은은하게 빛난다 (판매 발광과 같은 방식).
    /// 조건은 매 프레임 다시 읽는다. 판이 끝나면(다시 시작·모드 선택·타이틀) 지워진다.
    /// </summary>
    public void SetDragFilter(Func<Piece, bool> filter) => dragFilter = filter;

    // 포인터가 올라가 있는 집을 수 있는 조각. 이 조각만 외곽선이 깜빡인다 (항상 빛나지 않게).
    private Piece grabHover;
    public void SetGrabHover(Piece piece) => grabHover = piece;

    /// <summary>지금 이 조각을 앞발로 집을 수 있는지: 플레이 중이고, 판 위의 머지 중이 아닌 조각이며, 필터가 허락한다.</summary>
    public bool CanGrab(Piece piece) =>
        IsPlaying && dragFilter != null && piece != null && !piece.IsMerging && pieces.Contains(piece) && dragFilter(piece);

    /// <summary>
    /// 조각을 집는다: 시간이 멈추고(드롭·머지·판정·굽기·주문·이벤트 시간), 조각은 판 물리와 경계선 판정에서 빠진다.
    /// 집은 자리는 기억해 둔다. 집을 수 없는 조각이면 false.
    /// </summary>
    public bool BeginPieceDrag(Piece piece)
    {
        if (!CanGrab(piece)) return false;

        dragHomeIndex = pieces.IndexOf(piece);
        dragHomePosition = piece.Body.position;
        dragHomeAngle = piece.Body.rotation;
        pieces.RemoveAt(dragHomeIndex);
        piece.Body.linearVelocity = Vector2.zero;
        piece.Body.angularVelocity = 0f;
        piece.Body.simulated = false;
        piece.SetSellGlow(Piece.SellGlow.Off);
        piece.SetLifted(true);
        dragging = piece;

        timeScaleBeforeDrag = Time.timeScale;
        Time.timeScale = 0f;
        State = GameState.Dragging;
        StateChanged?.Invoke(State);
        PieceDragStarted?.Invoke(piece);
        return true;
    }

    /// <summary>끌고 있는 조각을 월드 좌표로 옮긴다 (앞발이 포인터를 따라갈 때).</summary>
    public void MoveDraggedPiece(Vector2 world)
    {
        if (dragging != null) dragging.transform.position = new Vector3(world.x, world.y, dragging.transform.position.z);
    }

    /// <summary>
    /// 드래그를 끝낸다. inOven이면 조각은 오븐에 들어가 판에서 사라지고(점수 없음), 아니면 집었던 자리·원래 순서로 돌아가
    /// 다시 판 물리를 받는다. 어느 쪽이든 시간이 다시 흐른다. 끌고 있지 않으면 false.
    /// </summary>
    public bool EndPieceDrag(bool inOven)
    {
        if (!IsDragging || dragging == null) return false;

        var piece = dragging;
        dragging = null;
        Time.timeScale = timeScaleBeforeDrag;
        State = GameState.Playing;

        if (!inOven)
        {
            piece.SetLifted(false);
            piece.transform.SetPositionAndRotation(
                new Vector3(dragHomePosition.x, dragHomePosition.y, piece.transform.position.z),
                Quaternion.Euler(0f, 0f, dragHomeAngle));
            piece.Body.position = dragHomePosition;
            piece.Body.rotation = dragHomeAngle;
            piece.Body.simulated = true;
            pieces.Insert(Mathf.Min(dragHomeIndex, pieces.Count), piece);
        }

        StateChanged?.Invoke(State);
        PieceDragEnded?.Invoke(piece, inOven);
        if (inOven) Destroy(piece.gameObject);
        return true;
    }

    // ---- 오븐 예열 (#93) ----

    /// <summary>반죽이 바로 구워지는 시간을 켜거나(true) 끈다. 켜 두면 판의 반죽도 새로 나오는 반죽도 다음 프레임에 구워진다. 판이 끝나면 꺼진다.</summary>
    public void SetInstantBaking(bool on) => InstantBaking = on;

    /// <summary>
    /// 판 위의 굽기 전 반죽을 모두 바로 굽는다 (오븐 예열이 끝나는 순간). 발현 단계는 평소 굽기와 같은 가중치로 뽑는다.
    /// 소나기 반죽·머지 중인 반죽은 건드리지 않는다. 구워진 반죽 수를 돌려준다.
    /// </summary>
    public int BakeAllDoughNow()
    {
        int count = 0;
        foreach (var piece in pieces.ToArray())
        {
            if (piece.Kind != PieceKind.Dough || piece.IsDebris || piece.IsMerging) continue;
            int tier = Oven.PickTier();
            piece.Bake(config, tier, Oven.InflateDuration);
            DoughBaked?.Invoke(tier, piece.Body.position);
            count++;
        }
        if (count > 0) RefreshSelectionLookIfSelling();
        return count;
    }

    // ---- 오븐 고장 (#90) ----

    /// <summary>오븐 고장으로 굽기를 멈추거나(true) 다시 돌린다(false). 멈추는 동안 반죽 굽기 타이머와 반죽끼리 머지가 선다.</summary>
    public void SetBakingHalted(bool halted) => BakingHalted = halted;

    /// <summary>
    /// 온도 맞추기를 시작한다: 시간이 멈춘다 (드롭·머지·판정·굽기·주문·이벤트 시간). 플레이 중일 때만, 아니면 false.
    /// </summary>
    public bool BeginMinigame()
    {
        if (!IsPlaying) return false;
        timeScaleBeforeMinigame = Time.timeScale;
        Time.timeScale = 0f;
        State = GameState.Minigame;
        StateChanged?.Invoke(State);
        return true;
    }

    /// <summary>온도 맞추기를 끝내고 시간이 다시 흐르게 한다. 온도 맞추기 중이 아니면 false.</summary>
    public bool EndMinigame()
    {
        if (!IsMinigame) return false;
        Time.timeScale = timeScaleBeforeMinigame;
        State = GameState.Playing;
        StateChanged?.Invoke(State);
        return true;
    }

    /// <summary>
    /// 소나기 반죽을 positions 자리마다 하나씩 만든다. 그을린 색이고 굽기·머지가 없으며 경계선 판정은 받는다.
    /// 만든 조각들을 돌려준다.
    /// </summary>
    public List<Piece> SpawnDebris(IReadOnlyList<Vector2> positions, Color tint)
    {
        var made = new List<Piece>(positions.Count);
        foreach (var position in positions)
        {
            var piece = Instantiate(piecePrefab, position, Quaternion.identity, pieceRoot);
            piece.Setup(this, config, DropSpec.Dough);
            piece.MakeDebris(tint);
            pieces.Add(piece);
            made.Add(piece);
        }
        RefreshSelectionLookIfSelling();
        return made;
    }

    /// <summary>판 위의 소나기 반죽을 모두 지운다. 지운 자리(월드)를 돌려준다.</summary>
    public List<Vector2> ClearDebris()
    {
        var gone = new List<Vector2>();
        for (int i = pieces.Count - 1; i >= 0; i--)
        {
            if (!pieces[i].IsDebris) continue;
            gone.Add(pieces[i].Body.position);
            RemovePiece(pieces[i]);
        }
        return gone;
    }

    // ---- 생쥐 출몰 (#91) ----

    /// <summary>생쥐가 지금 물고 있는 조각. 없으면 null. 판 조각 목록·물리에서 빠져 있다.</summary>
    public Piece SnatchedPiece => snatched;

    /// <summary>
    /// 생쥐가 조각을 문다: 조각은 판 조각 목록·물리·경계선 판정에서 빠지고 생쥐가 옮긴다. 시간은 멈추지 않는다.
    /// 플레이 중이 아니거나, 이미 물고 있거나, 판 위의 머지 중이 아닌 조각이 아니면 false.
    /// </summary>
    public bool BeginSnatch(Piece piece)
    {
        if (!IsPlaying || snatched != null || piece == null || piece.IsMerging || !pieces.Contains(piece)) return false;

        pieces.Remove(piece);
        selected.Remove(piece);
        piece.Body.linearVelocity = Vector2.zero;
        piece.Body.angularVelocity = 0f;
        piece.Body.simulated = false;
        piece.SetSellGlow(Piece.SellGlow.Off);
        piece.SetLifted(true);
        snatched = piece;
        return true;
    }

    /// <summary>물고 있는 조각을 월드 좌표로 옮긴다 (생쥐가 끌 때).</summary>
    public void MoveSnatched(Vector2 world)
    {
        if (snatched != null) snatched.transform.position = new Vector3(world.x, world.y, snatched.transform.position.z);
    }

    /// <summary>
    /// 생쥐가 조각을 놓는다. restoreAt이 있으면(쫓아냄) 그 자리에서 다시 판 물리를 받고, 없으면(놓침) 점수 없이 사라진다 (하트는 그대로).
    /// 물고 있지 않으면 false.
    /// </summary>
    public bool EndSnatch(bool restore, Vector2 restoreAt = default)
    {
        if (snatched == null) return false;

        var piece = snatched;
        snatched = null;
        if (!restore)
        {
            Destroy(piece.gameObject);
            return true;
        }

        piece.SetLifted(false);
        piece.transform.position = new Vector3(restoreAt.x, restoreAt.y, piece.transform.position.z);
        piece.Body.position = restoreAt;
        piece.Body.simulated = true;
        pieces.Add(piece);
        RefreshSelectionLookIfSelling();
        return true;
    }

    /// <summary>
    /// 생쥐가 조각을 물고 화면 밖으로 달아났다: 조각은 사라지고 그 단계의 score만큼 점수(영업 매출·클래식 혈당)를 잃는다.
    /// 물고 있지 않으면 0. 잃은 점수를 돌려준다.
    /// </summary>
    public int LoseSnatchedPiece()
    {
        if (snatched == null) return 0;
        int lost = ruleSet != null ? Scores.SubtractStolenPenalty(snatched.Tier, ruleSet.MouseStolenPenaltyMultiplier) : 0;
        EndSnatch(false);
        if (lost > 0) StolenPenalty?.Invoke(lost);
        return lost;
    }

    // 끌던 조각을 버린다 (끌던 중 판이 끝날 때).
    private void DiscardDrag()
    {
        if (dragging == null) return;
        Destroy(dragging.gameObject);
        dragging = null;
    }

    // 앞발로 집을 수 있는 조각은 외곽선이 깜빡인다. 판매 중에는 판매 발광이 우선이라 건드리지 않는다.
    // 필터도 없고 켜 둔 발광도 없으면 아무것도 하지 않는다 (이벤트가 없는 판은 지금과 똑같다).
    private void LateUpdate()
    {
        if (IsSelling) return;
        if (dragFilter == null && !dragGlowShown) return;

        bool any = false;
        foreach (var piece in pieces)
        {
            bool glow = piece == grabHover && CanGrab(piece);
            any |= glow;
            var want = glow ? Piece.SellGlow.Oven : Piece.SellGlow.Off;
            if (piece.CurrentGlow != want) piece.SetSellGlow(want);
        }
        dragGlowShown = any;
    }

    // 끌려가던 케이크를 보상 없이 버린다 (판이 끝날 때).
    private void DiscardDelivery()
    {
        if (delivering == null) return;
        Destroy(delivering.gameObject);
        delivering = null;
    }

    // 판 위 웨딩케이크(최고 단계 일반 조각) 중 가장 먼저 생긴 것. 조각은 생길 때 목록 끝에 붙으므로 목록 앞쪽이 먼저 생긴 것이다.
    private Piece FindDeliverable()
    {
        foreach (var piece in pieces)
            if (piece.Kind == PieceKind.Normal && piece.Tier == config.MaxTier && !piece.IsMerging) return piece;
        return null;
    }

    private void RemovePiece(Piece piece)
    {
        pieces.Remove(piece);
        selected.Remove(piece);
        Destroy(piece.gameObject);
    }

    // ---- 판 가두기 ----
    // 머지·굽기로 조각이 갑자기 커지면 이웃·벽과 깊게 겹친다. 겹침이 벽 두께의 절반을 넘으면 물리가 조각을
    // 벽 바깥쪽으로 밀어내 (여러 겹 눌린 조각이 부르르 떨다) 판 밖으로 빠진다. 안쪽 면 기준으로 매 물리 스텝
    // 되밀어 깊은 겹침 자체를 막는다. 판 모양은 Container의 벽·바닥 콜라이더에서 읽는다.
    private bool trayResolved;
    private Rect trayInner;
    private bool trayFound;

    private void ResolveTray()
    {
        trayResolved = true;
        // 한 스텝에 풀 수 있는 겹침을 늘려 눌린 더미가 덜 떤다 (ProjectSettings는 건드리지 않고 실행 중에 지정).
        Physics2D.positionIterations = Mathf.Max(Physics2D.positionIterations, 8);

        var container = GameObject.Find("Container");
        if (container == null) return;
        BoxCollider2D left = null, right = null, floor = null;
        foreach (var box in container.GetComponentsInChildren<BoxCollider2D>())
        {
            switch (box.name)
            {
                case "WallLeft": left = box; break;
                case "WallRight": right = box; break;
                case "Floor": floor = box; break;
            }
        }
        if (left == null || right == null || floor == null) return;
        float minX = left.bounds.max.x, maxX = right.bounds.min.x, minY = floor.bounds.max.y;
        trayInner = Rect.MinMaxRect(minX, minY, maxX, minY + 100f);
        trayFound = true;
    }

    private void FixedUpdate()
    {
        if (!trayResolved) ResolveTray();
        if (!trayFound) return;
        foreach (var piece in pieces) piece.ConfineTo(trayInner);
        ExpelSwallowed();
    }

    // 사방이 꽉 막힌 판에서 연쇄 머지로 큰 조각이 생기면 이웃을 못 밀어내 작은 조각이 그 안에 삼켜져 낀다.
    // 막 생긴 큰 조각 안에 중심이 들어간 작은 조각은 밖으로 밀어내고, 그래도 못 나오면 위쪽 빈자리로 옮긴다.
    private readonly Dictionary<Piece, float> swallowedSince = new Dictionary<Piece, float>();
    private readonly List<Piece> swallowedNow = new List<Piece>();
    private const float SwallowWatchSeconds = 1.5f;
    private const float SwallowLiftAfter = 0.4f;

    private void ExpelSwallowed()
    {
        swallowedNow.Clear();
        foreach (var big in pieces)
        {
            if (big.IsMerging || Time.time - big.SpawnTime > SwallowWatchSeconds) continue;
            foreach (var small in pieces)
            {
                if (small == big || small.Radius >= big.Radius || !big.ContainsPoint(small.Body.position)) continue;
                swallowedNow.Add(small);
                if (!swallowedSince.TryGetValue(small, out float since)) swallowedSince[small] = since = Time.time;
                if (Time.time - since > SwallowLiftAfter) LiftToFreeSpot(small);
                else big.Expel(small);
            }
        }
        if (swallowedSince.Count == 0) return;
        List<Piece> done = null;
        foreach (var kv in swallowedSince)
            if (kv.Key == null || !swallowedNow.Contains(kv.Key)) (done ??= new List<Piece>()).Add(kv.Key);
        if (done != null) foreach (var k in done) swallowedSince.Remove(k);
    }

    // 밀어내도 안 되는 조각을 지금 자리 위쪽의 처음 빈자리로 옮긴다.
    private void LiftToFreeSpot(Piece piece)
    {
        Vector2 pos = piece.Body.position;
        float step = Mathf.Max(0.2f, piece.Radius);
        for (int i = 1; i <= 40; i++)
        {
            var candidate = new Vector2(pos.x, pos.y + step * i);
            if (candidate.y + piece.Radius > trayInner.yMin + 12f) break;
            bool free = true;
            foreach (var hit in Physics2D.OverlapCircleAll(candidate, piece.Radius * 0.95f))
            {
                if (hit.attachedRigidbody == piece.Body) continue;
                free = false;
                break;
            }
            if (!free) continue;
            piece.Body.position = candidate;
            piece.Body.linearVelocity = Vector2.zero;
            swallowedSince.Remove(piece);
            return;
        }
    }

    private void Update()
    {
        if (!IsPlaying) return;

        eventTimers.Tick(Time.deltaTime);
        if (!IsPlaying) return; // 타이머 콜백이 상태를 바꿨을 수 있다
        Board?.Tick(Time.deltaTime);
        if (!IsPlaying) return; // 주문 실패로 하트가 0이 되어 폐점
        BakeDough();

        if (Reputation != null) JudgeDeadLinePerPiece();
        else if (deadLineJudge.Tick(pieces, deadLine.position.y, Time.time, Time.deltaTime, spawnGraceTime, gameOverDelay))
            EndGame();
    }

    // 영업 모드: 게임오버 대신, gameOverDelay를 넘긴 조각 하나만 점수 없이 지우고 하트 -1.
    // 하트를 잃은 직후 유예 동안은 판정을 쉬고 조각별 시간은 멈춰 둔다 (docs/game-design.md).
    private void JudgeDeadLinePerPiece()
    {
        Reputation.Tick(Time.deltaTime);
        if (Reputation.InGrace)
        {
            deadLineJudge.Hold(pieces, deadLine.position.y);
            return;
        }

        var over = deadLineJudge.TickPerPiece(pieces, deadLine.position.y, Time.time, Time.deltaTime,
            spawnGraceTime, gameOverDelay);
        if (over == null) return;
        RemovePiece(over);
        LoseHeart(HeartLossCause.OverLine);
    }

    // 다 구워진 반죽을 가중치로 뽑은 단계의 일반 조각으로 바꾼다. 경계선 판정보다 먼저 해서
    // 구워지는 순간 받는 spawnGraceTime 유예가 같은 프레임의 판정에 바로 적용되게 한다.
    private void BakeDough()
    {
        if (BakingHalted) return;
        if (InstantBaking) BakeAllDoughNow();
        Oven.Tick(pieces, Time.deltaTime, bakedThisFrame);
        foreach (var piece in bakedThisFrame)
        {
            int tier = Oven.PickTier();
            piece.Bake(config, tier, Oven.InflateDuration);
            RefreshSelectionLookIfSelling();
            DoughBaked?.Invoke(tier, piece.Body.position);
        }
    }

    private void EndGame()
    {
        State = GameState.GameOver;
        DiscardDelivery();
        foreach (var piece in pieces) piece.Body.simulated = false;
        // 게임오버·폐점·매장 문 닫기 모두 여기서 이 모드의 최고 점수를 제출한다. 같은 점수는 신기록이 아니다.
        IsNewRecord = BestScores.Submit(ruleSet, Score);
        if (IsNewRecord) BestScore = Score;
        StateChanged?.Invoke(State);
    }

    /// <summary>지금 규칙 세트(모드)를 그대로 두고 새 판을 시작한다.</summary>
    public void Restart()
    {
        LeaveTimeStop();
        ClearBoard();
        BestScore = BestScores.Get(ruleSet);
        IsNewRecord = false;
        ClosedByPlayer = false;
        State = GameState.Playing;
        Scores.Reset();
        Reputation?.Reset();
        if (Board != null)
        {
            Board.Reset();
            OrdersChanged?.Invoke();
        }
        StateChanged?.Invoke(State);
        Restarted?.Invoke();
    }
}

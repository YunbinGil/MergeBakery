using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 한 판을 조율한다: 상태, 판 위 조각 목록, 재시작.
/// 머지 판정은 MergeRule, 점수는 ScoreKeeper, 게임오버 판정은 DeadLineJudge, 드롭 단계 뽑기는 DropPicker,
/// 손님 주문은 OrderBoard가 맡는다.
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum GameState { Playing, GameOver }

    [SerializeField] private PieceTierConfig config;
    [Tooltip("이 판에 켤 변형 규칙. 비어 있으면 모든 규칙이 꺼진 기본 규칙")]
    [SerializeField] private RuleSet ruleSet;
    [SerializeField] private Piece piecePrefab;
    [SerializeField] private Transform pieceRoot;
    [SerializeField] private Transform deadLine;
    [SerializeField] private InputActionReference restartAction;

    [Header("게임오버")]
    [Tooltip("드롭·머지 직후 이 시간 동안은 경계선 판정에서 뺀다")]
    [SerializeField] private float spawnGraceTime = 1f;
    [Tooltip("조각이 경계선 위에 이 시간 이상 머무르면 게임오버")]
    [SerializeField] private float gameOverDelay = 2f;

    private readonly List<Piece> pieces = new List<Piece>();
    private readonly DeadLineJudge deadLineJudge = new DeadLineJudge();
    private ScoreKeeper scoreKeeper;
    private OrderBoard orderBoard;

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
            }
            return orderBoard;
        }
    }

    public GameState State { get; private set; } = GameState.Playing;
    public bool IsPlaying => State == GameState.Playing;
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
    /// <summary>이 판에 손님 주문 규칙이 켜져 있는지.</summary>
    public bool OrdersEnabled => ruleSet != null && ruleSet.CustomerOrders;
    /// <summary>슬롯 순서(화면 위 카드부터)의 주문 목록. 손님 주문이 꺼져 있으면 비어 있다.</summary>
    public IReadOnlyList<CustomerOrder> Orders => Board != null ? Board.Orders : Array.Empty<CustomerOrder>();

    public event Action<int> ScoreChanged;
    public event Action<GameState> StateChanged;
    public event Action Restarted;
    /// <summary>주문 목록이 바뀜 (품목 채움, 완료·실패로 새 주문, 재시작). 남은 시간은 매 프레임 Orders에서 읽는다.</summary>
    public event Action OrdersChanged;
    /// <summary>조각 하나가 주문 품목을 채움 (슬롯, 그 주문, 단계). 다 채웠으면 OrderCompleted가 뒤따른다.</summary>
    public event Action<int, CustomerOrder, int> OrderFilled;
    /// <summary>주문을 다 채움 (슬롯, 완료된 주문, 받은 보너스). 슬롯에는 이미 새 주문이 들어가 있다.</summary>
    public event Action<int, CustomerOrder, int> OrderCompleted;
    /// <summary>주문 실패: 제한 시간 초과 (슬롯, 실패한 주문). 슬롯에는 이미 새 주문이 들어가 있다. 영업 모드 하트(#12)가 받는다.</summary>
    public event Action<int, CustomerOrder> OrderFailed;

    private void OnEnable()
    {
        restartAction.action.performed += OnRestartPerformed;
        restartAction.action.Enable();
    }

    private void OnDisable()
    {
        restartAction.action.performed -= OnRestartPerformed;
        restartAction.action.Disable();
    }

    private void Start()
    {
        Scores.Notify();
        StateChanged?.Invoke(State);
    }

    private void OnRestartPerformed(InputAction.CallbackContext _)
    {
        if (State == GameState.GameOver) Restart();
    }

    public Piece SpawnPiece(int tier, Vector2 position) => SpawnPiece(DropSpec.Normal(tier), position);

    public Piece SpawnPiece(DropSpec spec, Vector2 position)
    {
        var piece = Instantiate(piecePrefab, position, Quaternion.identity, pieceRoot);
        piece.Setup(this, config, spec);
        pieces.Add(piece);
        return piece;
    }

    /// <summary>Piece가 다른 조각과 닿았을 때 부른다. 머지되면 두 조각을 지우고 결과 조각을 만든다.</summary>
    public void RequestMerge(Piece a, Piece b)
    {
        if (!IsPlaying) return;

        // 휘핑크림: 처음 닿은 조각과 같은 단계로만 바꾼다. 머지는 계속 닿아 있는 동안 오는
        // 다음 접촉 콜백이 일반 판정으로 처리한다. 바뀐 뒤에는 휘핑크림이 아니므로 다른 접촉은 무시된다.
        if (MergeRule.TryGetWhipCreamTarget(a, b, config, out var whipCream, out int targetTier))
        {
            whipCream.BecomeTier(config, targetTier);
            TryFillOrder(whipCream);
            return;
        }

        if (!MergeRule.TryGetResult(a, b, config, out int newTier)) return;

        a.IsMerging = true;
        b.IsMerging = true;

        Vector2 position = (a.Body.position + b.Body.position) * 0.5f;
        Vector2 velocity = (a.Body.linearVelocity + b.Body.linearVelocity) * 0.5f;

        RemovePiece(a);
        RemovePiece(b);

        var merged = SpawnPiece(newTier, position);
        merged.Body.linearVelocity = velocity;

        // 머지 점수는 주문을 채워 조각이 사라져도 그대로 받는다.
        Scores.AddMergeScore(newTier);
        TryFillOrder(merged);
    }

    /// <summary>
    /// 손님 주문: 조각이 어떤 단계로 막 정해졌을 때 부른다 (머지 결과, 휘핑크림 변신, 이후 반죽 발현 #10).
    /// 그 단계를 원하는 카드가 있으면 품목 하나를 채우고 조각은 손님에게 나가며 판에서 사라진다.
    /// 판에 이미 있던 조각은 나중에 뜬 주문을 채우지 않는다.
    /// </summary>
    private bool TryFillOrder(Piece piece)
    {
        if (Board == null || piece.Kind != PieceKind.Normal) return false;

        int tier = piece.Tier;
        if (!Board.TryFill(tier, out int slot, out var order)) return false;

        // 같은 프레임의 다른 접촉 콜백이 이 조각으로 머지·변신하지 않게 한다.
        piece.IsMerging = true;
        RemovePiece(piece);

        OrderFilled?.Invoke(slot, order, tier);
        if (order.IsComplete)
        {
            int bonus = Scores.AddOrderBonus(order, ruleSet.OrderBonusMultiplier);
            OrderCompleted?.Invoke(slot, order, bonus);
        }
        OrdersChanged?.Invoke();
        return true;
    }

    private void OnOrderFailed(int slot, CustomerOrder order)
    {
        OrderFailed?.Invoke(slot, order);
        OrdersChanged?.Invoke();
    }

    private void RemovePiece(Piece piece)
    {
        pieces.Remove(piece);
        Destroy(piece.gameObject);
    }

    private void Update()
    {
        if (!IsPlaying) return;

        Board?.Tick(Time.deltaTime);

        bool over = deadLineJudge.Tick(pieces, deadLine.position.y, Time.time, Time.deltaTime,
            spawnGraceTime, gameOverDelay);
        // 변형 규칙 자리: 영업 모드는 여기서 게임오버 대신 하트를 깎는다 (docs/game-design.md)
        if (over) EndGame();
    }

    private void EndGame()
    {
        State = GameState.GameOver;
        foreach (var piece in pieces) piece.Body.simulated = false;
        StateChanged?.Invoke(State);
    }

    public void Restart()
    {
        foreach (var piece in pieces) Destroy(piece.gameObject);
        pieces.Clear();
        deadLineJudge.Reset();
        State = GameState.Playing;
        Scores.Reset();
        if (Board != null)
        {
            Board.Reset();
            OrdersChanged?.Invoke();
        }
        StateChanged?.Invoke(State);
        Restarted?.Invoke();
    }
}

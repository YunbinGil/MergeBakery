using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 한 판을 조율한다: 상태, 판 위 조각 목록, 재시작.
/// 머지 판정은 MergeRule, 점수는 ScoreKeeper, 게임오버 판정은 DeadLineJudge, 드롭 단계 뽑기는 DropPicker가 맡는다.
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

    public event Action<int> ScoreChanged;
    public event Action<GameState> StateChanged;
    public event Action Restarted;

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

        Scores.AddMergeScore(newTier);
        // 변형 규칙 자리: 손님 주문 — 새로 생긴 조각이 주문 목표면 주문 완료 처리 (docs/game-design.md)
    }

    private void RemovePiece(Piece piece)
    {
        pieces.Remove(piece);
        Destroy(piece.gameObject);
    }

    private void Update()
    {
        if (!IsPlaying) return;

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
        StateChanged?.Invoke(State);
        Restarted?.Invoke();
    }
}

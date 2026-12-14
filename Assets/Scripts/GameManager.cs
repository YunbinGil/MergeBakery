using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 한 판의 상태·점수·머지·게임오버·재시작을 관리한다.
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum GameState { Playing, GameOver }

    [SerializeField] private PieceTierConfig config;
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
    private float overLineTimer;

    public GameState State { get; private set; } = GameState.Playing;
    public bool IsPlaying => State == GameState.Playing;
    public int Score { get; private set; }
    public PieceTierConfig Config => config;
    public IReadOnlyList<Piece> Pieces => pieces;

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
        ScoreChanged?.Invoke(Score);
        StateChanged?.Invoke(State);
    }

    private void OnRestartPerformed(InputAction.CallbackContext _)
    {
        if (State == GameState.GameOver) Restart();
    }

    public Piece SpawnPiece(int tier, Vector2 position)
    {
        var piece = Instantiate(piecePrefab, position, Quaternion.identity, pieceRoot);
        piece.Setup(this, config, tier);
        pieces.Add(piece);
        return piece;
    }

    public void RequestMerge(Piece a, Piece b)
    {
        if (!IsPlaying) return;
        if (a.IsMerging || b.IsMerging) return;
        if (a.Tier != b.Tier || a.Tier >= config.MaxTier) return;

        a.IsMerging = true;
        b.IsMerging = true;

        Vector2 position = (a.Body.position + b.Body.position) * 0.5f;
        Vector2 velocity = (a.Body.linearVelocity + b.Body.linearVelocity) * 0.5f;
        int newTier = a.Tier + 1;

        RemovePiece(a);
        RemovePiece(b);

        var merged = SpawnPiece(newTier, position);
        merged.Body.linearVelocity = velocity;

        AddScore(config.Get(newTier).score);    }

    private void RemovePiece(Piece piece)
    {
        pieces.Remove(piece);
        Destroy(piece.gameObject);
    }

    private void AddScore(int amount)
    {
        Score += amount;
        ScoreChanged?.Invoke(Score);
    }

    private void Update()
    {
        if (!IsPlaying) return;

        bool anyOverLine = false;
        float lineY = deadLine.position.y;
        foreach (var piece in pieces)
        {
            if (Time.time - piece.SpawnTime < spawnGraceTime) continue;
            if (piece.Body.position.y + piece.Radius > lineY)
            {
                anyOverLine = true;
                break;
            }
        }

        overLineTimer = anyOverLine ? overLineTimer + Time.deltaTime : 0f;
        if (overLineTimer >= gameOverDelay) EndGame();
    }

    private void EndGame()
    {
        State = GameState.GameOver;
        foreach (var piece in pieces) piece.Body.simulated = false;
        StateChanged?.Invoke(State);    }

    public void Restart()
    {
        foreach (var piece in pieces) Destroy(piece.gameObject);
        pieces.Clear();
        overLineTimer = 0f;
        Score = 0;
        State = GameState.Playing;
        ScoreChanged?.Invoke(Score);
        StateChanged?.Invoke(State);
        Restarted?.Invoke();    }
}

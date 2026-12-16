using System.Collections.Generic;

/// <summary>
/// 조각 윗면이 경계선 위에 머문 시간을 재서 판정한다. 판정만 하고 게임을 끝내거나 조각을 지우지는 않는다.
/// 진행 상황(Status, Progress)은 읽기 전용으로 내보내 Hud가 그린다.
/// </summary>
/// <remarks>
/// 두 가지 판정이 있다 (docs/game-design.md):
/// - 기본 규칙(<see cref="Tick"/>): 판 전체 타이머. 선 위에 조각이 하나라도 있으면 시간을 쌓고, gameOverDelay 이상이면 게임오버.
/// - 영업 모드(<see cref="TickPerPiece"/>): 조각마다 따로 시간을 잰다. gameOverDelay를 넘긴 조각 하나를 돌려주면
///   GameManager가 그 조각만 지우고 하트를 깎는다. 다른 조각은 각자 시간을 이어 간다.
///   하트를 잃은 직후 유예 동안은 <see cref="Hold"/>로 판정을 쉬며, 조각별 시간은 멈춰 둔다 (0으로 되돌리지 않음).
/// 반죽이 구워지는 순간의 유예는 Piece.Bake가 SpawnTime을 다시 정해서 spawnGraceTime이 그대로 적용된다 (#10).
/// </remarks>
public class DeadLineJudge
{
    public enum LineStatus
    {
        /// <summary>경계선 위에 조각이 없다.</summary>
        None,
        /// <summary>경계선 위 조각이 모두 유예 중(spawnGraceTime, 하트를 잃은 직후)이라 시간을 쌓지 않는다.</summary>
        GraceOnly,
        /// <summary>유예가 끝난 조각이 경계선 위에 있어 시간을 쌓는 중.</summary>
        Counting,
    }

    private float overLineTimer;
    // 영업 모드: 조각별로 경계선 위에 머문 시간. 선 아래로 내려가거나 판에서 사라진 조각은 빠진다.
    private Dictionary<Piece, float> pieceTimers = new Dictionary<Piece, float>();
    private Dictionary<Piece, float> nextPieceTimers = new Dictionary<Piece, float>();

    public LineStatus Status { get; private set; } = LineStatus.None;

    /// <summary>
    /// 쌓인 시간 / gameOverDelay (0~1). 판정이 난 프레임에 1.
    /// 영업 모드에서는 가장 오래 머문 조각 기준.
    /// </summary>
    public float Progress { get; private set; }

    /// <summary>
    /// 기본 규칙 한 프레임 판정. spawnGraceTime 안의 조각은 빼고, 하나라도 선 위에 있으면 시간을 쌓는다.
    /// 쌓인 시간이 gameOverDelay 이상이면 true.
    /// </summary>
    public bool Tick(IReadOnlyList<Piece> pieces, float lineY, float now, float deltaTime,
        float spawnGraceTime, float gameOverDelay)
    {
        bool anyOverLine = false;
        bool anyGraceOverLine = false;
        foreach (var piece in pieces)
        {
            if (!IsOverLine(piece, lineY)) continue;
            if (InSpawnGrace(piece, now, spawnGraceTime))
            {
                anyGraceOverLine = true;
                continue;
            }
            anyOverLine = true;
            break;
        }

        overLineTimer = anyOverLine ? overLineTimer + deltaTime : 0f;

        Status = anyOverLine ? LineStatus.Counting : anyGraceOverLine ? LineStatus.GraceOnly : LineStatus.None;
        Progress = Ratio(overLineTimer, gameOverDelay, anyOverLine);

        return overLineTimer >= gameOverDelay;
    }

    /// <summary>
    /// 영업 모드 한 프레임 판정. 선 위에 있고 spawnGraceTime이 지난 조각마다 시간을 쌓는다.
    /// gameOverDelay 이상 머문 조각이 있으면 그중 가장 오래 머문 하나를 돌려준다 (없으면 null).
    /// 돌려준 조각의 시간은 지운다.
    /// </summary>
    public Piece TickPerPiece(IReadOnlyList<Piece> pieces, float lineY, float now, float deltaTime,
        float spawnGraceTime, float gameOverDelay)
    {
        nextPieceTimers.Clear();
        bool anyGraceOverLine = false;
        Piece longest = null;
        float longestTime = 0f;
        foreach (var piece in pieces)
        {
            if (!IsOverLine(piece, lineY)) continue;
            if (InSpawnGrace(piece, now, spawnGraceTime))
            {
                anyGraceOverLine = true;
                continue;
            }
            pieceTimers.TryGetValue(piece, out float time);
            time += deltaTime;
            nextPieceTimers[piece] = time;
            if (longest == null || time > longestTime)
            {
                longest = piece;
                longestTime = time;
            }
        }
        (pieceTimers, nextPieceTimers) = (nextPieceTimers, pieceTimers);

        bool anyOverLine = longest != null;
        Status = anyOverLine ? LineStatus.Counting : anyGraceOverLine ? LineStatus.GraceOnly : LineStatus.None;
        Progress = Ratio(longestTime, gameOverDelay, anyOverLine);

        if (!anyOverLine || longestTime < gameOverDelay) return null;
        pieceTimers.Remove(longest);
        return longest;
    }

    /// <summary>
    /// 영업 모드에서 하트를 잃은 직후 유예 동안 판정을 쉰다. 조각별 시간은 그대로 멈춰 두고,
    /// 경계선 위에 조각이 있으면 유예 중(GraceOnly)으로 보여 준다.
    /// </summary>
    public void Hold(IReadOnlyList<Piece> pieces, float lineY)
    {
        bool anyOverLine = false;
        foreach (var piece in pieces)
        {
            if (!IsOverLine(piece, lineY)) continue;
            anyOverLine = true;
            break;
        }
        Status = anyOverLine ? LineStatus.GraceOnly : LineStatus.None;
        Progress = 0f;
    }

    public void Reset()
    {
        overLineTimer = 0f;
        pieceTimers.Clear();
        Status = LineStatus.None;
        Progress = 0f;
    }

    // 조각 위쪽 끝(원은 중심 + 반지름, 웨딩케이크는 실루엣 콜라이더의 가장 높은 꼭짓점)이 선을 넘었는지.
    private static bool IsOverLine(Piece piece, float lineY) => piece.TopY > lineY;

    private static bool InSpawnGrace(Piece piece, float now, float spawnGraceTime) => now - piece.SpawnTime < spawnGraceTime;

    private static float Ratio(float time, float delay, bool anyOverLine) =>
        delay > 0f ? UnityEngine.Mathf.Clamp01(time / delay) : (anyOverLine ? 1f : 0f);
}

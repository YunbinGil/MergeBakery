using System.Collections.Generic;

/// <summary>
/// 조각 윗면이 경계선 위에 머문 시간을 재서 게임오버인지 판정한다. 판정만 하고 게임을 끝내지는 않는다.
/// 진행 상황(Status, Progress)은 읽기 전용으로 내보내 Hud가 그린다.
/// </summary>
/// <remarks>
/// 변형 규칙 자리 (docs/game-design.md, 아직 구현하지 않음):
/// - 영업 모드: 게임오버 대신 하트 -1, 그 조각만 삭제. 조각마다 따로 시간을 재야 하므로 판 전체 타이머 대신 조각별 타이머로 바꾼다.
/// - 하트를 잃은 직후 판정 유예.
/// 반죽이 구워지는 순간의 유예는 Piece.Bake가 SpawnTime을 다시 정해서 spawnGraceTime이 그대로 적용된다 (#10).
/// </remarks>
public class DeadLineJudge
{
    public enum LineStatus
    {
        /// <summary>경계선 위에 조각이 없다.</summary>
        None,
        /// <summary>경계선 위 조각이 모두 spawnGraceTime 유예 중이라 시간을 쌓지 않는다.</summary>
        GraceOnly,
        /// <summary>유예가 끝난 조각이 경계선 위에 있어 시간을 쌓는 중.</summary>
        Counting,
    }

    private float overLineTimer;

    public LineStatus Status { get; private set; } = LineStatus.None;

    /// <summary>쌓인 시간 / gameOverDelay (0~1). 게임오버 판정이 난 프레임에 1.</summary>
    public float Progress { get; private set; }

    /// <summary>
    /// 한 프레임 판정. spawnGraceTime 안의 조각은 빼고, 하나라도 선 위에 있으면 시간을 쌓는다.
    /// 쌓인 시간이 gameOverDelay 이상이면 true.
    /// </summary>
    public bool Tick(IReadOnlyList<Piece> pieces, float lineY, float now, float deltaTime,
        float spawnGraceTime, float gameOverDelay)
    {
        bool anyOverLine = false;
        bool anyGraceOverLine = false;
        foreach (var piece in pieces)
        {
            if (piece.Body.position.y + piece.Radius <= lineY) continue;
            if (now - piece.SpawnTime < spawnGraceTime)
            {
                anyGraceOverLine = true;
                continue;
            }
            anyOverLine = true;
            break;
        }

        overLineTimer = anyOverLine ? overLineTimer + deltaTime : 0f;

        Status = anyOverLine ? LineStatus.Counting : anyGraceOverLine ? LineStatus.GraceOnly : LineStatus.None;
        Progress = gameOverDelay > 0f ? UnityEngine.Mathf.Clamp01(overLineTimer / gameOverDelay) : (anyOverLine ? 1f : 0f);

        return overLineTimer >= gameOverDelay;
    }

    public void Reset()
    {
        overLineTimer = 0f;
        Status = LineStatus.None;
        Progress = 0f;
    }
}

using System.Collections.Generic;

/// <summary>
/// 조각 윗면이 경계선 위에 머문 시간을 재서 게임오버인지 판정한다. 판정만 하고 게임을 끝내지는 않는다.
/// </summary>
/// <remarks>
/// 변형 규칙 자리 (docs/game-design.md, 아직 구현하지 않음):
/// - 영업 모드: 게임오버 대신 하트 -1, 그 조각만 삭제. 조각마다 따로 시간을 재야 하므로 판 전체 타이머 대신 조각별 타이머로 바꾼다.
/// - 하트를 잃은 직후 판정 유예, 반죽이 구워지는 순간의 spawnGraceTime 재적용.
/// - UI 요구 사항의 게임오버 진행 표시: overLineTimer / gameOverDelay를 읽기 전용으로 내보내 HUD가 그린다.
/// </remarks>
public class DeadLineJudge
{
    private float overLineTimer;

    /// <summary>
    /// 한 프레임 판정. spawnGraceTime 안의 조각은 빼고, 하나라도 선 위에 있으면 시간을 쌓는다.
    /// 쌓인 시간이 gameOverDelay 이상이면 true.
    /// </summary>
    public bool Tick(IReadOnlyList<Piece> pieces, float lineY, float now, float deltaTime,
        float spawnGraceTime, float gameOverDelay)
    {
        bool anyOverLine = false;
        foreach (var piece in pieces)
        {
            if (now - piece.SpawnTime < spawnGraceTime) continue;
            if (piece.Body.position.y + piece.Radius > lineY)
            {
                anyOverLine = true;
                break;
            }
        }

        overLineTimer = anyOverLine ? overLineTimer + deltaTime : 0f;
        return overLineTimer >= gameOverDelay;
    }

    public void Reset()
    {
        overLineTimer = 0f;
    }
}

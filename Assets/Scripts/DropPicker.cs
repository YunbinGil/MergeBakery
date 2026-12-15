using UnityEngine;

/// <summary>
/// 다음에 떨어질 조각의 단계를 정한다. Dropper가 현재·다음 조각을 채울 때 쓴다.
/// </summary>
/// <remarks>
/// 변형 규칙 자리 (docs/game-design.md, 아직 구현하지 않음):
/// - 휘핑크림: 일정 확률로 일반 단계 대신 휘핑크림을 뽑는다. 직전 휘핑크림 뒤 최소 드롭 수만큼은 뽑지 않는다.
/// - 오븐 굽기: 일정 확률로 반죽을 뽑는다. 반죽 연속 개수를 제한한다.
/// 단계 번호만으로는 표현할 수 없으므로, 구현 때 반환값을 "조각 종류 + 단계"로 넓힌다.
/// </remarks>
public class DropPicker
{
    private readonly PieceTierConfig config;

    public DropPicker(PieceTierConfig config)
    {
        this.config = config;
    }

    /// <summary>드롭 가능한 하위 단계 중 하나를 무작위로 고른다.</summary>
    public int Pick() => Random.Range(0, config.DroppableTierCount);
}

using UnityEngine;

/// <summary>
/// 다음에 떨어질 조각(종류 + 단계)을 정한다. Dropper가 현재·다음 조각을 채울 때 쓴다.
/// 규칙 세트가 없거나 특수 조각 규칙이 모두 꺼져 있으면 드롭 가능한 하위 단계 중 하나만 뽑는다 (기존 동작).
/// </summary>
/// <remarks>
/// 특수 조각 판정 순서: 휘핑크림 → 반죽 → 일반 조각. 확률은 연속 방지에 걸리지 않을 때의 드롭 하나 기준이다.
/// 연속 방지 카운터는 뽑을 때 센다. 큐는 뽑은 순서대로 떨어지므로 드롭 순서와 같다.
/// </remarks>
public class DropPicker
{
    private readonly PieceTierConfig config;
    private readonly RuleSet rules;

    // 직전 휘핑크림 뒤 뽑은 조각 수. 처음에는 휘핑크림이 바로 나올 수 있게 충분히 크게 둔다.
    private int picksSinceWhipCream;
    // 지금까지 연속으로 뽑은 반죽 수.
    private int doughStreak;

    /// <summary>반죽이 나올 확률에 곱하는 배율. 오븐이 고장 난 동안 Dropper가 낮춘다 (#90). 기본 1.</summary>
    public float DoughChanceScale { get; set; } = 1f;

    public DropPicker(PieceTierConfig config, RuleSet rules)
    {
        this.config = config;
        this.rules = rules;
        Reset();
    }

    /// <summary>연속 방지 기록을 지운다. 재시작 때 부른다.</summary>
    public void Reset()
    {
        picksSinceWhipCream = int.MaxValue;
        doughStreak = 0;
    }

    public DropSpec Pick()
    {
        if (rules != null)
        {
            if (rules.WhipCream && picksSinceWhipCream >= rules.WhipCreamMinGap
                && Random.value < rules.WhipCreamChance)
            {
                picksSinceWhipCream = 0;
                doughStreak = 0;
                return DropSpec.WhipCream;
            }
            if (picksSinceWhipCream < int.MaxValue) picksSinceWhipCream++;

            if (rules.OvenBaking && doughStreak < rules.DoughMaxStreak && Random.value < rules.DoughChance * DoughChanceScale)
            {
                doughStreak++;
                return DropSpec.Dough;
            }
            doughStreak = 0;
        }

        return DropSpec.Normal(Random.Range(0, config.DroppableTierCount));
    }
}

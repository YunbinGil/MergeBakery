using System;

/// <summary>
/// 한 판의 점수를 쌓고 바뀔 때 알린다. 어떤 일에 몇 점을 주는지도 여기서 정한다.
/// </summary>
/// <remarks>
/// 손님 주문 보너스(#9): 품목별 단계 score 배수의 합 (AddOrderBonus).
/// 변형 규칙 자리 (docs/game-design.md, 아직 구현하지 않음):
/// - 웨딩케이크 배달 점수: 최고 단계 score의 배수.
/// 점수 종류마다 AddXxx 메서드를 하나씩 두고, 값은 PieceTierConfig의 score에서 계산한다.
/// </remarks>
public class ScoreKeeper
{
    private readonly PieceTierConfig config;

    public ScoreKeeper(PieceTierConfig config)
    {
        this.config = config;
    }

    public int Score { get; private set; }

    public event Action<int> Changed;

    /// <summary>머지로 resultTier 조각이 생겼을 때: 그 단계의 score만큼.</summary>
    public void AddMergeScore(int resultTier) => Add(config.Get(resultTier).score);

    /// <summary>손님 주문 보너스: 품목마다 (단계 score × multiplier)의 합.</summary>
    public int OrderBonusOf(CustomerOrder order, int multiplier)
    {
        int sum = 0;
        for (int i = 0; i < order.ItemCount; i++) sum += config.Get(order.TierAt(i)).score;
        return sum * multiplier;
    }

    /// <summary>손님 주문을 다 채웠을 때: OrderBonusOf만큼 더하고 그 값을 돌려준다.</summary>
    public int AddOrderBonus(CustomerOrder order, int multiplier)
    {
        int bonus = OrderBonusOf(order, multiplier);
        Add(bonus);
        return bonus;
    }

    public void Reset()
    {
        Score = 0;
        Changed?.Invoke(Score);
    }

    /// <summary>현재 점수를 다시 알린다 (시작 시 UI 초기화용).</summary>
    public void Notify() => Changed?.Invoke(Score);

    private void Add(int amount)
    {
        Score += amount;
        Changed?.Invoke(Score);
    }
}

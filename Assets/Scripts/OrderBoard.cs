using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// 손님 주문 하나: 서로 다른 목표 단계 1~3개, 품목별로 채웠는지, 제한 시간과 남은 시간.
/// </summary>
public class CustomerOrder
{
    private readonly int[] tiers;
    private readonly bool[] filled;

    public CustomerOrder(int[] tiers, float timeLimit)
    {
        this.tiers = tiers;
        filled = new bool[tiers.Length];
        TimeLimit = timeLimit;
        Remaining = timeLimit;
    }

    public int ItemCount => tiers.Length;
    public int TierAt(int index) => tiers[index];
    public bool IsFilledAt(int index) => filled[index];
    public float TimeLimit { get; }
    public float Remaining { get; internal set; }
    /// <summary>남은 시간 / 제한 시간 (1 → 0).</summary>
    public float RemainingRatio => TimeLimit > 0f ? Mathf.Clamp01(Remaining / TimeLimit) : 0f;

    public bool IsComplete
    {
        get
        {
            foreach (bool f in filled) if (!f) return false;
            return true;
        }
    }

    /// <summary>tier 품목이 아직 남아 있는지.</summary>
    public bool Needs(int tier)
    {
        for (int i = 0; i < tiers.Length; i++)
            if (tiers[i] == tier && !filled[i]) return true;
        return false;
    }

    internal bool TryFill(int tier)
    {
        for (int i = 0; i < tiers.Length; i++)
        {
            if (tiers[i] != tier || filled[i]) continue;
            filled[i] = true;
            return true;
        }
        return false;
    }
}

/// <summary>
/// 손님 주문 카드 여러 장을 관리한다: 주문 뽑기, 목표 단계 조각으로 품목 채우기, 제한 시간 초과.
/// 판정만 하고 조각을 지우거나 점수를 주는 일은 GameManager가 한다. 규칙과 수치는 docs/game-design.md "손님 주문".
/// </summary>
/// <remarks>
/// 슬롯 번호가 작을수록 화면 위쪽(먼저 읽는) 카드다. 같은 품목을 원하는 카드가 여럿이면 번호가 작은 카드부터 채운다.
/// 완료되거나 실패한 슬롯에는 바로 새 주문이 뜬다.
/// </remarks>
public class OrderBoard
{
    private readonly PieceTierConfig config;
    private readonly RuleSet rules;
    private readonly List<CustomerOrder> orders = new List<CustomerOrder>();

    public OrderBoard(PieceTierConfig config, RuleSet rules)
    {
        this.config = config;
        this.rules = rules;
        Reset();
    }

    public IReadOnlyList<CustomerOrder> Orders => orders;

    /// <summary>시간 초과로 슬롯의 주문이 실패했을 때 (슬롯, 실패한 주문). 슬롯에는 이미 새 주문이 들어가 있다.</summary>
    public event Action<int, CustomerOrder> Failed;

    /// <summary>모든 슬롯에 새 주문을 띄운다. 처음과 재시작 때.</summary>
    public void Reset()
    {
        orders.Clear();
        for (int i = 0; i < Mathf.Max(1, rules.OrderSlotCount); i++) orders.Add(CreateOrder());
    }

    /// <summary>남은 시간을 줄이고, 시간이 다 된 주문은 실패시키고 새 주문으로 바꾼다.</summary>
    public void Tick(float deltaTime)
    {
        for (int i = 0; i < orders.Count; i++)
        {
            var order = orders[i];
            order.Remaining -= deltaTime;
            if (order.Remaining > 0f) continue;
            order.Remaining = 0f;
            orders[i] = CreateOrder();
            Failed?.Invoke(i, order);
        }
    }

    /// <summary>
    /// tier 조각 하나로 품목을 채운다. 그 품목이 남은 카드 중 번호가 가장 작은 카드 하나만 채운다.
    /// 채웠으면 true와 슬롯·주문을 돌려준다. 주문이 다 채워졌으면(order.IsComplete) 그 슬롯에는 새 주문이 들어간다.
    /// </summary>
    public bool TryFill(int tier, out int slot, out CustomerOrder order)
    {
        for (int i = 0; i < orders.Count; i++)
        {
            if (!orders[i].TryFill(tier)) continue;
            slot = i;
            order = orders[i];
            if (order.IsComplete) orders[i] = CreateOrder();
            return true;
        }
        slot = -1;
        order = null;
        return false;
    }

    private CustomerOrder CreateOrder()
    {
        // 목표 범위: orderMinTier부터 가중치 길이만큼, 최고 단계를 넘지 않게.
        int minTier = Mathf.Clamp(rules.OrderMinTier, 0, config.MaxTier);
        int range = Mathf.Min(rules.OrderTierWeights.Count, config.MaxTier - minTier + 1);
        var weights = new int[Mathf.Max(range, 1)];
        int available = 0;
        for (int i = 0; i < range; i++)
        {
            weights[i] = Mathf.Max(0, rules.OrderTierWeights[i]);
            if (weights[i] > 0) available++;
        }
        if (available == 0) { weights[0] = 1; available = 1; }

        int count = Mathf.Min(PickIndex(rules.OrderItemCountWeights) + 1, available);

        // 서로 다른 품목: 뽑은 단계의 가중치를 0으로 만들어 다시 뽑히지 않게 한다.
        var tiers = new int[count];
        for (int n = 0; n < count; n++)
        {
            int index = PickIndex(weights);
            weights[index] = 0;
            tiers[n] = minTier + index;
        }
        Array.Sort(tiers);

        float timeLimit = 0f;
        foreach (int tier in tiers) timeLimit += rules.OrderBaseTime + (tier - minTier) * rules.OrderTimePerTier;

        return new CustomerOrder(tiers, timeLimit);
    }

    // 가중치대로 인덱스 하나. 가중치가 모두 0 이하면 0.
    private static int PickIndex(IReadOnlyList<int> weights)
    {
        int total = 0;
        for (int i = 0; i < weights.Count; i++) total += Mathf.Max(0, weights[i]);
        if (total <= 0) return 0;

        int roll = Random.Range(0, total);
        for (int i = 0; i < weights.Count; i++)
        {
            int w = Mathf.Max(0, weights[i]);
            if (roll < w) return i;
            roll -= w;
        }
        return weights.Count - 1;
    }
}

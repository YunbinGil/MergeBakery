using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// 손님 주문 하나: 서로 다른 목표 단계 1~3개(오름차순), 제한 시간과 남은 시간.
/// </summary>
public class CustomerOrder
{
    private readonly int[] tiers;

    public CustomerOrder(int[] tiers, float timeLimit)
    {
        this.tiers = tiers;
        TimeLimit = timeLimit;
        Remaining = timeLimit;
    }

    public int ItemCount => tiers.Length;
    public int TierAt(int index) => tiers[index];
    public float TimeLimit { get; }
    public float Remaining { get; internal set; }
    /// <summary>남은 시간 / 제한 시간 (1 → 0).</summary>
    public float RemainingRatio => TimeLimit > 0f ? Mathf.Clamp01(Remaining / TimeLimit) : 0f;

    /// <summary>이 주문이 tier 품목을 원하는지.</summary>
    public bool Contains(int tier) => Array.IndexOf(tiers, tier) >= 0;
}

/// <summary>
/// 손님 주문 카드 여러 장을 관리한다: 주문 뽑기, 제한 시간 초과, 판매한 주문 빼기.
/// 조각 선택·판매와 점수는 GameManager가 한다. 규칙과 수치는 docs/game-design.md "손님 주문".
/// </summary>
/// <remarks>
/// 슬롯 번호가 작을수록 화면 위쪽 카드다. 판매되거나 실패한 주문은 목록에서 빠지고(아래 주문들이 한 칸씩 올라감),
/// 새 주문은 맨 끝(맨 아래)에 붙는다. 시간 초과로 실패한 자리는 바로 새 주문이 붙지만, 판매(처리)한 자리는 쿨타임
/// (<see cref="RuleSet.OrderCooldownFor"/>, 처리한 주문의 제한 시간에 비례)이 지난 뒤에 붙어서 그동안 주문 수가 줄어 있다.
/// </remarks>
public class OrderBoard
{
    private readonly PieceTierConfig config;
    private readonly RuleSet rules;
    private readonly List<CustomerOrder> orders = new List<CustomerOrder>();
    private readonly List<float> cooldowns = new List<float>();

    public OrderBoard(PieceTierConfig config, RuleSet rules)
    {
        this.config = config;
        this.rules = rules;
        Reset();
    }

    public IReadOnlyList<CustomerOrder> Orders => orders;

    /// <summary>
    /// 시간 초과로 주문이 실패했을 때 (실패한 주문이 있던 슬롯, 실패한 주문).
    /// 이미 목록에서 빠졌고 맨 끝에 새 주문이 붙어 있다.
    /// </summary>
    public event Action<int, CustomerOrder> Failed;

    /// <summary>쿨타임이 끝나 새 주문이 붙었을 때 (붙은 슬롯). 이미 목록에 있다.</summary>
    public event Action<int> Arrived;

    /// <summary>쿨타임이 지나길 기다리는 슬롯 수.</summary>
    public int CooldownCount => cooldowns.Count;
    /// <summary>가장 먼저 새 주문이 뜰 때까지 남은 시간(초). 기다리는 슬롯이 없으면 -1.</summary>
    public float NextArrivalIn => cooldowns.Count == 0 ? -1f : Mathf.Max(0f, Mathf.Min(cooldowns.ToArray()));

    /// <summary>모든 슬롯에 새 주문을 띄운다. 처음과 재시작 때.</summary>
    public void Reset()
    {
        cooldowns.Clear();
        orders.Clear();
        for (int i = 0; i < Mathf.Max(1, rules.OrderSlotCount); i++) orders.Add(CreateOrder());
    }

    /// <summary>남은 시간을 줄이고, 시간이 다 된 주문은 실패시켜 빼고 맨 끝에 새 주문을 붙인다.</summary>
    public void Tick(float deltaTime)
    {
        // 이번 틱의 주문만 시간을 줄인다 (끝에 붙은 새 주문은 다음 틱부터).
        int count = orders.Count;
        for (int i = 0; i < count; i++)
        {
            var order = orders[i];
            order.Remaining -= deltaTime;
            if (order.Remaining > 0f) continue;
            order.Remaining = 0f;
            orders.RemoveAt(i);
            orders.Add(CreateOrder());
            Failed?.Invoke(i, order);
            // 빠진 자리로 다음 주문이 올라왔으니 같은 i를 다시 본다.
            i--;
            count--;
        }

        // 쿨타임: 끝난 슬롯마다 새 주문을 맨 끝에 붙인다.
        for (int c = cooldowns.Count - 1; c >= 0; c--)
        {
            cooldowns[c] -= deltaTime;
            if (cooldowns[c] > 0f) continue;
            cooldowns.RemoveAt(c);
            orders.Add(CreateOrder());
            Arrived?.Invoke(orders.Count - 1);
        }
    }

    /// <summary>판매한 슬롯의 주문을 빼고(아래 주문들이 한 칸씩 올라감) 쿨타임 뒤에 맨 끝에 새 주문이 붙게 한다. 쿨타임이 0이면 바로 붙는다. 판매된 주문을 돌려준다.</summary>
    public CustomerOrder Complete(int slot)
    {
        var sold = orders[slot];
        orders.RemoveAt(slot);
        float cooldown = rules.OrderCooldownFor(sold.TimeLimit);
        if (cooldown > 0f) cooldowns.Add(cooldown);
        else orders.Add(CreateOrder());
        return sold;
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

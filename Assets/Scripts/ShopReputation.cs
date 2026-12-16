using System;
using UnityEngine;

/// <summary>
/// 영업 모드의 가게 평판(하트): 하트 수와, 하트를 잃은 직후 경계선 판정을 쉬는 유예 시간.
/// 하트가 0이 됐는지 알려 주기만 하고, 조각 삭제·폐점(게임오버)은 GameManager가 한다. 규칙과 수치는 docs/game-design.md "영업 모드: 가게 평판".
/// </summary>
/// <remarks>하트 회복은 웨딩케이크 배달(#13) 때 GameManager가 부른다 (Recover).</remarks>
public class ShopReputation
{
    private readonly RuleSet rules;

    public ShopReputation(RuleSet rules)
    {
        this.rules = rules;
        Reset();
    }

    public int Hearts { get; private set; }
    public int MaxHearts => Mathf.Max(1, rules.MaxHearts);
    public bool IsClosed => Hearts <= 0;
    /// <summary>하트를 잃은 뒤 남은 판정 유예(초). 0보다 크면 경계선 판정을 하지 않는다.</summary>
    public float GraceRemaining { get; private set; }
    public bool InGrace => GraceRemaining > 0f;

    /// <summary>하트 수가 바뀜 (잃음, 회복, 재시작).</summary>
    public event Action<int> Changed;

    public void Reset()
    {
        Hearts = Mathf.Clamp(rules.StartHearts, 1, MaxHearts);
        GraceRemaining = 0f;
        Changed?.Invoke(Hearts);
    }

    /// <summary>하트 하나를 잃고 판정 유예를 시작한다. 이미 0이면 아무것도 하지 않는다.</summary>
    public void Lose()
    {
        if (IsClosed) return;
        Hearts--;
        GraceRemaining = rules.HeartLossGrace;
        Changed?.Invoke(Hearts);
    }

    /// <summary>하트 하나를 회복한다 (최대까지). 판정 유예는 그대로 둔다. 늘었으면 true.</summary>
    public bool Recover()
    {
        if (Hearts >= MaxHearts) return false;
        Hearts++;
        Changed?.Invoke(Hearts);
        return true;
    }

    public void Tick(float deltaTime)
    {
        if (GraceRemaining > 0f) GraceRemaining = Mathf.Max(0f, GraceRemaining - deltaTime);
    }
}

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 한 판에 켤 변형 규칙(휘핑크림·손님 주문·오븐 굽기)과, 특수 조각이 드롭 큐에 들어오는 확률·연속 방지 설정.
/// GameManager의 ruleSet이 비어 있으면 모든 규칙이 꺼진 것으로 본다 (기본 규칙만으로 한 판).
/// 시작값은 docs/game-design.md의 "밸런스 초안". 모드별 규칙 세트 에셋은 모드 구성(#11)에서 만든다.
/// </summary>
/// <remarks>
/// 여기서는 각 규칙의 켜기와 수치만 둔다. 판에서 하는 일은 휘핑크림 변신(GameManager·MergeRule),
/// 손님 주문(OrderBoard), 굽기(#10)가 맡는다.
/// </remarks>
[CreateAssetMenu(fileName = "RuleSet", menuName = "MergeDrop/Rule Set")]
public class RuleSet : ScriptableObject
{
    [Header("휘핑크림 (와일드카드)")]
    [SerializeField] private bool whipCream;
    [Tooltip("드롭 하나가 휘핑크림일 확률")]
    [SerializeField, Range(0f, 1f)] private float whipCreamChance = 0.06f;
    [Tooltip("직전 휘핑크림 뒤 이 드롭 수 동안은 휘핑크림이 나오지 않는다")]
    [SerializeField, Min(0)] private int whipCreamMinGap = 8;

    [Header("손님 주문")]
    [SerializeField] private bool customerOrders;
    [Tooltip("동시에 떠 있는 주문 카드 수")]
    [SerializeField, Min(1)] private int orderSlotCount = 3;
    [Tooltip("주문 목표로 나오는 가장 낮은 단계 (기본 4 = 도넛). 제한 시간의 기준 단계이기도 하다")]
    [SerializeField, Min(0)] private int orderMinTier = 4;
    [Tooltip("orderMinTier부터 단계별 목표 가중치. 길이가 목표 범위를 정한다 (기본 도넛·머핀·파이·홀케이크)")]
    [SerializeField] private int[] orderTierWeights = { 13, 22, 30, 35 };
    [Tooltip("주문 하나의 품목 수 가중치. 0번이 1개, 1번이 2개, 2번이 3개. 한 주문의 품목은 서로 다르다")]
    [SerializeField] private int[] orderItemCountWeights = { 1, 1, 1 };
    [Tooltip("품목 하나의 기본 제한 시간(초). 주문 제한 시간은 품목별 시간의 합")]
    [SerializeField, Min(1f)] private float orderBaseTime = 40f;
    [Tooltip("품목 단계가 orderMinTier보다 한 단계 높을 때마다 더하는 시간(초)")]
    [SerializeField, Min(0f)] private float orderTimePerTier = 10f;
    [Tooltip("주문 보너스 = 품목마다 (단계 score × 이 값)의 합")]
    [SerializeField, Min(0)] private int orderBonusMultiplier = 2;

    [Header("오븐 굽기")]
    [SerializeField] private bool ovenBaking;
    [Tooltip("드롭 하나가 반죽일 확률")]
    [SerializeField, Range(0f, 1f)] private float doughChance = 0.15f;
    [Tooltip("반죽이 연속으로 나올 수 있는 최대 개수. 다음 드롭은 반죽이 아니다")]
    [SerializeField, Min(1)] private int doughMaxStreak = 2;

    public bool WhipCream => whipCream;
    public float WhipCreamChance => whipCreamChance;
    public int WhipCreamMinGap => whipCreamMinGap;

    public bool CustomerOrders => customerOrders;
    public int OrderSlotCount => orderSlotCount;
    public int OrderMinTier => orderMinTier;
    public IReadOnlyList<int> OrderTierWeights => orderTierWeights;
    public IReadOnlyList<int> OrderItemCountWeights => orderItemCountWeights;
    public float OrderBaseTime => orderBaseTime;
    public float OrderTimePerTier => orderTimePerTier;
    public int OrderBonusMultiplier => orderBonusMultiplier;

    public bool OvenBaking => ovenBaking;
    public float DoughChance => doughChance;
    public int DoughMaxStreak => doughMaxStreak;
}

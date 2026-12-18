using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 한 판에 켤 변형 규칙(휘핑크림·손님 주문·오븐 굽기·가게 평판)과, 특수 조각이 드롭 큐에 들어오는 확률·연속 방지 설정,
/// 규칙마다의 수치(주문 가중치·시간, 굽기 시간·발현 가중치 등).
/// GameManager의 ruleSet이 비어 있으면 모든 규칙이 꺼진 것으로 본다 (기본 규칙만으로 한 판).
/// 시작값은 docs/game-design.md의 "밸런스 초안".
/// 모드마다 에셋이 하나씩 있다: ClassicRuleSet(오븐 굽기), ShopRuleSet(휘핑크림·손님 주문). 시작 화면(ModeSelectView)에서
/// 고른 에셋이 GameManager.StartGame으로 들어간다.
/// </summary>
/// <remarks>
/// 여기서는 각 규칙의 켜기와 수치만 둔다. 판에서 하는 일은 휘핑크림 변신(GameManager·MergeRule),
/// 손님 주문(OrderBoard), 굽기(OvenBaker·Piece)가 맡는다.
/// </remarks>
[CreateAssetMenu(fileName = "RuleSet", menuName = "MergeDrop/Rule Set")]
public class RuleSet : ScriptableObject
{
    [Header("모드")]
    [Tooltip("시작 화면 버튼에 보이는 모드 이름")]
    [SerializeField] private string modeName = "";
    [Tooltip("화면에 점수 대신 쓰는 이름 (예: 영업 \"매출\", 클래식 \"혈당\"). 비어 있으면 \"점수\"")]
    [SerializeField] private string scoreName = "";
    [Tooltip("최고 점수를 기기에 저장할 때 쓰는 모드 키 (예: classic, shop). 비어 있으면 에셋 이름. 바꾸면 그 모드의 기존 기록을 못 읽는다")]
    [SerializeField] private string bestScoreKey = "";

    [Header("드롭 단계 가중치")]
    [Tooltip("일반 조각이 떨어질 때 단계별 가중치 (0번째 = 가장 낮은 단계). 비어 있으면 드롭 가능한 단계가 모두 같은 확률. 길이가 드롭 가능 단계 수보다 짧으면 나머지 단계는 나오지 않는다")]
    [SerializeField] private int[] dropTierWeights = { };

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

    [Tooltip("주문을 처리(판매)한 뒤 새 주문이 뜨기까지의 쿨타임 = 처리한 주문의 제한 시간(인내 시간) × 이 값. 아래 최소·최대 사이로 맞춘다. 0이면 쿨타임 없이 바로 새 주문")]
    [SerializeField, Min(0f)] private float orderCooldownRatio = 0.15f;
    [Tooltip("주문 처리 뒤 새 주문이 뜨기까지의 최소 쿨타임(초)")]
    [SerializeField, Min(0f)] private float orderCooldownMin = 5f;
    [Tooltip("주문 처리 뒤 새 주문이 뜨기까지의 최대 쿨타임(초)")]
    [SerializeField, Min(0f)] private float orderCooldownMax = 20f;

    [Header("가게 평판 (영업 모드 하트)")]
    [Tooltip("켜면 게임오버 대신 하트를 잃고, 하트가 0이 되면 폐점(게임오버)")]
    [SerializeField] private bool shopReputation;
    [Tooltip("시작 하트 수")]
    [SerializeField, Min(1)] private int startHearts = 3;
    [Tooltip("최대 하트 수")]
    [SerializeField, Min(1)] private int maxHearts = 3;
    [Tooltip("하트를 잃은 직후 경계선 판정을 쉬는 시간(초). 그동안 조각별 경계선 시간은 멈춰 있다")]
    [SerializeField, Min(0f)] private float heartLossGrace = 2f;
    [Tooltip("웨딩케이크 배달 점수 = 최고 단계(웨딩케이크) score × 이 값. 하트 회복과 별개로 항상 받는다")]
    [SerializeField, Min(0)] private int deliveryScoreMultiplier = 2;

    [Header("오븐 굽기")]
    [SerializeField] private bool ovenBaking;
    [Tooltip("드롭 하나가 반죽일 확률")]
    [SerializeField, Range(0f, 1f)] private float doughChance = 0.15f;
    [Tooltip("반죽이 연속으로 나올 수 있는 최대 개수. 다음 드롭은 반죽이 아니다")]
    [SerializeField, Min(1)] private int doughMaxStreak = 2;
    [Tooltip("반죽이 나온 뒤 이 드롭 수 동안은 반죽이 나오지 않는다 (기본 5 = 최소 5턴 뒤에 다시 나올 수 있다). 0이면 제한 없음. 모드마다 RuleSet 에셋에서 따로 조절")]
    [SerializeField, Min(0)] private int doughMinGap = 5;
    [Tooltip("반죽이 구워지기까지 걸리는 시간(초)")]
    [SerializeField, Min(0.1f)] private float bakeTime = 4f;
    [Tooltip("구워질 때 나올 수 있는 가장 낮은 단계 (기본 3 = 쿠키)")]
    [SerializeField, Min(0)] private int bakeMinTier = 3;
    [Tooltip("bakeMinTier부터 단계별 발현 가중치. 길이가 발현 범위를 정한다 (기본 쿠키·도넛·머핀·파이)")]
    [SerializeField] private int[] bakeTierWeights = { 35, 30, 22, 13 };
    [Tooltip("굽기 전 반죽끼리 닿으면 즉시 되는 단계 (기본 6 = 파이). 점수는 이 단계의 score")]
    [SerializeField, Min(0)] private int doughMergeTier = 6;
    [Tooltip("구워지는 순간 반죽 크기에서 발현 단계 크기로 부푸는 시간(초)")]
    [SerializeField, Min(0f)] private float bakeInflateDuration = 0.3f;

    [Header("오븐 고장 (#90, 위기 이벤트)")]
    [SerializeField] private bool ovenBreakdown;
    [Tooltip("판 시작(또 수리) 뒤 고장이 나기까지 걸리는 시간의 가장 짧은 값(초). 이 사이에서 무작위")]
    [SerializeField, Min(1f)] private float breakdownMinDelay = 60f;
    [Tooltip("판 시작(또 수리) 뒤 고장이 나기까지 걸리는 시간의 가장 긴 값(초)")]
    [SerializeField, Min(1f)] private float breakdownMaxDelay = 90f;
    [Tooltip("오븐에 넣어 고칠 수 있는 조각의 단계 (기본 3 = 쿠키)")]
    [SerializeField, Min(0)] private int repairTier = 3;
    [Tooltip("온도 맞추기: 바늘이 한쪽 끝에서 반대쪽 끝까지 갔다 돌아오는 시간(초)")]
    [SerializeField, Min(0.1f)] private float needlePeriod = 1f;
    [Tooltip("온도 맞추기: 초록 구간이 막대에서 차지하는 비율")]
    [SerializeField, Range(0.05f, 0.9f)] private float needleGreenRatio = 0.2f;
    [Tooltip("고장 뒤 못 고치면 첫 반죽 소나기까지의 시간(초)")]
    [SerializeField, Min(1f)] private float showerDelay = 20f;
    [Tooltip("반죽 소나기가 반복되는 간격(초)")]
    [SerializeField, Min(1f)] private float showerInterval = 20f;
    [Tooltip("소나기 한 번에 쏟아지는 반죽 수")]
    [SerializeField, Min(1)] private int showerCount = 10;
    [Tooltip("오븐이 고장 난 동안 반죽이 나올 확률 배율 (0.5면 절반)")]
    [SerializeField, Range(0f, 1f)] private float brokenDoughChanceScale = 0.5f;
    [Tooltip("소나기 반죽(그을린 반죽)의 색 배율")]
    [SerializeField] private Color showerTint = new Color(0.38f, 0.3f, 0.28f, 1f);

    [Header("오븐 예열 (#93, 액티브 스킬)")]
    [SerializeField] private bool ovenPreheat;
    [Tooltip("오븐에 넣어 예열을 켤 수 있는 가장 낮은 단계 (기본 4 = 도넛)")]
    [SerializeField, Min(0)] private int preheatMinTier = 4;
    [Tooltip("preheatMinTier부터 단계별 예열 시간(초). 길이가 켤 수 있는 범위를 정한다 (기본 도넛 12 · 머핀 9 · 파이 6 · 홀케이크 3)")]
    [SerializeField] private float[] preheatTimes = { 12f, 9f, 6f, 3f };
    [Tooltip("풀무 한 번에 줄어드는 예열 시간(초)")]
    [SerializeField, Min(0.01f)] private float bellowsCut = 0.3f;
    [Tooltip("풀무로 줄일 수 있는 총량이 원래 예열 시간에서 차지하는 최대 비율 (0.5면 절반까지)")]
    [SerializeField, Range(0f, 1f)] private float bellowsMaxCutRatio = 0.5f;
    [Tooltip("예열이 끝난 뒤 반죽이 나오자마자 바로 구워지는 시간(초). 이 동안 판의 반죽도, 새로 나오는 반죽도 바로 구워진다")]
    [SerializeField, Min(0f)] private float preheatBakeDuration = 5f;
    [Tooltip("바로 굽기가 끝난 뒤 다시 켤 수 있을 때까지의 쿨다운(초)")]
    [SerializeField, Min(0f)] private float preheatCooldown = 30f;

    [Header("생쥐 출몰 (#91, 위기 이벤트)")]
    [SerializeField] private bool mouseRaid;
    [Tooltip("생쥐가 나타나는 간격의 가장 짧은 값(초). 이 사이에서 무작위. 판 시작·생쥐가 끝난 뒤부터 잰다")]
    [SerializeField, Min(1f)] private float mouseMinDelay = 45f;
    [Tooltip("생쥐가 나타나는 간격의 가장 긴 값(초)")]
    [SerializeField, Min(1f)] private float mouseMaxDelay = 75f;
    [Tooltip("생쥐가 조각을 물고 판 가장자리까지 끌고 나가는 시간(초). 이 안에 클릭하면 도망간다")]
    [SerializeField, Min(0.1f)] private float mouseDragSeconds = 3f;
    [Tooltip("생쥐가 판 가장자리에서 조각까지 달려오는 시간(초). 이때도 클릭하면 도망간다")]
    [SerializeField, Min(0.1f)] private float mouseApproachSeconds = 1f;
    [Tooltip("생쥐가 조각을 물고 달아나면 잃는 점수 = 그 조각 단계의 score × 이 값 (영업 매출·클래식 혈당 공통). 반죽·휘핑크림은 단계가 없어 잃지 않는다. 0이면 잃지 않는다")]
    [SerializeField, Min(0)] private int mouseStolenPenaltyMultiplier = 1;

    [Header("휘핑 소나기 (#92, 보상 이벤트, 영업 전용)")]
    [SerializeField] private bool whipShower;
    [Tooltip("판매(주문 완료) 몇 건마다 휘핑 소나기가 일어나는지. 배달은 세지 않는다")]
    [SerializeField, Min(1)] private int whipShowerSales = 6;
    [Tooltip("한 번의 소나기로 떨어지는 휘핑크림 개수")]
    [SerializeField, Min(1)] private int whipShowerCount = 4;
    [Tooltip("소나기가 이어지는 시간(초). 이 동안 휘핑크림이 같은 간격으로 하나씩 떨어진다")]
    [SerializeField, Min(0.1f)] private float whipShowerSeconds = 5f;

    /// <summary>시작 화면 버튼에 보이는 모드 이름. 비어 있으면 에셋 이름.</summary>
    public string ModeName => string.IsNullOrEmpty(modeName) ? name : modeName;
    /// <summary>화면에 점수 대신 쓰는 이름 (점수 패널, 게임오버 결과, 모드 버튼, 배달·주문 보상). 비어 있으면 "점수".</summary>
    public string ScoreName => string.IsNullOrEmpty(scoreName) ? "점수" : scoreName;
    /// <summary>모드별 최고 점수 저장 키. 비어 있으면 에셋 이름.</summary>
    public string BestScoreKey => string.IsNullOrEmpty(bestScoreKey) ? name : bestScoreKey;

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
    public float OrderCooldownRatio => orderCooldownRatio;
    public float OrderCooldownMin => orderCooldownMin;
    public float OrderCooldownMax => Mathf.Max(orderCooldownMin, orderCooldownMax);

    /// <summary>주문을 처리한 뒤 새 주문이 뜨기까지의 쿨타임(초): 처리한 주문의 제한 시간 × 비율을 최소~최대로 맞춘다. 비율이 0이면 0 (바로 뜸).</summary>
    public float OrderCooldownFor(float orderTimeLimit) =>
        orderCooldownRatio <= 0f ? 0f : Mathf.Clamp(orderTimeLimit * orderCooldownRatio, orderCooldownMin, OrderCooldownMax);

    public bool ShopReputation => shopReputation;
    public int StartHearts => startHearts;
    public int MaxHearts => maxHearts;
    public float HeartLossGrace => heartLossGrace;
    public int DeliveryScoreMultiplier => deliveryScoreMultiplier;

    public bool OvenBaking => ovenBaking;
    public float DoughChance => doughChance;
    public int DoughMaxStreak => doughMaxStreak;
    public int DoughMinGap => doughMinGap;
    public float BakeTime => bakeTime;
    public int BakeMinTier => bakeMinTier;
    public IReadOnlyList<int> BakeTierWeights => bakeTierWeights;
    public int DoughMergeTier => doughMergeTier;
    public float BakeInflateDuration => bakeInflateDuration;

    public IReadOnlyList<int> DropTierWeights => dropTierWeights;

    public bool OvenBreakdown => ovenBreakdown;
    public float BreakdownMinDelay => breakdownMinDelay;
    public float BreakdownMaxDelay => Mathf.Max(breakdownMinDelay, breakdownMaxDelay);
    public int RepairTier => repairTier;
    public float NeedlePeriod => needlePeriod;
    public float NeedleGreenRatio => needleGreenRatio;
    public float ShowerDelay => showerDelay;
    public float ShowerInterval => showerInterval;
    public int ShowerCount => showerCount;
    public Color ShowerTint => showerTint;
    public float BrokenDoughChanceScale => brokenDoughChanceScale;

    public bool OvenPreheat => ovenPreheat;
    public int PreheatMinTier => preheatMinTier;
    public IReadOnlyList<float> PreheatTimes => preheatTimes;
    public float BellowsCut => bellowsCut;
    public float BellowsMaxCutRatio => bellowsMaxCutRatio;
    public float PreheatBakeDuration => preheatBakeDuration;
    public float PreheatCooldown => preheatCooldown;

    public bool MouseRaid => mouseRaid;
    public float MouseMinDelay => mouseMinDelay;
    public float MouseMaxDelay => Mathf.Max(mouseMinDelay, mouseMaxDelay);
    public float MouseDragSeconds => mouseDragSeconds;
    public float MouseApproachSeconds => mouseApproachSeconds;
    public int MouseStolenPenaltyMultiplier => mouseStolenPenaltyMultiplier;

    public bool WhipShower => whipShower;
    public int WhipShowerSales => whipShowerSales;
    public int WhipShowerCount => whipShowerCount;
    public float WhipShowerSeconds => whipShowerSeconds;

    /// <summary>이 단계의 디저트를 넣으면 예열하는 시간(초). 켤 수 없는 단계면 0 이하.</summary>
    public float PreheatTimeOf(int tier)
    {
        int i = tier - preheatMinTier;
        return i >= 0 && i < preheatTimes.Length ? preheatTimes[i] : 0f;
    }
}

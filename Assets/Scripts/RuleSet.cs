using UnityEngine;

/// <summary>
/// 한 판에 켤 변형 규칙(휘핑크림·손님 주문·오븐 굽기)과, 특수 조각이 드롭 큐에 들어오는 확률·연속 방지 설정.
/// GameManager의 ruleSet이 비어 있으면 모든 규칙이 꺼진 것으로 본다 (기본 규칙만으로 한 판).
/// 시작값은 docs/game-design.md의 "밸런스 초안". 모드별 규칙 세트 에셋은 모드 구성(#11)에서 만든다.
/// </summary>
/// <remarks>
/// 여기서는 드롭 큐 구조만 정한다. 각 규칙이 판에서 하는 일(휘핑크림 변신, 주문, 굽기)은 각 이슈에서 구현한다.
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

    public bool OvenBaking => ovenBaking;
    public float DoughChance => doughChance;
    public int DoughMaxStreak => doughMaxStreak;
}

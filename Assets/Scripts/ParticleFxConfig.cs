using System;
using UnityEngine;

/// <summary>
/// 머지·웨딩케이크 완성·반죽 굽기 완료 파티클의 수치와 색. 값은 코드에 두지 않고
/// Assets/Settings/ParticleFx.asset에만 둔다. 색 규칙은 docs/art-style-guide.md "파티클".
/// </summary>
[CreateAssetMenu(fileName = "ParticleFx", menuName = "MergeDrop/Particle Fx Config")]
public class ParticleFxConfig : ScriptableObject
{
    /// <summary>한 번에 터지는 도트 묶음.</summary>
    [Serializable]
    public struct Burst
    {
        [Tooltip("도트 수")]
        [Min(0)] public int count;
        [Tooltip("바깥으로 퍼지는 속도 (유닛/초), 최소·최대")]
        public Vector2 speed;
        [Tooltip("도트 크기 (조각 도트 단위, 1 = 1/22.5유닛), 최소·최대. 정수로 반올림")]
        public Vector2 dots;
        [Tooltip("수명 (초), 최소·최대")]
        public Vector2 lifetime;
        [Tooltip("중력 배율. 음수면 위로 떠오른다")]
        public float gravity;
        [Tooltip("퍼지기 시작하는 자리: 조각 반지름에 곱하는 비율")]
        [Range(0f, 1.5f)] public float spawnRadius;
        [Tooltip("퍼지는 방향을 위쪽으로 치우치는 정도 (0 = 사방, 1 = 위쪽 반원)")]
        [Range(0f, 1f)] public float upBias;
    }

    /// <summary>이름 붙은 색 묶음 (단계별 파티클 색).</summary>
    [Serializable]
    public struct Palette
    {
        [Tooltip("품목 이름 (인스펙터 배열 항목 이름으로도 보인다)")]
        public string name;
        public Color[] colors;
    }

    [Header("공통")]
    [Tooltip("조각 도트 하나의 월드 크기 (카메라 Orthographic Size 6에서 1유닛 = 22.5도트)")]
    [Min(0.001f)] [SerializeField] private float dotUnits = 1f / 22.5f;
    [Tooltip("파티클 정렬 순서. 조각보다 앞에 그린다")]
    [SerializeField] private int sortingOrder = 10;

    [Header("머지 (결과 단계가 높을수록 가장 큰 단계 쪽 값에 가까워진다)")]
    [Tooltip("가장 낮은 머지 결과 단계(초코칩)의 묶음")]
    [SerializeField] private Burst mergeSmallest;
    [Tooltip("웨딩케이크 바로 아래 단계(홀케이크)의 묶음")]
    [SerializeField] private Burst mergeLargest;
    [Tooltip("단계별 색. 0번이 스프링클. 비어 있는 단계는 흰색")]
    [SerializeField] private Palette[] tierColors;

    [Header("웨딩케이크 완성")]
    [SerializeField] private Burst weddingBurst;
    [Tooltip("두 번째로 늦게 떠오르는 반짝이")]
    [SerializeField] private Burst weddingSparkle;
    [SerializeField] private Color[] weddingColors;
    [SerializeField] private Color[] sparkleColors;

    [Header("반죽 굽기 완료")]
    [Tooltip("구워진 단계 색의 부스러기")]
    [SerializeField] private Burst bakeCrumbs;
    [Tooltip("위로 떠오르는 김")]
    [SerializeField] private Burst bakeSteam;
    [SerializeField] private Color[] steamColors;

    public float DotUnits => dotUnits;
    public int SortingOrder => sortingOrder;
    public Burst WeddingBurst => weddingBurst;
    public Burst WeddingSparkle => weddingSparkle;
    public Color[] WeddingColors => weddingColors;
    public Color[] SparkleColors => sparkleColors;
    public Burst BakeCrumbs => bakeCrumbs;
    public Burst BakeSteam => bakeSteam;
    public Color[] SteamColors => steamColors;

    /// <summary>머지 묶음을 결과 단계 위치(0 = 가장 낮은 결과, 1 = 가장 높은 결과)로 보간한다.</summary>
    public Burst MergeBurst(float t) => Lerp(mergeSmallest, mergeLargest, Mathf.Clamp01(t));

    public Color[] ColorsOf(int tier) =>
        tierColors != null && tier >= 0 && tier < tierColors.Length ? tierColors[tier].colors : null;

    private static Burst Lerp(Burst a, Burst b, float t) => new Burst
    {
        count = Mathf.RoundToInt(Mathf.Lerp(a.count, b.count, t)),
        speed = Vector2.Lerp(a.speed, b.speed, t),
        dots = Vector2.Lerp(a.dots, b.dots, t),
        lifetime = Vector2.Lerp(a.lifetime, b.lifetime, t),
        gravity = Mathf.Lerp(a.gravity, b.gravity, t),
        spawnRadius = Mathf.Lerp(a.spawnRadius, b.spawnRadius, t),
        upBias = Mathf.Lerp(a.upBias, b.upBias, t),
    };
}

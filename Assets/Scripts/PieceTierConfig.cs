using System;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 단계 데이터(크기·외형·점수)와 특수 조각(휘핑크림·반죽)의 외형을 한곳에 모아 둔다.
/// 값은 코드에 두지 않고 Assets/Settings/PieceTierConfig.asset에만 둔다.
/// </summary>
[CreateAssetMenu(fileName = "PieceTierConfig", menuName = "MergeDrop/Piece Tier Config")]
public class PieceTierConfig : ScriptableObject
{
    [Serializable]
    public struct Tier
    {
        [Tooltip("품목 이름 (인스펙터 배열 항목 이름으로도 보인다)")]
        public string name;
        [Tooltip("월드 단위 반지름. 원 충돌체와 스프라이트 크기가 이 값을 따른다")]
        [Min(0.05f)] public float radius;
        [Tooltip("원형 스프라이트. 크기는 radius에 맞춰 스케일된다")]
        public Sprite sprite;
        [Tooltip("스프라이트에 곱하는 색. 최종 아트에서는 흰색으로 둔다")]
        [FormerlySerializedAs("color")] public Color tint;
        [Tooltip("이 단계가 머지로 만들어질 때 얻는 점수")]
        [Min(0)] public int score;
    }

    /// <summary>특수 조각의 이름·외형. 크기는 단계 하나의 radius를 빌려 쓴다.</summary>
    [Serializable]
    public struct SpecialLook
    {
        [Tooltip("품목 이름")]
        public string name;
        [Tooltip("원형 스프라이트. 비어 있으면 렌더러의 스프라이트를 그대로 쓴다")]
        public Sprite sprite;
        [Tooltip("스프라이트에 곱하는 색")]
        public Color tint;
    }

    [Tooltip("0번이 가장 작은 단계. 마지막이 최고 단계(더 합쳐지지 않음)")]
    [SerializeField] private Tier[] tiers;

    [Tooltip("드롭으로 나오는 하위 단계 수 (0 ~ 이 값-1 중 무작위)")]
    [SerializeField, Min(1)] private int droppableTierCount;

    [Header("특수 조각 (docs/game-design.md 변형 규칙)")]
    [SerializeField] private SpecialLook whipCream;
    [Tooltip("휘핑크림 크기로 쓸 단계 (기본 2 = 마카롱)")]
    [SerializeField, Min(0)] private int whipCreamSizeTier = 2;
    [Tooltip("반죽. 크기는 드롭 가능 최대 단계(droppableTierCount - 1)와 같다")]
    [SerializeField] private SpecialLook dough;

    public int TierCount => tiers.Length;
    public int MaxTier => tiers.Length - 1;
    public int DroppableTierCount => Mathf.Min(droppableTierCount, tiers.Length);

    public Tier Get(int tier) => tiers[tier];

    /// <summary>조각 크기를 정하는 단계. 일반 조각은 자기 단계, 휘핑크림은 whipCreamSizeTier, 반죽은 드롭 가능 최대 단계.</summary>
    public int SizeTierOf(DropSpec spec) => spec.Kind switch
    {
        PieceKind.WhipCream => Mathf.Clamp(whipCreamSizeTier, 0, MaxTier),
        PieceKind.Dough => DroppableTierCount - 1,
        _ => spec.Tier,
    };

    public float RadiusOf(DropSpec spec) => tiers[SizeTierOf(spec)].radius;

    /// <summary>품목 이름 (일반 조각은 단계 이름, 특수 조각은 특수 조각 이름).</summary>
    public string NameOf(DropSpec spec) => spec.Kind switch
    {
        PieceKind.WhipCream => whipCream.name,
        PieceKind.Dough => dough.name,
        _ => tiers[spec.Tier].name,
    };

    /// <summary>스프라이트를 이 단계의 지름에 맞추는 균일 스케일.</summary>
    public float ScaleFor(int tier, Sprite sprite) => 2f * tiers[tier].radius / sprite.bounds.size.x;

    /// <summary>미리보기·조각 공통: 스프라이트 렌더러를 단계의 스프라이트·색·크기로 맞춘다.</summary>
    public void ApplyLook(SpriteRenderer renderer, int tier) => ApplyLook(renderer, DropSpec.Normal(tier));

    /// <summary>미리보기·조각 공통: 일반·특수 조각 모두 스프라이트·색·크기를 맞춘다.</summary>
    public void ApplyLook(SpriteRenderer renderer, DropSpec spec)
    {
        Sprite sprite;
        Color tint;
        switch (spec.Kind)
        {
            case PieceKind.WhipCream: sprite = whipCream.sprite; tint = whipCream.tint; break;
            case PieceKind.Dough: sprite = dough.sprite; tint = dough.tint; break;
            default: sprite = tiers[spec.Tier].sprite; tint = tiers[spec.Tier].tint; break;
        }
        if (sprite != null) renderer.sprite = sprite;
        renderer.color = tint;
        renderer.transform.localScale = Vector3.one * ScaleFor(SizeTierOf(spec), renderer.sprite);
    }
}

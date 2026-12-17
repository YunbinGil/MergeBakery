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
        [Tooltip("판매 중 고를 수 있을 때 조각 뒤에 빛나는 외곽선. [n]은 두께 n+1도트 (sprite보다 사방 그만큼 큰 흰 고리, Tools/make_piece_outlines.py)")]
        public Sprite[] outlines;
        [Tooltip("켜면 원 대신 스프라이트 Physics Shape를 따르는 PolygonCollider2D를 쓴다 (#48, #77). 모양은 AgentScripts/SetupShapeColliders77.cs가 만든다")]
        public bool shapeCollider;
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
        [Tooltip("켜면 원 대신 스프라이트 Physics Shape를 따르는 PolygonCollider2D를 쓴다 (#77)")]
        public bool shapeCollider;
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

    /// <summary>외곽선 그림을 만들어 둔 가장 두꺼운 두께 (Tools/make_piece_outlines.py MAX_THICKNESS와 같게).</summary>
    public const int MaxGlowThickness = 8;

    [Header("판매 발광 (#75) — 플레이 중에 바꿔도 바로 보인다")]
    [Tooltip("외곽선 두께 (도트). 단계마다 이 두께의 외곽선 그림을 고른다")]
    [SerializeField, Range(1, MaxGlowThickness)] private int glowThickness = 4;
    [Tooltip("외곽선 색 (알파는 아래 값으로 덮는다). 크림색 판 위에서 보이게 진한 금색")]
    [SerializeField] private Color glowColor = new Color32(0xFF, 0xB6, 0x27, 0xFF);
    [Tooltip("오븐에 넣을 수 있는 조각(수리용 쿠키·예열용 디저트)의 외곽선 색. 판매 금색과 구분되게 불꽃 빨강 (#93)")]
    [SerializeField] private Color ovenGlowColor = new Color32(0xFF, 0x4D, 0x3A, 0xFF);
    [Tooltip("고를 수 있는 조각: 깜빡일 때 가장 흐린 알파")]
    [SerializeField, Range(0f, 1f)] private float glowMinAlpha = 0.6f;
    [Tooltip("고를 수 있는 조각: 깜빡일 때 가장 진한 알파")]
    [SerializeField, Range(0f, 1f)] private float glowMaxAlpha = 1f;
    [Tooltip("깜빡임 한 번(흐림 → 진함 → 흐림)의 시간 (초). 판매 중엔 시간이 멈춰 실제 시간으로 잰다")]
    [SerializeField, Min(0.05f)] private float glowPeriod = 1.2f;
    [Tooltip("고른 조각의 알파 (깜빡이지 않음)")]
    [SerializeField, Range(0f, 1f)] private float glowSelectedAlpha = 1f;

    public int GlowThickness => glowThickness;
    public Color GlowColor => glowColor;
    public Color OvenGlowColor => ovenGlowColor;
    public float GlowMinAlpha => glowMinAlpha;
    public float GlowMaxAlpha => glowMaxAlpha;
    public float GlowPeriod => glowPeriod;
    public float GlowSelectedAlpha => glowSelectedAlpha;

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

    /// <summary>원 대신 스프라이트 모양 콜라이더(PolygonCollider2D)를 쓰는지.</summary>
    public bool UsesShapeCollider(DropSpec spec) => spec.Kind switch
    {
        PieceKind.WhipCream => whipCream.shapeCollider,
        PieceKind.Dough => dough.shapeCollider,
        _ => tiers[spec.Tier].shapeCollider,
    };

    /// <summary>판매 발광 외곽선 (지금 두께). 특수 조각(팔 수 없음)이나 비어 있으면 null. 그 두께가 없으면 있는 것 중 가장 두꺼운 것.</summary>
    public Sprite OutlineOf(DropSpec spec)
    {
        if (spec.Kind != PieceKind.Normal) return null;
        var outlines = tiers[spec.Tier].outlines;
        if (outlines == null || outlines.Length == 0) return null;
        return outlines[Mathf.Clamp(glowThickness, 1, outlines.Length) - 1];
    }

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

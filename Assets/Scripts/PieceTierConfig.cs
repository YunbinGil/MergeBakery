using System;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 단계 데이터(크기·외형·점수)를 한곳에 모아 둔다. 값은 코드에 두지 않고 Assets/Settings/PieceTierConfig.asset에만 둔다.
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

    [Tooltip("0번이 가장 작은 단계. 마지막이 최고 단계(더 합쳐지지 않음)")]
    [SerializeField] private Tier[] tiers;

    [Tooltip("드롭으로 나오는 하위 단계 수 (0 ~ 이 값-1 중 무작위)")]
    [SerializeField, Min(1)] private int droppableTierCount;

    public int TierCount => tiers.Length;
    public int MaxTier => tiers.Length - 1;
    public int DroppableTierCount => Mathf.Min(droppableTierCount, tiers.Length);

    public Tier Get(int tier) => tiers[tier];

    /// <summary>스프라이트를 이 단계의 지름에 맞추는 균일 스케일.</summary>
    public float ScaleFor(int tier, Sprite sprite) => 2f * tiers[tier].radius / sprite.bounds.size.x;

    /// <summary>미리보기·조각 공통: 스프라이트 렌더러를 단계의 스프라이트·색·크기로 맞춘다.</summary>
    public void ApplyLook(SpriteRenderer renderer, int tier)
    {
        var data = tiers[tier];
        if (data.sprite != null) renderer.sprite = data.sprite;
        renderer.color = data.tint;
        renderer.transform.localScale = Vector3.one * ScaleFor(tier, renderer.sprite);
    }
}

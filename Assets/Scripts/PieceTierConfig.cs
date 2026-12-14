using System;
using UnityEngine;

/// <summary>
/// 단계별 크기·색·점수 설정. 값은 코드에 두지 않고 Assets/Settings/PieceTierConfig.asset에만 둔다.
/// </summary>
[CreateAssetMenu(fileName = "PieceTierConfig", menuName = "MergeDrop/Piece Tier Config")]
public class PieceTierConfig : ScriptableObject
{
    [Serializable]
    public struct Tier
    {
        [Min(0.05f)] public float radius;
        public Color color;
        [Tooltip("이 단계가 머지로 만들어질 때 얻는 점수")]
        [Min(0)] public int score;
    }

    [Tooltip("0번이 가장 작은 단계. 마지막이 최고 단계(더 합쳐지지 않음)")]
    [SerializeField] private Tier[] tiers;

    [Tooltip("드롭으로 나오는 하위 단계 수 (0 ~ 이 값-1 중 무작위)")]
    [SerializeField, Min(1)] private int droppableTierCount;

    public int TierCount => tiers.Length;
    public int MaxTier => tiers.Length - 1;

    public Tier Get(int tier) => tiers[tier];

    public int RandomDropTier() => UnityEngine.Random.Range(0, Mathf.Min(droppableTierCount, tiers.Length));

    /// <summary>스프라이트를 이 단계의 지름에 맞추는 균일 스케일.</summary>
    public float ScaleFor(int tier, Sprite sprite) => 2f * tiers[tier].radius / sprite.bounds.size.x;

    /// <summary>미리보기·조각 공통: 스프라이트 렌더러를 단계의 크기와 색으로 맞춘다.</summary>
    public void ApplyLook(SpriteRenderer renderer, int tier)
    {
        renderer.color = tiers[tier].color;
        renderer.transform.localScale = Vector3.one * ScaleFor(tier, renderer.sprite);
    }
}

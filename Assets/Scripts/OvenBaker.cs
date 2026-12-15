using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 오븐 굽기 (docs/game-design.md): 판 위 반죽의 굽기 시간을 진행하고, 다 구워진 반죽이 발현될 단계를 가중치로 뽑는다.
/// 판정과 뽑기만 하고, 반죽을 일반 조각으로 바꾸는 일은 GameManager가 Piece.Bake로 한다.
/// </summary>
/// <remarks>
/// 규칙 세트가 없으면 RuleSet 기본값(밸런스 초안)을 쓴다. 반죽은 오븐 굽기가 켜졌을 때만 드롭되지만,
/// 직접 SpawnPiece로 만든 반죽도 같은 규칙으로 구워지게 하기 위해서다.
/// </remarks>
public class OvenBaker
{
    private readonly PieceTierConfig config;
    private readonly RuleSet rules;

    public OvenBaker(PieceTierConfig config, RuleSet rules)
    {
        this.config = config;
        this.rules = rules != null ? rules : ScriptableObject.CreateInstance<RuleSet>();
    }

    public float BakeTime => rules.BakeTime;
    public float InflateDuration => rules.BakeInflateDuration;
    /// <summary>굽기 전 반죽끼리 닿으면 되는 단계 (최고 단계를 넘지 않게).</summary>
    public int DoughMergeTier => Mathf.Clamp(rules.DoughMergeTier, 0, config.MaxTier);

    /// <summary>반죽들의 굽기 시간을 deltaTime만큼 진행하고, 다 구워진 반죽을 baked에 담는다.</summary>
    public void Tick(IReadOnlyList<Piece> pieces, float deltaTime, List<Piece> baked)
    {
        baked.Clear();
        foreach (var piece in pieces)
        {
            if (piece.Kind == PieceKind.Dough && !piece.IsMerging && piece.TickBake(deltaTime))
                baked.Add(piece);
        }
    }

    /// <summary>발현될 단계를 bakeMinTier부터의 가중치로 뽑는다. 최고 단계를 넘는 항목은 뺀다.</summary>
    public int PickTier()
    {
        var weights = rules.BakeTierWeights;
        int min = rules.BakeMinTier;
        int total = 0;
        for (int i = 0; i < weights.Count; i++)
            if (min + i <= config.MaxTier) total += Mathf.Max(0, weights[i]);
        if (total <= 0) return Mathf.Clamp(min, 0, config.MaxTier);

        int roll = Random.Range(0, total);
        for (int i = 0; i < weights.Count; i++)
        {
            if (min + i > config.MaxTier) break;
            roll -= Mathf.Max(0, weights[i]);
            if (roll < 0) return min + i;
        }
        return Mathf.Clamp(min, 0, config.MaxTier);
    }
}

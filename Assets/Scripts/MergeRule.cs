/// <summary>
/// 닿은 두 조각이 머지되는지, 되면 어떤 단계가 되는지 판정한다. 판정만 하고 조각을 만들거나 지우지는 않는다.
/// </summary>
/// <remarks>
/// 변형 규칙 자리 (docs/game-design.md, 아직 구현하지 않음):
/// - 휘핑크림: 처음 닿은 조각(반죽·최고 단계 제외)과 같은 단계로 바뀐 뒤 일반 규칙을 따른다.
/// - 오븐 굽기: 굽기 전 반죽은 일반 조각과 머지하지 않고, 반죽끼리는 즉시 파이가 된다.
/// </remarks>
public static class MergeRule
{
    /// <summary>a와 b가 머지되면 true와 결과 단계를 돌려준다.</summary>
    public static bool TryGetResult(Piece a, Piece b, PieceTierConfig config, out int resultTier)
    {
        resultTier = -1;
        if (a.IsMerging || b.IsMerging) return false;
        // 특수 조각은 각 변형 규칙(휘핑크림 #8, 오븐 굽기 #10)이 구현될 때까지 머지하지 않는다.
        if (a.Kind != PieceKind.Normal || b.Kind != PieceKind.Normal) return false;
        // 같은 단계끼리만, 최고 단계는 더 합쳐지지 않는다.
        if (a.Tier != b.Tier || a.Tier >= config.MaxTier) return false;

        resultTier = a.Tier + 1;
        return true;
    }
}

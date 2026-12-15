/// <summary>
/// 닿은 두 조각이 머지되는지, 되면 어떤 단계가 되는지 판정한다. 판정만 하고 조각을 만들거나 지우지는 않는다.
/// </summary>
/// <remarks>
/// 휘핑크림(docs/game-design.md): 처음 닿은 조각(반죽·최고 단계·다른 휘핑크림 제외)과 같은 단계로 바뀐다.
/// 바뀐 뒤에는 일반 조각이므로, 닿아 있는 조각과의 머지는 다음 접촉 콜백에서 TryGetResult가 판정한다.
/// 오븐 굽기: 굽기 전 반죽(Kind == Dough)은 일반 조각·휘핑크림과 머지하지 않고, 반죽끼리는 즉시 doughMergeTier(파이)가 된다.
/// 구워진 반죽은 일반 조각이므로 일반 규칙을 따른다.
/// </remarks>
public static class MergeRule
{
    /// <summary>
    /// a와 b가 머지되면 true와 결과 단계를 돌려준다. 굽기 전 반죽끼리는 doughMergeTier가 된다.
    /// </summary>
    public static bool TryGetResult(Piece a, Piece b, PieceTierConfig config, int doughMergeTier, out int resultTier)
    {
        resultTier = -1;
        if (a.IsMerging || b.IsMerging) return false;
        // 반죽끼리는 굽기를 기다리지 않고 즉시 파이가 된다.
        if (a.Kind == PieceKind.Dough && b.Kind == PieceKind.Dough)
        {
            resultTier = doughMergeTier;
            return true;
        }
        // 그 밖의 특수 조각은 머지하지 않는다 (휘핑크림은 먼저 일반 조각으로 바뀐다. 반죽은 구워진 뒤 일반 조각이 된다).
        if (a.Kind != PieceKind.Normal || b.Kind != PieceKind.Normal) return false;
        // 같은 단계끼리만, 최고 단계는 더 합쳐지지 않는다.
        if (a.Tier != b.Tier || a.Tier >= config.MaxTier) return false;

        resultTier = a.Tier + 1;
        return true;
    }

    /// <summary>
    /// 한쪽이 휘핑크림이고 다른 쪽이 바꿀 대상이 되는 일반 조각이면 true와, 바뀔 휘핑크림·목표 단계를 돌려준다.
    /// 반죽, 최고 단계, 다른 휘핑크림은 대상이 아니다 (휘핑크림은 그대로 남는다).
    /// </summary>
    public static bool TryGetWhipCreamTarget(Piece a, Piece b, PieceTierConfig config,
        out Piece whipCream, out int targetTier)
    {
        whipCream = null;
        targetTier = -1;
        if (a.IsMerging || b.IsMerging) return false;

        Piece other;
        if (a.Kind == PieceKind.WhipCream) { whipCream = a; other = b; }
        else if (b.Kind == PieceKind.WhipCream) { whipCream = b; other = a; }
        else return false;

        if (other.Kind != PieceKind.Normal || other.Tier >= config.MaxTier)
        {
            whipCream = null;
            return false;
        }

        targetTier = other.Tier;
        return true;
    }
}

/// <summary>조각 종류. 일반 조각은 단계로 정해지고, 특수 조각은 변형 규칙(docs/game-design.md)이 동작을 정한다.</summary>
public enum PieceKind
{
    /// <summary>단계가 정해진 일반 조각.</summary>
    Normal,
    /// <summary>휘핑크림 (와일드카드). 크기는 PieceTierConfig의 whipCreamSizeTier 단계와 같다.</summary>
    WhipCream,
    /// <summary>오븐 굽기의 반죽. 크기는 드롭 가능 최대 단계와 같다.</summary>
    Dough,
}

/// <summary>
/// 떨어뜨리거나 만들 조각 하나의 정의: 조각 종류 + 단계. 단계는 일반 조각만 갖고, 특수 조각은 -1이다.
/// </summary>
public readonly struct DropSpec
{
    public PieceKind Kind { get; }
    public int Tier { get; }

    private DropSpec(PieceKind kind, int tier)
    {
        Kind = kind;
        Tier = tier;
    }

    public bool IsNormal => Kind == PieceKind.Normal;

    public static DropSpec Normal(int tier) => new DropSpec(PieceKind.Normal, tier);
    public static DropSpec WhipCream => new DropSpec(PieceKind.WhipCream, -1);
    public static DropSpec Dough => new DropSpec(PieceKind.Dough, -1);

    public override string ToString() => IsNormal ? $"Normal({Tier})" : Kind.ToString();
}

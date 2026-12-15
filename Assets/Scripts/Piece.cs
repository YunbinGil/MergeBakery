using UnityEngine;

/// <summary>
/// 원형 조각 하나. 다른 조각과 닿으면 GameManager에 머지를 요청한다 (머지 여부는 MergeRule이 판정).
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(SpriteRenderer))]
public class Piece : MonoBehaviour
{
    public PieceKind Kind { get; private set; }
    /// <summary>일반 조각의 단계. 특수 조각이면 -1.</summary>
    public int Tier { get; private set; }
    public float Radius { get; private set; }
    public float SpawnTime { get; private set; }
    public bool IsMerging { get; set; }
    public Rigidbody2D Body { get; private set; }

    private GameManager game;

    private void Awake()
    {
        Body = GetComponent<Rigidbody2D>();
    }

    public void Setup(GameManager owner, PieceTierConfig config, int tier) =>
        Setup(owner, config, DropSpec.Normal(tier));

    public void Setup(GameManager owner, PieceTierConfig config, DropSpec spec)
    {
        game = owner;
        SpawnTime = Time.time;
        IsMerging = false;
        ApplySpec(config, spec);
    }

    /// <summary>
    /// 휘핑크림이 처음 닿은 조각과 같은 단계의 일반 조각이 된다. 크기·외형·질량이 그 단계를 따른다.
    /// 생성 시각은 그대로 둔다 (경계선 판정 유예를 새로 주지 않는다).
    /// </summary>
    public void BecomeTier(PieceTierConfig config, int tier) => ApplySpec(config, DropSpec.Normal(tier));

    private void ApplySpec(PieceTierConfig config, DropSpec spec)
    {
        Kind = spec.Kind;
        Tier = spec.Tier;
        Radius = config.RadiusOf(spec);

        var sr = GetComponent<SpriteRenderer>();
        config.ApplyLook(sr, spec);
        // 콜라이더는 로컬 단위에서 스프라이트 지름에 맞추고, 실제 크기는 스케일이 정한다.
        GetComponent<CircleCollider2D>().radius = sr.sprite.bounds.extents.x;
        Body.mass = Radius * Radius * 4f;
    }

    private void OnCollisionEnter2D(Collision2D collision) => TryMerge(collision);

    private void OnCollisionStay2D(Collision2D collision) => TryMerge(collision);

    private void TryMerge(Collision2D collision)
    {
        if (game == null || IsMerging) return;
        if (!collision.collider.TryGetComponent(out Piece other)) return;
        // 양쪽 콜백이 모두 불리므로 한쪽만 요청한다.
        if (GetInstanceID() > other.GetInstanceID()) return;
        game.RequestMerge(this, other);
    }
}

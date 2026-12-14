using UnityEngine;

/// <summary>
/// 원형 조각 하나. 같은 단계 조각과 닿으면 GameManager에 머지를 요청한다.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(SpriteRenderer))]
public class Piece : MonoBehaviour
{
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

    public void Setup(GameManager owner, PieceTierConfig config, int tier)
    {
        game = owner;
        Tier = tier;
        Radius = config.Get(tier).radius;
        SpawnTime = Time.time;
        IsMerging = false;

        var sr = GetComponent<SpriteRenderer>();
        config.ApplyLook(sr, tier);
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

using UnityEngine;

/// <summary>
/// 원형 조각 하나. 다른 조각과 닿으면 GameManager에 머지를 요청한다 (머지 여부는 MergeRule이 판정).
/// 반죽이면 남은 굽기 시간을 갖고, 구워지면(Bake) 일반 조각이 되며 짧게 부푼다.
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

    /// <summary>반죽의 전체 굽기 시간(초). 반죽이 아니면 0.</summary>
    public float BakeDuration { get; private set; }
    /// <summary>반죽이 구워지기까지 남은 시간(초). 반죽이 아니면 0.</summary>
    public float BakeRemaining { get; private set; }
    /// <summary>남은 굽기 시간 / 전체 굽기 시간 (1 → 0). 반죽이 아니면 0.</summary>
    public float BakeRemainingRatio => BakeDuration > 0f ? Mathf.Clamp01(BakeRemaining / BakeDuration) : 0f;

    private GameManager game;
    private SpriteRenderer spriteRenderer;
    private Color baseColor;

    // 구워질 때 부풀기: 시작·목표 스케일과 진행 시간. inflateDuration이 0이면 부풀지 않는 중.
    private float inflateFromScale;
    private float inflateToScale;
    private float inflateElapsed;
    private float inflateDuration;

    private void Awake()
    {
        Body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Setup(GameManager owner, PieceTierConfig config, int tier) =>
        Setup(owner, config, DropSpec.Normal(tier));

    public void Setup(GameManager owner, PieceTierConfig config, DropSpec spec)
    {
        game = owner;
        SpawnTime = Time.time;
        IsMerging = false;
        BakeDuration = 0f;
        BakeRemaining = 0f;
        inflateDuration = 0f;
        ApplySpec(config, spec);
    }

    /// <summary>반죽의 굽기 타이머를 시작한다. GameManager가 반죽을 만들 때 부른다.</summary>
    public void StartBaking(float duration)
    {
        BakeDuration = Mathf.Max(0f, duration);
        BakeRemaining = BakeDuration;
    }

    /// <summary>굽기 시간을 deltaTime만큼 진행한다. 다 구워졌으면 true (반죽일 때만).</summary>
    public bool TickBake(float deltaTime)
    {
        if (Kind != PieceKind.Dough) return false;
        BakeRemaining = Mathf.Max(0f, BakeRemaining - deltaTime);
        return BakeRemaining <= 0f;
    }

    /// <summary>
    /// 반죽이 구워져 tier 단계의 일반 조각이 된다. 크기·외형·질량이 그 단계를 따르고,
    /// 반죽 크기에서 목표 크기로 inflateDuration 동안 부풀어 주변 조각을 밀어낸다.
    /// 생성 시각을 지금으로 바꿔 경계선 판정 유예(spawnGraceTime)를 다시 받는다.
    /// </summary>
    public void Bake(PieceTierConfig config, int tier, float inflateTime)
    {
        float fromRadius = Radius;
        ApplySpec(config, DropSpec.Normal(tier));
        SpawnTime = Time.time;
        BakeDuration = 0f;
        BakeRemaining = 0f;

        // 스프라이트가 바뀌어도 월드 지름 = 스케일 × 스프라이트 크기이므로, 반지름 비율로 시작 스케일을 정한다.
        float toScale = transform.localScale.x;
        if (inflateTime > 0f && Radius > 0f && !Mathf.Approximately(fromRadius, Radius))
        {
            inflateFromScale = toScale * fromRadius / Radius;
            inflateToScale = toScale;
            inflateElapsed = 0f;
            inflateDuration = inflateTime;
            transform.localScale = Vector3.one * inflateFromScale;
        }
        else inflateDuration = 0f;

        // 굽는 동안 가만히 있던 조각은 잠들어 접촉 콜백이 오지 않는다. 깨워야 이미 닿아 있던
        // 같은 단계 조각과 머지하고, 위에 얹힌 휘핑크림이 이 조각의 단계로 바뀐다.
        Body.WakeUp();
    }

    private void Update()
    {
        if (inflateDuration <= 0f) return;
        inflateElapsed += Time.deltaTime;
        float t = Mathf.Clamp01(inflateElapsed / inflateDuration);
        // 끝에서 느려지게 (밀어내기가 튀지 않도록)
        float eased = 1f - (1f - t) * (1f - t);
        transform.localScale = Vector3.one * Mathf.Lerp(inflateFromScale, inflateToScale, eased);
        Body.WakeUp();
        if (t >= 1f) inflateDuration = 0f;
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

        var sr = spriteRenderer;
        config.ApplyLook(sr, spec);
        baseColor = sr.color;
        // 콜라이더는 로컬 단위에서 스프라이트 지름에 맞추고, 실제 크기는 스케일이 정한다.
        GetComponent<CircleCollider2D>().radius = sr.sprite.bounds.extents.x;
        Body.mass = Radius * Radius * 4f;
    }

    /// <summary>원래 색에 밝기를 곱한다 (1 = 원래 색). 손님 주문 판매 중 고를 수 있는 조각 표시용.</summary>
    public void SetBrightness(float brightness)
    {
        var c = baseColor;
        spriteRenderer.color = new Color(c.r * brightness, c.g * brightness, c.b * brightness, c.a);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryMerge(collision);
        // 머지되지 않은 충돌만 충돌음으로 알린다. 조각끼리는 양쪽 콜백 중 한쪽만.
        if (game == null || IsMerging) return;
        if (collision.collider.TryGetComponent(out Piece other) && GetInstanceID() > other.GetInstanceID()) return;
        game.ReportImpact(this, collision.relativeVelocity.magnitude);
    }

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

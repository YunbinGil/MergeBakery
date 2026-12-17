using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 조각 하나. 다른 조각과 닿으면 GameManager에 머지를 요청한다 (머지 여부는 MergeRule이 판정).
/// 반죽이면 남은 굽기 시간을 갖고, 구워지면(Bake) 일반 조각이 되며 짧게 부푼다.
/// 콜라이더는 기본이 원(CircleCollider2D)이고, PieceTierConfig에서 shapeCollider를 켠 조각(머핀·파이·케이크·
/// 웨딩케이크·반죽)은 스프라이트 실루엣을 따르는 PolygonCollider2D를 쓴다 (#48, #77). 단계가 바뀔 때(머지·굽기·
/// 휘핑크림 변신) 새 모양으로 바뀐다. 둘 다 로컬 단위 모양이고 실제 크기는 루트 스케일이 정한다.
/// 그림(SpriteRenderer)은 자식 Visual에 있어, 머지 순간 그림만 살짝 튀어나왔다 돌아온다 (#27, 물리·판정은 그대로).
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public class Piece : MonoBehaviour
{
    [Header("머지 반응 (#27)")]
    [Tooltip("머지로 생긴 조각의 그림이 가장 크게 튀어나올 때의 배율 (1 = 반응 없음). 그림만 커지고 충돌체는 그대로")]
    [SerializeField, Min(1f)] private float mergePopScale = 1.15f;
    [Tooltip("튀어나왔다 원래 크기로 돌아오기까지의 시간 (초)")]
    [SerializeField, Min(0f)] private float mergePopDuration = 0.18f;
    [Tooltip("가장 크게 튀어나오는 시점 (전체 시간에 대한 비율). 작을수록 빨리 튀어나온다")]
    [SerializeField, Range(0.05f, 0.95f)] private float mergePopPeak = 0.35f;

    /// <summary>판매 중 외곽선 발광: 꺼짐, 고를 수 있음(깜빡임), 고름(계속 켜짐).</summary>
    public enum SellGlow { Off, Selectable, Selected, Oven }

    [Tooltip("머지로 생긴 조각의 충돌체가 부모 조각 크기에서 원래 크기로 부푸는 시간 (초). 한 번에 커지면 이웃·벽에 끼어 떨다가 빠진다")]
    [SerializeField, Min(0f)] private float mergeInflateDuration = 0.12f;

    [Header("판매 발광 (#75) — 두께·색·깜빡임 값은 PieceTierConfig")]
    [Tooltip("조각 그림 자식의 외곽선 렌더러. 조각 그림보다 뒤(정렬 순서가 작게)에 그리고, 조명에 어두워지지 않게 Unlit 재질을 쓴다")]
    [SerializeField] private SpriteRenderer sellGlow;

    public PieceKind Kind { get; private set; }
    /// <summary>일반 조각의 단계. 특수 조각이면 -1.</summary>
    public int Tier { get; private set; }
    public float Radius { get; private set; }
    public float SpawnTime { get; private set; }
    public bool IsMerging { get; set; }
    /// <summary>오븐 고장 소나기로 쏟아진 그을린 반죽 (#90). 굽기·머지가 없고 경계선 판정만 받는다.</summary>
    public bool IsDebris { get; private set; }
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

    private SellGlow glow;
    private PieceTierConfig config;
    private DropSpec spec;

    // 머지 반응: 진행 시간. popElapsed < 0이면 반응 중이 아님.
    private float popElapsed = -1f;

    // 실루엣 콜라이더: shapeCollider를 켠 조각일 때만 켠다. 처음 필요할 때 붙인다.
    private CircleCollider2D circle;
    private PolygonCollider2D shape;
    // 실루엣 콜라이더의 모든 꼭짓점 (로컬 단위). 위쪽 끝(TopY) 계산용.
    private Vector2[] shapeVertices;

    /// <summary>스프라이트 실루엣 콜라이더를 쓰는 중인지 (PieceTierConfig shapeCollider).</summary>
    public bool UsesShapeCollider => Shape != null && Shape.enabled;

    /// <summary>
    /// 조각 위쪽 끝의 월드 y. 원이면 중심 + 반지름, 실루엣 콜라이더면 회전·스케일을 반영한 꼭짓점 중 가장 높은 곳.
    /// 물리 위치(Body.position) 기준이라 생성 직후 물리 갱신 전에도 맞다.
    /// </summary>
    public float TopY
    {
        get
        {
            if (!UsesShapeCollider) return Body.position.y + Radius;
            shapeVertices ??= CollectVertices(shape);
            float scale = transform.localScale.x;
            float rad = Body.rotation * Mathf.Deg2Rad;
            float sin = Mathf.Sin(rad), cos = Mathf.Cos(rad);
            float top = float.NegativeInfinity;
            foreach (var p in shapeVertices)
                top = Mathf.Max(top, (p.x * sin + p.y * cos) * scale);
            return Body.position.y + top;
        }
    }

    private CircleCollider2D Circle => circle != null ? circle : circle = GetComponent<CircleCollider2D>();
    // 플레이 중 다시 컴파일돼 필드가 비어도 붙어 있는 컴포넌트를 다시 찾는다.
    private PolygonCollider2D Shape => shape != null ? shape : shape = GetComponent<PolygonCollider2D>();

    private void Awake()
    {
        Body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    /// <summary>그림을 담은 자식 (SpriteRenderer가 있는 Transform).</summary>
    public Transform Visual => spriteRenderer.transform;

    private int restingSortingOrder = int.MinValue;

    /// <summary>앞발에 끌려가는 동안 오븐(그림 순서 2) 위로 보이게 올린다 (false면 원래대로).</summary>
    public void SetLifted(bool lifted)
    {
        if (restingSortingOrder == int.MinValue) restingSortingOrder = spriteRenderer.sortingOrder;
        spriteRenderer.sortingOrder = lifted ? 6 : restingSortingOrder;
    }

    /// <summary>머지로 막 생긴 조각의 그림이 살짝 튀어나왔다 돌아온다. 충돌체·물리 크기는 바뀌지 않는다.</summary>
    public void PlayMergePop()
    {
        if (mergePopDuration <= 0f || mergePopScale <= 1f) return;
        popElapsed = 0f;
        TickPop(0f);
    }

    // 빠르게 mergePopScale까지 커졌다가(끝에서 느려짐) 천천히 1로 돌아온다.
    private void TickPop(float deltaTime)
    {
        if (popElapsed < 0f) return;
        popElapsed += deltaTime;
        float t = Mathf.Clamp01(popElapsed / mergePopDuration);
        float k;
        if (t < mergePopPeak)
        {
            float u = t / mergePopPeak;
            k = 1f - (1f - u) * (1f - u);
        }
        else
        {
            float u = (t - mergePopPeak) / (1f - mergePopPeak);
            k = 1f - u * u * (3f - 2f * u);
        }
        Visual.localScale = Vector3.one * Mathf.Lerp(1f, mergePopScale, k);
        if (t >= 1f)
        {
            popElapsed = -1f;
            Visual.localScale = Vector3.one;
        }
    }

    public void Setup(GameManager owner, PieceTierConfig config, int tier) =>
        Setup(owner, config, DropSpec.Normal(tier));

    public void Setup(GameManager owner, PieceTierConfig config, DropSpec spec)
    {
        game = owner;
        SpawnTime = Time.time;
        IsMerging = false;
        IsDebris = false;
        BakeDuration = 0f;
        BakeRemaining = 0f;
        inflateDuration = 0f;
        popElapsed = -1f;
        ApplySpec(config, spec);
    }

    /// <summary>
    /// 이 반죽을 소나기 반죽으로 만든다: 그림에 tint를 곱해 그을린 색으로 칠하고, 굽기 타이머가 없으며 머지하지 않는다.
    /// Setup 직후에 부른다.
    /// </summary>
    public void MakeDebris(Color tint)
    {
        IsDebris = true;
        BakeDuration = 0f;
        BakeRemaining = 0f;
        baseColor = new Color(baseColor.r * tint.r, baseColor.g * tint.g, baseColor.b * tint.b, baseColor.a);
        spriteRenderer.color = baseColor;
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
        if (Kind != PieceKind.Dough || IsDebris) return false;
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

        BeginInflate(fromRadius, inflateTime);

        // 굽는 동안 가만히 있던 조각은 잠들어 접촉 콜백이 오지 않는다. 깨워야 이미 닿아 있던
        // 같은 단계 조각과 머지하고, 위에 얹힌 휘핑크림이 이 조각의 단계로 바뀐다.
        Body.WakeUp();
    }

    /// <summary>
    /// 지금 크기에서 fromRadius 크기로 줄였다가 inflateTime 동안 원래 크기로 부풀린다. 충돌체가 한 번에 커져
    /// 이웃·벽과 깊게 겹쳐 끼는 것을 막고, 부푸는 동안 이웃을 천천히 밀어낸다. 0이면 바로 최종 크기.
    /// </summary>
    public void BeginInflate(float fromRadius, float inflateTime)
    {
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
    }

    /// <summary>머지로 생긴 조각의 충돌체가 부모 조각 크기에서 부푸는 시간(초). 0이면 한 번에 커진다.</summary>
    public float MergeInflateDuration => mergeInflateDuration;

    private void Update()
    {
        TickPop(Time.deltaTime);
        TickGlow();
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
    public void BecomeTier(PieceTierConfig config, int tier)
    {
        float fromRadius = Radius;
        ApplySpec(config, DropSpec.Normal(tier));
        BeginInflate(fromRadius, mergeInflateDuration); // 작은 휘핑크림이 갑자기 커져 이웃을 삼키지 않게 부풀린다
        Body.WakeUp();
    }

    private void ApplySpec(PieceTierConfig config, DropSpec spec)
    {
        this.config = config;
        this.spec = spec;
        Kind = spec.Kind;
        Tier = spec.Tier;
        Radius = config.RadiusOf(spec);

        var sr = spriteRenderer;
        config.ApplyLook(sr, spec);
        // ApplyLook은 렌더러의 Transform에 크기 스케일을 준다. 충돌체가 같이 커지도록 그 스케일을 루트로 옮기고,
        // 그림 자식은 1로 둔다 (머지 반응 중에만 1보다 커진다).
        if (sr.transform != transform)
        {
            transform.localScale = sr.transform.localScale;
            sr.transform.localScale = Vector3.one;
            popElapsed = -1f;
        }
        baseColor = sr.color;
        // 외곽선은 이 조각의 그림에 맞춘 것으로 바꾸고 끈다 (판매 중이면 GameManager가 다시 켠다).
        if (sellGlow != null) sellGlow.sprite = config.OutlineOf(spec);
        SetSellGlow(SellGlow.Off);
        // 콜라이더는 로컬 단위에서 스프라이트 지름에 맞추고, 실제 크기는 스케일이 정한다.
        Circle.radius = sr.sprite.bounds.extents.x;
        ApplyCollider(config.UsesShapeCollider(spec) ? CachedShapeOf(sr.sprite) : null);
        Body.mass = Radius * Radius * 4f;
    }

    // paths가 있으면 실루엣 콜라이더를 켜고 원을 끄며, 없으면 원만 켠다.
    private void ApplyCollider(Vector2[][] paths)
    {
        shapeVertices = null;
        if (paths == null)
        {
            Circle.enabled = true;
            if (Shape != null) shape.enabled = false;
            return;
        }

        if (Shape == null)
        {
            shape = gameObject.AddComponent<PolygonCollider2D>();
            shape.sharedMaterial = Circle.sharedMaterial;
        }
        shape.pathCount = paths.Length;
        for (int i = 0; i < paths.Length; i++) shape.SetPath(i, paths[i]);
        shape.enabled = true;
        Circle.enabled = false;
    }

    // 스프라이트별 단순화한 모양. 머지·굽기마다 다시 계산하지 않도록 둔다.
    // 플레이 시작마다 비워, 에디터에서 Physics Shape를 다시 만든 뒤에도 (도메인 리로드를 꺼 두어도) 새 모양을 쓴다.
    private static readonly Dictionary<Sprite, Vector2[][]> shapeCache = new Dictionary<Sprite, Vector2[][]>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearShapeCache() => shapeCache.Clear();

    private static Vector2[][] CachedShapeOf(Sprite sprite)
    {
        if (sprite == null) return null;
        if (!shapeCache.TryGetValue(sprite, out var paths)) shapeCache[sprite] = paths = ShapeOf(sprite);
        return paths;
    }

    private static Vector2[] CollectVertices(PolygonCollider2D collider)
    {
        var all = new List<Vector2>();
        for (int i = 0; i < collider.pathCount; i++) all.AddRange(collider.GetPath(i));
        return all.ToArray();
    }

    /// <summary>
    /// 스프라이트 Physics Shape를 꼭짓점을 줄여 돌려준다 (로컬 단위). 웨딩케이크는 직접 그린 층 윤곽
    /// (AgentScripts/SetupWeddingCakePhysicsShape.cs), 머핀·파이·케이크·반죽은 알파의 볼록 껍질
    /// (AgentScripts/SetupShapeColliders77.cs)이 들어 있다. 자동 생성 모양이어도 저해상도 픽셀의 계단 꼭짓점이
    /// 늘지 않게 1픽셀 오차 안에서 Douglas–Peucker로 단순화한다. 모양이 없으면 null (원 콜라이더를 쓴다).
    /// </summary>
    public static Vector2[][] ShapeOf(Sprite sprite)
    {
        if (sprite == null) return null;

        Vector2[][] result = null;
        int count = sprite.GetPhysicsShapeCount();
        if (count > 0)
        {
            float tolerance = 1f / sprite.pixelsPerUnit;
            var paths = new List<Vector2[]>();
            var points = new List<Vector2>();
            for (int i = 0; i < count; i++)
            {
                points.Clear();
                sprite.GetPhysicsShape(i, points);
                var simplified = SimplifyClosed(points, tolerance);
                if (simplified.Length >= 3) paths.Add(simplified);
            }
            if (paths.Count > 0) result = paths.ToArray();
        }
        return result;
    }

    // 닫힌 경로를 Douglas–Peucker로 단순화한다: 첫 점과 가장 먼 점으로 둘로 나눠 각각 줄인다.
    private static Vector2[] SimplifyClosed(List<Vector2> points, float tolerance)
    {
        int n = points.Count;
        if (n <= 4) return points.ToArray();
        int far = 0;
        float farDist = -1f;
        for (int i = 1; i < n; i++)
        {
            float d = (points[i] - points[0]).sqrMagnitude;
            if (d > farDist) { farDist = d; far = i; }
        }

        var keep = new bool[n];
        keep[0] = keep[far] = true;
        SimplifyRange(points, 0, far, tolerance, keep);
        // 뒤쪽 절반: far → n-1 → 0 (첫 점으로 닫힌다)
        var tail = new List<Vector2>(points.GetRange(far, n - far)) { points[0] };
        var tailKeep = new bool[tail.Count];
        SimplifyRange(tail, 0, tail.Count - 1, tolerance, tailKeep);
        for (int i = 1; i < tail.Count - 1; i++) if (tailKeep[i]) keep[far + i] = true;

        var result = new List<Vector2>();
        for (int i = 0; i < n; i++) if (keep[i]) result.Add(points[i]);
        return result.ToArray();
    }

    private static void SimplifyRange(List<Vector2> points, int first, int last, float tolerance, bool[] keep)
    {
        if (last - first < 2) return;
        Vector2 a = points[first], b = points[last];
        Vector2 ab = b - a;
        float len = ab.magnitude;
        int index = -1;
        float maxDist = tolerance;
        for (int i = first + 1; i < last; i++)
        {
            Vector2 ap = points[i] - a;
            float d = len > 0f ? Mathf.Abs(ab.x * ap.y - ab.y * ap.x) / len : ap.magnitude;
            if (d > maxDist) { maxDist = d; index = i; }
        }
        if (index < 0) return;
        keep[index] = true;
        SimplifyRange(points, first, index, tolerance, keep);
        SimplifyRange(points, index, last, tolerance, keep);
    }

    /// <summary>원래 색에 밝기를 곱한다 (1 = 원래 색). 손님 주문 판매 중 고를 수 있는 조각 표시용.</summary>
    public void SetBrightness(float brightness)
    {
        var c = baseColor;
        spriteRenderer.color = new Color(c.r * brightness, c.g * brightness, c.b * brightness, c.a);
    }

    /// <summary>판매 중 외곽선 발광을 바꾼다. 외곽선 그림이 없는 조각(특수 조각)은 늘 꺼진다.</summary>
    /// <summary>지금 외곽선 발광 상태.</summary>
    public SellGlow CurrentGlow => glow;

    public void SetSellGlow(SellGlow state)
    {
        glow = sellGlow != null && sellGlow.sprite != null ? state : SellGlow.Off;
        if (sellGlow == null) return;
        sellGlow.enabled = glow != SellGlow.Off;
        TickGlow();
    }

    // 고를 수 있으면 은은하게 깜빡이고(판매 중 Time.timeScale = 0이라 실제 시간), 고른 조각은 계속 켜 둔다.
    // 값은 매번 PieceTierConfig에서 읽어 플레이 중에 인스펙터에서 바꿔도 바로 보인다 (두께가 바뀌면 그 두께 그림으로).
    private void TickGlow()
    {
        if (glow == SellGlow.Off || sellGlow == null || config == null) return;
        var outline = config.OutlineOf(spec);
        if (sellGlow.sprite != outline) sellGlow.sprite = outline;
        float alpha = config.GlowSelectedAlpha;
        if (glow == SellGlow.Selectable || glow == SellGlow.Oven)
        {
            float wave = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * 2f * Mathf.PI / config.GlowPeriod);
            alpha = Mathf.Lerp(config.GlowMinAlpha, config.GlowMaxAlpha, wave);
        }
        var c = glow == SellGlow.Oven ? config.OvenGlowColor : config.GlowColor;
        c.a = alpha;
        sellGlow.color = c;
    }

    /// <summary>월드 좌표 point가 이 조각의 충돌체 안에 있는지.</summary>
    public bool ContainsPoint(Vector2 point)
    {
        var col = UsesShapeCollider ? (Collider2D)Shape : Circle;
        return col.enabled && col.OverlapPoint(point);
    }

    /// <summary>
    /// 이 조각 안에 중심이 삼켜진 작은 조각 other를 밖으로 밀어낸다 (사방이 꽉 막혀 부풀 때 이웃을 못 밀어낸 경우).
    /// 이 조각 중심에서 멀어지는 쪽으로 겹친 만큼 옮기고 속도를 준다. 옮겼으면 true.
    /// </summary>
    public bool Expel(Piece other)
    {
        var mine = UsesShapeCollider ? (Collider2D)Shape : Circle;
        var theirs = other.UsesShapeCollider ? (Collider2D)other.Shape : other.Circle;
        var d = mine.Distance(theirs);
        if (!d.isOverlapped) return false;
        Vector2 dir = other.Body.position - Body.position;
        dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.up;
        other.Body.position += dir * (-d.distance + 0.03f);
        other.Body.linearVelocity = dir * 1.5f;
        other.Body.WakeUp();
        return true;
    }

    /// <summary>
    /// 충돌체가 inner(판 안쪽 면) 밖으로 나간 만큼 되밀고, 벽 쪽으로 향하던 속도를 없앤다.
    /// 머지·굽기로 커진 조각이 벽을 깊이 파고들어 벽 반대편으로 밀려나는 것을 막는다.
    /// </summary>
    public void ConfineTo(Rect inner)
    {
        if (Body.bodyType != RigidbodyType2D.Dynamic) return;
        var col = UsesShapeCollider ? (Collider2D)Shape : Circle;
        var b = col.bounds;
        // 벽 두께의 절반(0.25)에 닿기 한참 전의 깊은 겹침만 되민다. 얕은 겹침은 물리가 풀게 둬 조각끼리 서로 겹친 채 굳지 않는다.
        const float slop = 0.1f;
        Vector2 shift = Vector2.zero;
        if (b.min.x < inner.xMin - slop) shift.x = inner.xMin - b.min.x;
        else if (b.max.x > inner.xMax + slop) shift.x = inner.xMax - b.max.x;
        if (b.min.y < inner.yMin - slop) shift.y = inner.yMin - b.min.y;
        if (shift == Vector2.zero) return;

        Body.position += shift;
        var v = Body.linearVelocity;
        if (shift.x * v.x < 0f) v.x = 0f;
        if (shift.y * v.y < 0f) v.y = 0f;
        Body.linearVelocity = v;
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

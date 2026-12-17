using UnityEngine;

/// <summary>
/// 현재 조각이 떨어질 자리를 보여 주는 세로 점선 (#27). 미리보기 아래에서 시작해, 현재 조각 크기의 원을 아래로
/// 굴려(CircleCast) 처음 닿는 곳(조각·바닥)까지 그린다. 미리보기가 보일 때만 보인다.
/// 조각 도트 격자에 맞춘 픽셀 점선이고, 텍스처는 코드에서 만든다. 조각보다 뒤에 그린다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class DropGuide : MonoBehaviour
{
    [SerializeField] private Dropper dropper;

    [Header("모양 (docs/art-style-guide.md \"드롭 가이드선\")")]
    [Tooltip("선 색 (기본: 판 벽 #B9A58C, 반투명)")]
    [SerializeField] private Color color = new Color(0.7254902f, 0.64705884f, 0.54901963f, 0.7f);
    [Tooltip("선 굵기 (조각 도트 수)")]
    [SerializeField, Min(1)] private int widthDots = 1;
    [Tooltip("점 하나의 길이 (조각 도트 수)")]
    [SerializeField, Min(1)] private int dashDots = 2;
    [Tooltip("점 사이 간격 (조각 도트 수)")]
    [SerializeField, Min(0)] private int gapDots = 2;
    [Tooltip("조각 도트 하나의 월드 크기 (카메라 Orthographic Size 6에서 1유닛 = 22.5도트)")]
    [SerializeField, Min(0.001f)] private float dotUnits = 1f / 22.5f;
    [Tooltip("미리보기 아래 가장자리와 선 사이 틈 (조각 도트 수)")]
    [SerializeField, Min(0)] private int topGapDots = 1;
    [Tooltip("정렬 순서. 받침(-10)보다 앞, 조각(1)보다 뒤")]
    [SerializeField] private int sortingOrder = -5;
    [Tooltip("아래로 찾는 최대 거리 (유닛)")]
    [SerializeField, Min(0.1f)] private float maxDistance = 20f;

    private SpriteRenderer line;
    private Sprite dashSprite;
    private Texture2D dashTexture;
    private int builtWidth, builtDash, builtGap;
    private ContactFilter2D filter;
    private readonly RaycastHit2D[] hits = new RaycastHit2D[8];

    /// <summary>선이 보이는지.</summary>
    public bool IsVisible => line != null && line.enabled;
    /// <summary>선 위쪽 끝 y (월드).</summary>
    public float TopY { get; private set; }
    /// <summary>선 아래쪽 끝 y (월드). 현재 조각이 떨어져 닿을 때 조각의 아래쪽 끝.</summary>
    public float BottomY { get; private set; }

    private void Awake()
    {
        line = GetComponent<SpriteRenderer>();
        line.drawMode = SpriteDrawMode.Tiled;
        line.tileMode = SpriteTileMode.Continuous;
        line.enabled = false;
        filter = new ContactFilter2D { useTriggers = false };
        filter.NoFilter();
        filter.useTriggers = false;
    }

    private void OnDestroy()
    {
        if (dashSprite != null) Destroy(dashSprite);
        if (dashTexture != null) Destroy(dashTexture);
    }

    // Dropper.Update가 미리보기를 옮긴 뒤에 따라간다.
    private void LateUpdate()
    {
        if (dropper == null || !dropper.IsPreviewVisible)
        {
            line.enabled = false;
            return;
        }

        Vector2 origin = dropper.PreviewPosition;
        float radius = dropper.CurrentRadius;
        float landingCenterY = FindLandingCenterY(origin, radius);

        float period = (dashDots + gapDots) * dotUnits;
        float top = Snap(origin.y - radius - topGapDots * dotUnits);
        float bottom = landingCenterY - radius;
        // 점 하나 + 간격 단위로 끊어 위쪽 끝의 무늬가 늘 같게 한다.
        int periods = Mathf.FloorToInt((top - bottom) / period);
        float length = periods * period - gapDots * dotUnits;
        if (periods <= 0 || length <= 0f)
        {
            line.enabled = false;
            return;
        }

        EnsureSprite();
        line.color = color;
        line.sortingOrder = sortingOrder;
        line.size = new Vector2(widthDots * dotUnits, length);
        transform.position = new Vector3(Snap(origin.x), top, transform.position.z);
        TopY = top;
        BottomY = top - length;
        line.enabled = true;
    }

    // 현재 조각 크기의 원을 미리보기 자리에서 아래로 굴려 처음 닿는 곳의 원 중심 y.
    private float FindLandingCenterY(Vector2 origin, float radius)
    {
        int count = Physics2D.CircleCast(origin, radius, Vector2.down, filter, hits, maxDistance);
        float best = maxDistance;
        for (int i = 0; i < count; i++)
        {
            var hit = hits[i];
            if (hit.collider == null || hit.collider.isTrigger) continue;
            if (hit.distance < best) best = hit.distance;
        }
        return origin.y - best;
    }

    private float Snap(float v) => Mathf.Round(v / dotUnits) * dotUnits;

    // 점 하나 + 간격 한 칸짜리 세로 텍스처(위가 점). Tiled로 그려 점선이 된다.
    private void EnsureSprite()
    {
        if (dashSprite != null && builtWidth == widthDots && builtDash == dashDots && builtGap == gapDots) return;
        if (dashSprite != null) Destroy(dashSprite);
        if (dashTexture != null) Destroy(dashTexture);

        int height = dashDots + gapDots;
        dashTexture = new Texture2D(widthDots, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "DropGuideDash",
        };
        for (int y = 0; y < height; y++)
        {
            // 텍스처 y는 아래에서 위로: 위쪽 dashDots 줄이 점
            var c = y >= gapDots ? Color.white : Color.clear;
            for (int x = 0; x < widthDots; x++) dashTexture.SetPixel(x, y, c);
        }
        dashTexture.Apply();
        dashSprite = Sprite.Create(dashTexture, new Rect(0, 0, widthDots, height), new Vector2(0.5f, 1f),
            1f / dotUnits, 0, SpriteMeshType.FullRect);
        dashSprite.name = "DropGuideDash";
        line.sprite = dashSprite;
        builtWidth = widthDots;
        builtDash = dashDots;
        builtGap = gapDots;
    }
}

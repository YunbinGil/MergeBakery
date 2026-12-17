using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 오븐 굽기: 굽기 전 반죽마다 위에 남은 굽기 시간 원형 게이지를 띄운다 (HUD 캔버스).
/// 링이 남은 시간만큼 남아 있다가 줄어들고, 색은 연한 황금색에서 짙은 캐러멜색으로 구워져 간다.
/// </summary>
/// <remarks>
/// 게이지 묶음(gaugeRoot)은 씬에 미리 만들어 두고, 게이지 하나하나는 반죽 수에 맞춰 코드에서 만들어 재사용한다.
/// 링 스프라이트는 코드에서 만든다. 게이지는 클릭을 받지 않는다 (드롭·조각 고르기 입력과 겹치지 않게).
/// </remarks>
public class BakeGaugeView : MonoBehaviour
{
    private class Gauge
    {
        public RectTransform root;
        public Image fill;
    }

    [SerializeField] private GameManager game;
    [SerializeField] private Camera worldCamera;
    [Tooltip("게이지들을 담는 묶음. 다른 HUD보다 아래(먼저) 그려지게 캔버스의 앞쪽 자식으로 둔다")]
    [SerializeField] private RectTransform gaugeRoot;

    [Header("모양")]
    [Tooltip("게이지 링 지름 / 반죽 지름")]
    [SerializeField, Range(0.2f, 1.5f)] private float sizeRatio = 0.75f;
    [Tooltip("링 두께 / 링 반지름")]
    [SerializeField, Range(0.05f, 1f)] private float ringThickness = 0.3f;

    [Header("색 (굽기)")]
    [Tooltip("링 바탕: 오븐 속 어두운 갈색")]
    [SerializeField] private Color trackColor = new Color(0.45f, 0.24f, 0.08f, 0.45f);
    [Tooltip("막 넣었을 때: 연한 황금색")]
    [SerializeField] private Color rawColor = new Color(0.98f, 0.76f, 0.32f, 1f);
    [Tooltip("다 구워질 때: 짙은 캐러멜색")]
    [SerializeField] private Color bakedColor = new Color(0.76f, 0.36f, 0.07f, 1f);

    private readonly List<Gauge> gauges = new List<Gauge>();
    private Canvas canvas;
    private Sprite ringSprite;

    private void Awake()
    {
        canvas = gaugeRoot.GetComponentInParent<Canvas>();
        ringSprite = CreateRingSprite(128, ringThickness);
    }

    private void OnDestroy()
    {
        if (ringSprite == null) return;
        Destroy(ringSprite.texture);
        Destroy(ringSprite);
    }

    private void LateUpdate()
    {
        int used = 0;
        foreach (var piece in game.Pieces)
        {
            if (piece.Kind != PieceKind.Dough || piece.IsDebris) continue;
            var gauge = used < gauges.Count ? gauges[used] : CreateGauge();
            used++;
            Place(gauge, piece);
        }
        for (int i = 0; i < gauges.Count; i++)
        {
            bool active = i < used;
            if (gauges[i].root.gameObject.activeSelf != active) gauges[i].root.gameObject.SetActive(active);
        }
    }

    // 화면 비율이 바뀌어도 반죽 중심에, 반죽 크기에 맞춰 붙어 있게 한다.
    private void Place(Gauge gauge, Piece piece)
    {
        Vector3 center = piece.transform.position;
        Vector3 screenCenter = worldCamera.WorldToScreenPoint(center);
        Vector3 screenEdge = worldCamera.WorldToScreenPoint(center + Vector3.right * piece.Radius);
        float diameter = 2f * (screenEdge.x - screenCenter.x) * sizeRatio / canvas.scaleFactor;

        gauge.root.position = screenCenter;
        gauge.root.sizeDelta = new Vector2(diameter, diameter);

        float remaining = piece.BakeRemainingRatio;
        gauge.fill.fillAmount = remaining;
        gauge.fill.color = Color.Lerp(rawColor, bakedColor, 1f - remaining);
    }

    private Gauge CreateGauge()
    {
        var root = NewImage("BakeGauge", gaugeRoot, trackColor);
        var fill = NewImage("Fill", root.rectTransform, rawColor);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = (int)Image.Origin360.Top;
        fill.fillClockwise = true;
        var fillRect = fill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;

        var gauge = new Gauge { root = root.rectTransform, fill = fill };
        gauges.Add(gauge);
        return gauge;
    }

    private Image NewImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.sprite = ringSprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    // 가장자리를 부드럽게 한 흰 링. thickness는 바깥 반지름에 대한 두께 비율.
    private static Sprite CreateRingSprite(int size, float thickness)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "BakeGaugeRing",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };
        float outer = size * 0.5f - 1f;
        float inner = outer * (1f - thickness);
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - size * 0.5f, dy = y + 0.5f - size * 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(outer - d + 0.5f) * Mathf.Clamp01(d - inner + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}

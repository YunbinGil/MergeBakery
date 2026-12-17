using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 타이틀 그림(로고 포함)이 화면 비율에 따라 잘리지 않게 AspectRatioFitter 방식을 고른다 (#26).
/// 그림보다 넓은 화면(21:9)은 화면을 꽉 채우되 위를 맞춰 아래만 잘리게 하고(로고는 위에 있다),
/// 로고가 잘릴 만큼 좁은 화면(세로 화면)은 그림 전체를 넣고 남는 위아래를 letterbox 색으로 채운다.
/// 타이틀 그림 오브젝트(AspectRatioFitter가 있는 Background)에 붙인다.
/// </summary>
[RequireComponent(typeof(AspectRatioFitter))]
public class TitleBackgroundFit : MonoBehaviour
{
    [Tooltip("화면 비율(너비/높이)이 이보다 좁으면 그림 전체를 넣는다. 그 위에서는 화면을 채우고 양옆을 자른다")]
    [SerializeField, Min(0.1f)] private float minFillAspect = 1.3f;
    [Tooltip("그림 전체를 넣을 때 남는 곳을 칠하는 Image (타이틀 화면 루트). 채울 때는 투명")]
    [SerializeField] private Image letterbox;
    [SerializeField] private Color letterboxColor = new Color32(0xED, 0xE6, 0xDA, 0xFF);

    private AspectRatioFitter fitter;
    private RectTransform rect;
    private RectTransform parentRect;
    private Color clearColor;
    private float lastAspect = -1f;

    private void Awake()
    {
        fitter = GetComponent<AspectRatioFitter>();
        rect = (RectTransform)transform;
        parentRect = (RectTransform)transform.parent;
        if (letterbox != null) clearColor = letterbox.color;
    }

    private void OnEnable() => Apply();

    private void Update() => Apply();

    private void Apply()
    {
        if (fitter == null || parentRect == null) return;
        Vector2 size = parentRect.rect.size;
        if (size.y <= 0f) return;
        float aspect = size.x / size.y;
        if (Mathf.Approximately(aspect, lastAspect)) return;
        lastAspect = aspect;

        bool fit = aspect < minFillAspect;
        fitter.aspectMode = fit ? AspectRatioFitter.AspectMode.FitInParent : AspectRatioFitter.AspectMode.EnvelopeParent;
        // 그림보다 넓으면 위를 맞춰 아래만 자른다. 그 밖에는 가운데.
        rect.pivot = new Vector2(0.5f, !fit && aspect > fitter.aspectRatio ? 1f : 0.5f);
        if (letterbox != null) letterbox.color = fit ? letterboxColor : clearColor;
    }
}

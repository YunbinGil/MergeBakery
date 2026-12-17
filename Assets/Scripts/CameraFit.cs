using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 화면 비율이 16:9가 아니어도 16:9 기준 화면(판·주문 카드·다음 조각 자리) 전체가 보이게 월드 카메라 크기를 맞춘다 (#26).
/// 16:9보다 좁은 화면(16:10, 4:3, 세로 화면)은 위아래를 넓혀 보고, 넓은 화면(21:9)은 기준 크기 그대로 양옆을 더 본다.
/// HUD 캔버스는 CanvasScaler Expand(기준 1920×1080)로 같은 비율로 줄어들어, 월드에 붙는 UI와 크기가 맞는다.
/// 넓어진 화면을 배경 그림이 덮지 못하면(세로 화면 등) 나무만 있는 타일을 배경 둘레에 이어 붙인다 (도트 크기는 그대로).
/// Main Camera에 붙인다.
/// </summary>
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(Camera))]
public class CameraFit : MonoBehaviour
{
    [Tooltip("기준 화면(16:9)에서의 Orthographic Size. 이 높이 × 기준 비율의 너비가 언제나 보인다")]
    [SerializeField, Min(0.1f)] private float baseOrthographicSize = 6f;
    [Tooltip("기준 화면 비율 (너비 / 높이). HUD CanvasScaler의 기준 해상도와 같게 둔다")]
    [SerializeField, Min(0.1f)] private float baseAspect = 16f / 9f;

    [Header("배경")]
    [Tooltip("카메라가 보는 곳을 덮어야 하는 월드 배경 (가운데가 원점)")]
    [SerializeField] private SpriteRenderer background;
    [Tooltip("배경 위쪽에 이어 붙이는 나무 타일 (배경과 너비가 같고, 배경 높이가 타일 높이의 배수)")]
    [SerializeField] private Sprite tileAbove;
    [Tooltip("배경 아래쪽과 양옆 아래 절반에 이어 붙이는 나무 타일")]
    [SerializeField] private Sprite tileBelow;
    [Tooltip("카메라 흔들림 등으로 화면 가장자리가 움직일 여유 (월드 유닛, 한쪽)")]
    [SerializeField, Min(0f)] private float backgroundMargin = 0.35f;

    private readonly List<SpriteRenderer> tiles = new List<SpriteRenderer>();

    private Camera fitCamera;
    private int lastWidth = -1;
    private int lastHeight = -1;

    /// <summary>지금 카메라가 보는 월드 크기 (흔들림 제외).</summary>
    public Vector2 ViewSize => new Vector2(fitCamera.orthographicSize * 2f * fitCamera.aspect, fitCamera.orthographicSize * 2f);

    private void Awake()
    {
        fitCamera = GetComponent<Camera>();
        Apply();
    }

    private void Update()
    {
        if (Screen.width != lastWidth || Screen.height != lastHeight) Apply();
    }

    private void Apply()
    {
        lastWidth = Screen.width;
        lastHeight = Screen.height;
        fitCamera.ResetAspect();
        float aspect = fitCamera.aspect;
        if (aspect <= 0f) return;

        fitCamera.orthographicSize = baseOrthographicSize * Mathf.Max(1f, baseAspect / aspect);
        FitBackground();
    }

    // 배경이 화면(+여유)을 덮지 못하는 곳에 타일을 격자로 깐다. 격자는 배경 칸(배경 너비 × 타일 높이)에 맞춘다.
    private void FitBackground()
    {
        int used = 0;
        if (background != null && background.sprite != null && tileAbove != null && tileBelow != null)
        {
            Vector2 bgSize = background.sprite.bounds.size;
            Vector2 cell = new Vector2(bgSize.x, tileAbove.bounds.size.y);
            Vector2 center = background.transform.position;
            Vector2 half = ViewSize * 0.5f + backgroundMargin * Vector2.one;
            Vector2 view = (Vector2)transform.position;
            float bgTop = center.y + bgSize.y * 0.5f;
            int bgRows = Mathf.RoundToInt(bgSize.y / cell.y);

            int colMin = Mathf.FloorToInt((view.x - half.x - center.x) / cell.x + 0.5f);
            int colMax = Mathf.FloorToInt((view.x + half.x - center.x) / cell.x + 0.5f);
            // 행 0 = 배경 맨 위 칸, 위로 갈수록 음수
            int rowMin = Mathf.FloorToInt((bgTop - (view.y + half.y)) / cell.y);
            int rowMax = Mathf.FloorToInt((bgTop - (view.y - half.y)) / cell.y);
            for (int col = colMin; col <= colMax; col++)
            {
                for (int row = rowMin; row <= rowMax; row++)
                {
                    if (col == 0 && row >= 0 && row < bgRows) continue;
                    var tile = TileAt(used++);
                    tile.sprite = row < bgRows / 2 ? tileAbove : tileBelow;
                    tile.transform.position = new Vector3(center.x + col * cell.x, bgTop - (row + 0.5f) * cell.y,
                                                          background.transform.position.z);
                    tile.gameObject.SetActive(true);
                }
            }
        }
        for (int i = used; i < tiles.Count; i++) tiles[i].gameObject.SetActive(false);
    }

    private SpriteRenderer TileAt(int index)
    {
        while (tiles.Count <= index)
        {
            var go = new GameObject($"BackgroundTile{tiles.Count}");
            go.transform.SetParent(background.transform.parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = background.sharedMaterial;
            sr.sortingLayerID = background.sortingLayerID;
            sr.sortingOrder = background.sortingOrder;
            sr.color = background.color;
            tiles.Add(sr);
        }
        return tiles[index];
    }
}

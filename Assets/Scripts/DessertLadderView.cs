using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// 플레이 화면 오른쪽 아래 디저트 단계 사다리. 1단계부터 최고 단계까지 조각 그림과 이름을 한 줄씩 방향을 바꿔(첫 줄 왼→오, 다음 줄 오→왼 …)
/// 늘어놓고, 그 아래에 그림과 이름이 다 올라가는 두꺼운 그림자 길(뒤집힌 S자)을 깐다.
/// 판·칸·길은 씬에 미리 만들어 둔다: 단계가 바뀌면 인스펙터 메뉴 "사다리 다시 만들기"로 <see cref="PieceTierConfig"/>에서 다시 읽어 만든다.
/// 실행 중에는 그리지 않고, 사다리 키(입력 에셋 Gameplay/Ladder, F1)로 보임·숨김만 바꾼다 (값은 <see cref="LadderVisibility"/>에 저장).
/// 판이 시작된 뒤(플레이·판매·일시정지·게임오버)에만 보인다.
/// </summary>
public class DessertLadderView : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private ScreenFlow flow;
    [Tooltip("룰지가 열려 있는 동안은 사다리 키를 무시한다")]
    [SerializeField] private RulebookView rulebook;
    [Tooltip("보임·숨김 키 (Gameplay/Ladder)")]
    [SerializeField] private InputActionReference toggleAction;
    [Tooltip("판과 칸이 들어 있는 자식. 숨길 때 이 오브젝트를 끈다 (이 컴포넌트는 키를 받으려고 켜 둔다)")]
    [SerializeField] private RectTransform panel;
    [Tooltip("마지막으로 만든 단계 칸 수 (\"사다리 다시 만들기\"가 채운다)")]
    [SerializeField] private int builtTierCount;

    [Header("다시 만들기: 그림")]
    [Tooltip("판 배경 (ui_panel, Sliced)")]
    [SerializeField] private Sprite panelSprite;
    [Tooltip("그림자 길 가로 띠 (ui_ladder_band)")]
    [SerializeField] private Sprite pathBandSprite;
    [Tooltip("그림자 길 오른쪽으로 꺾이는 반원 (ui_ladder_turn). 왼쪽은 뒤집어 쓴다")]
    [SerializeField] private Sprite pathTurnSprite;
    [Tooltip("그림자 길 시작의 둥근 머리 (ui_ladder_cap). 끝은 뒤집어 쓴다")]
    [SerializeField] private Sprite pathCapSprite;
    [Tooltip("오른쪽 화살표 (ui_icon_arrow_right). 왼쪽은 뒤집고, 아래는 돌려 쓴다")]
    [SerializeField] private Sprite arrowSprite;
    [Tooltip("칸 사이 화살표를 만들지 (지금은 길이 방향을 보여 줘서 끔)")]
    [SerializeField] private bool showArrows;
    [SerializeField] private TMP_FontAsset font;

    [Header("다시 만들기: 글자")]
    [SerializeField] private string title = "디저트 단계";
    [Tooltip("Ramche는 12의 배수만")]
    [SerializeField, Min(12)] private float titleSize = 36f;
    [SerializeField, Min(12)] private float nameSize = 24f;
    [SerializeField] private Color textColor = new Color32(0x3B, 0x30, 0x30, 0xFF);
    [SerializeField] private Color arrowColor = new Color32(0x3B, 0x30, 0x30, 0xFF);

    [Header("다시 만들기: 배치 (캔버스 단위, 4의 배수로)")]
    [Tooltip("한 줄에 놓는 단계 수")]
    [SerializeField, Min(1)] private int columns = 3;
    [Tooltip("같은 줄 칸 중심 사이 거리 (가장 긴 품목 이름이 겹치지 않게)")]
    [SerializeField] private float columnSpacing = 128f;
    [Tooltip("판 안쪽 여백")]
    [SerializeField] private float panelPadding = 16f;
    [Tooltip("제목 아래 간격")]
    [SerializeField] private float titleGap = 8f;
    [Tooltip("그림과 이름 사이 간격")]
    [SerializeField] private float nameGap = 4f;
    [Tooltip("1단계 그림의 긴 변 (단계가 오를수록 iconMaxSize까지 조금씩 커진다. 같게 두면 모두 같은 크기)")]
    [SerializeField, Min(8f)] private float iconMinSize = 64f;
    [Tooltip("최고 단계 그림의 긴 변. 그림 + 이름이 길 두께 안에 들어가야 한다")]
    [SerializeField, Min(8f)] private float iconMaxSize = 72f;

    private const float UnitsPerDot = 4f;   // UI 스프라이트 도트 하나 = 4단위 (1920×1080 캔버스)

    /// <summary>지금 화면에 보이는지.</summary>
    public bool IsVisible => panel != null && panel.gameObject.activeSelf;

    /// <summary>씬에 만들어 둔 단계 칸 수 (테스트용). PieceTierConfig.TierCount와 다르면 다시 만들어야 한다.</summary>
    public int TierCellCount => builtTierCount;

    private void OnEnable()
    {
        game.StateChanged += OnStateChanged;
        LadderVisibility.Changed += OnVisibilityChanged;
        toggleAction.action.performed += OnTogglePerformed;
        toggleAction.action.Enable();
        Refresh();
    }

    private void OnDisable()
    {
        game.StateChanged -= OnStateChanged;
        LadderVisibility.Changed -= OnVisibilityChanged;
        toggleAction.action.performed -= OnTogglePerformed;
        toggleAction.action.Disable();
    }

    private void OnStateChanged(GameManager.GameState _) => Refresh();

    private void OnVisibilityChanged(bool _) => Refresh();

    private void OnTogglePerformed(InputAction.CallbackContext _) => TryToggle();

    /// <summary>사다리 키 동작: 판이 시작된 뒤에만, 화면 전환·룰지가 열린 동안은 무시. 바꿨으면 true.</summary>
    public bool TryToggle()
    {
        if (!game.HasStarted) return false;
        if (flow != null && flow.IsTransitioning) return false;
        if (rulebook != null && rulebook.IsOpen) return false;
        LadderVisibility.Toggle();
        return true;
    }

    private void Refresh()
    {
        bool visible = game.HasStarted && LadderVisibility.IsShown;
        if (panel.gameObject.activeSelf != visible) panel.gameObject.SetActive(visible);
    }

#if UNITY_EDITOR
    /// <summary>
    /// 판 안의 제목·길·단계 칸을 지우고 PieceTierConfig에서 다시 만든다 (Edit Mode 전용, 씬을 저장한다).
    /// 위치는 판 왼쪽 위에서부터 재고(아래가 +), 판은 피벗(오른쪽 아래)에 맞춰 크기만 바꾼다.
    /// </summary>
    [ContextMenu("사다리 다시 만들기")]
    public string Rebuild()
    {
        if (EditorApplication.isPlaying) return "Edit Mode에서만";
        if (game == null || panel == null || pathBandSprite == null || pathTurnSprite == null || pathCapSprite == null)
            return "연결이 비어 있음";
        for (int i = panel.childCount - 1; i >= 0; i--) DestroyImmediate(panel.GetChild(i).gameObject);

        var config = game.Config;
        int count = config.TierCount;
        int cols = Mathf.Min(columns, count);
        int rows = Mathf.CeilToInt(count / (float)cols);
        float nameHeight = nameSize + 4f;
        float blockHeight = iconMaxSize + nameGap + nameHeight;

        // 길 치수는 스프라이트에서: 두께 = 띠 높이, 줄 중심 사이 = 반원 높이 - 두께, 꺾이는 바깥까지 = 반원 너비
        float pathWidth = pathBandSprite.rect.height * UnitsPerDot;
        float turnOuter = pathTurnSprite.rect.width * UnitsPerDot;
        float rowSpacing = pathTurnSprite.rect.height * UnitsPerDot - pathWidth;
        float capWidth = pathCapSprite.rect.width * UnitsPerDot;
        float side = rows > 1 ? turnOuter : capWidth;

        float width = Up4(panelPadding * 2f + side * 2f + (cols - 1) * columnSpacing);
        float x0 = width / 2f - (cols - 1) * columnSpacing / 2f;
        float ColumnX(int col) => x0 + col * columnSpacing;

        var background = panel.GetComponent<Image>();
        if (background == null) background = panel.gameObject.AddComponent<Image>();
        background.sprite = panelSprite;
        background.type = Image.Type.Sliced;
        background.pixelsPerUnitMultiplier = 1f;
        background.color = Color.white;
        background.raycastTarget = false;

        float y = panelPadding;
        float titleHeight = titleSize + 8f;
        var titleText = AddText("Title", title, titleSize, new Vector2(width - panelPadding * 2f, titleHeight));
        titleText.rectTransform.anchoredPosition = new Vector2(width / 2f, -y);
        y += titleHeight + titleGap;

        float pathTop = y;
        float RowY(int r) => pathTop + pathWidth / 2f + r * rowSpacing;   // 줄 중심 = 길 중심선

        // ── 그림자 길: 길 조각은 반투명이라 겹치지 않게 맞댄다 (띠는 첫 칸 중심 ~ 마지막 칸 중심, 반원·머리는 그 바깥)
        var path = AddChild("Path", Vector2.zero, new Vector2(0f, 1f), typeof(RectTransform));
        for (int r = 0; r < rows; r++)
        {
            int inRow = Mathf.Min(cols, count - r * cols);
            bool leftToRight = r % 2 == 0;
            float startX = ColumnX(leftToRight ? 0 : cols - 1);
            float endX = ColumnX(leftToRight ? inRow - 1 : cols - inRow);
            float rowY = RowY(r);

            var band = AddImage($"Band{r}", pathBandSprite, Color.white,
                new Vector2(Mathf.Abs(endX - startX), pathWidth), new Vector2(0f, 0.5f), path);
            band.preserveAspect = false;
            band.rectTransform.anchoredPosition = new Vector2(Mathf.Min(startX, endX), -rowY);

            if (r == 0) AddPathPiece("StartCap", pathCapSprite, new Vector2(startX, -rowY), new Vector2(1f, 0.5f), !leftToRight, path);
            if (r < rows - 1)
                AddPathPiece($"Turn{r}", pathTurnSprite, new Vector2(endX, -(rowY + rowSpacing / 2f)), new Vector2(0f, 0.5f), !leftToRight, path);
            else
                AddPathPiece("EndCap", pathCapSprite, new Vector2(endX, -rowY), new Vector2(1f, 0.5f), leftToRight, path);
        }

        // ── 단계 칸: 그림은 iconMaxSize 칸 가운데, 이름은 그 아래. 칸(그림 + 이름)은 길 중심선에 가운데 맞춤
        for (int r = 0; r < rows; r++)
        {
            int first = r * cols;
            int inRow = Mathf.Min(cols, count - first);
            bool leftToRight = r % 2 == 0;
            float blockTop = RowY(r) - blockHeight / 2f;

            for (int i = 0; i < inRow; i++)
            {
                int tier = first + i;
                int col = leftToRight ? i : cols - 1 - i;
                float cx = ColumnX(col);
                var data = config.Get(tier);

                var icon = AddImage($"Tier{tier}", data.sprite, data.tint, IconSize(data.sprite, tier, count), new Vector2(0.5f, 0.5f));
                icon.rectTransform.anchoredPosition = new Vector2(cx, -(blockTop + iconMaxSize / 2f));

                var label = AddText($"Tier{tier}Name", data.name, nameSize, new Vector2(columnSpacing, nameHeight));
                label.rectTransform.anchoredPosition = new Vector2(cx, -(blockTop + iconMaxSize + nameGap));

                if (showArrows && i < inRow - 1)
                {
                    int nextCol = leftToRight ? col + 1 : col - 1;
                    AddArrow($"Arrow{tier}", new Vector2((cx + ColumnX(nextCol)) / 2f, -(blockTop + iconMaxSize / 2f)), leftToRight ? 0f : 180f);
                }
            }

            if (showArrows && r < rows - 1)
                AddArrow($"Arrow{first + inRow - 1}", new Vector2(ColumnX(leftToRight ? cols - 1 : 0), -(RowY(r) + rowSpacing / 2f)), -90f);
        }

        panel.sizeDelta = new Vector2(width, Up4(pathTop + (rows - 1) * rowSpacing + pathWidth + panelPadding));
        builtTierCount = count;
        EditorUtility.SetDirty(this);
        EditorSceneManager.MarkSceneDirty(gameObject.scene);
        EditorSceneManager.SaveScene(gameObject.scene);
        return $"단계 {count}칸, {rows}줄, 판 {panel.sizeDelta}";
    }

    // 단계가 오를수록 iconMinSize → iconMaxSize로 조금씩 커지게, 긴 변을 그 크기에 맞춘다.
    private Vector2 IconSize(Sprite sprite, int tier, int count)
    {
        float target = Mathf.Lerp(iconMinSize, iconMaxSize, count > 1 ? tier / (float)(count - 1) : 1f);
        if (sprite == null) return Vector2.one * target;
        Vector2 size = sprite.rect.size;
        return size * (target / Mathf.Max(size.x, size.y));
    }

    private static float Up4(float v) => Mathf.Ceil(v / 4f) * 4f;

    // 판(또는 parent) 왼쪽 위를 기준으로 놓는 자식
    private RectTransform AddChild(string name, Vector2 size, Vector2 pivot, System.Type component, RectTransform parent = null)
    {
        var go = component == typeof(RectTransform) ? new GameObject(name, typeof(RectTransform)) : new GameObject(name, typeof(RectTransform), component);
        go.layer = panel.gameObject.layer;
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent != null ? parent : panel, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = pivot;
        rt.sizeDelta = size;
        return rt;
    }

    private Image AddImage(string name, Sprite sprite, Color color, Vector2 size, Vector2 pivot, RectTransform parent = null)
    {
        var img = AddChild(name, size, pivot, typeof(Image), parent).GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    // 스프라이트 원래 크기(도트 하나 = 4단위)로 놓는 길 조각. flip이면 좌우로 뒤집는다 (피벗 기준).
    private void AddPathPiece(string name, Sprite sprite, Vector2 position, Vector2 pivot, bool flip, RectTransform parent)
    {
        var img = AddImage(name, sprite, Color.white, sprite.rect.size * UnitsPerDot, pivot, parent);
        img.rectTransform.anchoredPosition = position;
        img.rectTransform.localScale = new Vector3(flip ? -1f : 1f, 1f, 1f);
    }

    private TMP_Text AddText(string name, string text, float size, Vector2 box)
    {
        var tmp = AddChild(name, box, new Vector2(0.5f, 1f), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = size;
        tmp.color = textColor;
        tmp.alignment = TextAlignmentOptions.Top;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.raycastTarget = false;
        tmp.text = text;
        return tmp;
    }

    private void AddArrow(string name, Vector2 center, float angle)
    {
        if (arrowSprite == null) return;
        var img = AddImage(name, arrowSprite, arrowColor, arrowSprite.rect.size * UnitsPerDot, new Vector2(0.5f, 0.5f));
        img.rectTransform.anchoredPosition = center;
        img.rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);
    }
#endif
}

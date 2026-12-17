using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 룰지(게임 설명서) 창. 모드 선택 화면 오른쪽 위 물음표 버튼, 플레이 중 일시정지 버튼 왼쪽 도움말 버튼, 도움말 키(Gameplay/Help)로 열고,
/// X 버튼·도움말 키·Esc(ScreenFlow)로 어느 장에서든 닫는다.
/// 아래 화살표 버튼으로 장을 넘기고, 지금 몇 번째 장인지(예: 2 / 4) 보여 준다.
/// </summary>
/// <remarks>
/// 장과 항목의 문구·그림은 RulebookContent 에셋에 있다. 항목은 "번호. 요약" + 들여 쓴 설명 + 옆 그림으로 놓고,
/// 설명의 &lt;link&gt; 말과 그림 위 자리에 빨간 동그라미, 둘 사이에 화살표를 PixelMarks로 덧그린다.
/// 모드 선택 화면(Ready)에서는 1장부터 연다. 플레이 중에 열면 일시정지하고 그 모드의 첫 장(클래식 1장, 영업 2장)부터 열며,
/// 닫으면 이어서 플레이한다. 일시정지 중에 열면 일시정지 패널 대신 보이고, 닫으면 일시정지 패널로 돌아간다.
/// 그 밖의 화면으로 가면 닫힌다. 열려 있는 동안 뒤의 버튼은 눌리지 않는다(어두운 막).
/// </remarks>
public class RulebookView : MonoBehaviour
{
    [Serializable]
    private struct ItemSlot
    {
        public RectTransform root;
        public TMP_Text headline;
        public TMP_Text body;
        [Tooltip("그림 틀 (ui_panel). 그림은 틀 안쪽 여백만큼 들어가 있다")]
        public RectTransform frame;
        public Image picture;
    }

    [Serializable]
    private struct TabSlot
    {
        public Button button;
        [Tooltip("탭 그림. 앵커·피벗은 창 오른쪽 위 기준, 안 눌렸을 때 위치는 처음 한 번 기억한다")]
        public RectTransform rect;
        public TMP_Text label;
        [Tooltip("이 탭의 장에서 쓰는 제목 리본·차양 그림 (탭 색). 비워 두면 그대로 둔다")]
        public Sprite ribbonSprite;
        public Sprite awningSprite;
    }

    [SerializeField] private GameManager game;
    [SerializeField] private ScreenFlow flow;
    [SerializeField] private RulebookContent content;
    [Tooltip("모드 선택 화면 오른쪽 위 물음표 버튼")]
    [SerializeField] private Button openButton;
    [Tooltip("플레이 중 일시정지 버튼 왼쪽 도움말 버튼. 일시정지 버튼과 같이 판 시작 뒤 보이고 플레이 중에만 눌린다")]
    [SerializeField] private Button playButton;
    [Tooltip("룰지 열기·닫기 키 (Gameplay/Help)")]
    [SerializeField] private InputActionReference helpAction;
    [Tooltip("영업 모드 설명이 시작하는 장 (0부터). 영업 모드 플레이 중에 열면 이 장부터")]
    [SerializeField] private int shopFirstPage = 1;
    [Tooltip("룰지 창 전체 (어두운 막 포함). 열려 있을 때만 켠다")]
    [SerializeField] private GameObject window;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button prevButton;
    [SerializeField] private Button nextButton;
    [Tooltip("이전·다음 버튼 위 화살표 그림 (누를 수 없으면 흰색)")]
    [SerializeField] private Image prevIcon;
    [SerializeField] private Image nextIcon;
    [SerializeField] private TMP_Text titleText;
    [Tooltip("지금 장 / 전체 장")]
    [SerializeField] private TMP_Text pageText;
    [Tooltip("항목들이 놓이는 영역 (가운데 기준)")]
    [SerializeField] private RectTransform itemArea;
    [Tooltip("동그라미·화살표를 그리는 겹침 층")]
    [SerializeField] private PixelMarks marks;
    [SerializeField] private ItemSlot[] slots = new ItemSlot[0];
    [Tooltip("오른쪽 인덱스 탭 (#94). RulebookContent의 탭과 같은 순서")]
    [SerializeField] private TabSlot[] tabSlots = new TabSlot[0];
    [Tooltip("지금 장의 탭이 바깥으로 더 나오는 거리 (캔버스 단위, 도트 4의 배수)")]
    [SerializeField] private float activeTabOffset = 16f;
    [Tooltip("제목 리본·차양 이미지. 지금 장의 탭 색 그림으로 바꾼다 (제목 글자색은 그 탭 글자색)")]
    [SerializeField] private Image ribbonImage;
    [SerializeField] private Image awningImage;

    [Header("배치 (캔버스 단위, UI 도트 4의 배수)")]
    [Tooltip("캡처 그림 크기 배율. 1080p 캡처는 도트 하나가 4px이라 0.5면 도트 하나 = 2단위")]
    [SerializeField] private float pictureScale = 0.5f;
    [Tooltip("그림 틀 안쪽 여백")]
    [SerializeField] private float framePadding = 12f;
    [Tooltip("글과 그림 사이")]
    [SerializeField] private float pictureGap = 48f;
    [Tooltip("설명 줄 들여쓰기")]
    [SerializeField] private float bodyIndent = 52f;
    [Tooltip("요약 줄과 설명 사이")]
    [SerializeField] private float headlineGap = 8f;
    [Tooltip("항목 사이 최소·최대 간격")]
    [SerializeField] private Vector2 itemGap = new Vector2(20f, 56f);
    [Tooltip("글자 동그라미가 글자보다 바깥으로 나오는 여백 (가로, 세로)")]
    [SerializeField] private Vector2 linkPadding = new Vector2(16f, 4f);
    [Tooltip("화살표가 휘는 정도 (길이에 대한 비율)")]
    [SerializeField] private float arrowBend = 0.08f;
    [Tooltip("누를 수 있는 화살표 아이콘 색 (아이콘 스프라이트는 흰색)")]
    [SerializeField] private Color iconColor = new Color32(0x3B, 0x30, 0x30, 0xFF);
    [Tooltip("누를 수 없는 화살표 아이콘 색 (ui_button_disabled 위 흰 글자와 같게)")]
    [SerializeField] private Color disabledIconColor = Color.white;

    private int page;
    // 플레이 중에 열면서 일시정지했는지. 그렇다면 닫을 때 이어서 플레이한다.
    private bool pausedByRulebook;
    private float[] tabRestX;
    private readonly List<UnityEngine.Events.UnityAction> tabActions = new List<UnityEngine.Events.UnityAction>();
    private readonly List<Rect> textMarks = new List<Rect>();
    private readonly List<Rect> pictureMarks = new List<Rect>();

    public bool IsOpen => window.activeSelf;
    public int Page => page;
    public int PageCount => content != null ? content.PageCount : 0;

    /// <summary>룰지가 열리거나 닫힐 때 (열렸으면 true).</summary>
    public event Action<bool> OpenChanged;

    private void Awake()
    {
        openButton.onClick.AddListener(Open);
        playButton.onClick.AddListener(Open);
        closeButton.onClick.AddListener(Close);
        prevButton.onClick.AddListener(Prev);
        nextButton.onClick.AddListener(Next);
        tabRestX = new float[tabSlots.Length];
        for (int i = 0; i < tabSlots.Length; i++)
        {
            int tab = i;
            tabRestX[i] = tabSlots[i].rect.anchoredPosition.x;
            UnityEngine.Events.UnityAction action = () => GoToTab(tab);
            tabActions.Add(action);
            tabSlots[i].button.onClick.AddListener(action);
        }
        if (window.activeSelf) window.SetActive(false);
    }

    private void OnDestroy()
    {
        openButton.onClick.RemoveListener(Open);
        playButton.onClick.RemoveListener(Open);
        closeButton.onClick.RemoveListener(Close);
        prevButton.onClick.RemoveListener(Prev);
        nextButton.onClick.RemoveListener(Next);
        for (int i = 0; i < tabActions.Count; i++) tabSlots[i].button.onClick.RemoveListener(tabActions[i]);
    }

    private void OnEnable()
    {
        game.StateChanged += OnStateChanged;
        helpAction.action.performed += OnHelpPerformed;
        helpAction.action.Enable();
        OnStateChanged(game.State);
    }

    private void OnDisable()
    {
        game.StateChanged -= OnStateChanged;
        helpAction.action.performed -= OnHelpPerformed;
        helpAction.action.Disable();
    }

    private void OnHelpPerformed(InputAction.CallbackContext _)
    {
        if (IsOpen) Close();
        else Open();
    }

    private void OnStateChanged(GameManager.GameState state)
    {
        // 도움말 버튼: 일시정지 버튼과 같은 규칙 (판 시작 뒤 게임오버 전까지 보이고, 플레이 중일 때만 누를 수 있다).
        bool showButton = game.HasStarted && state != GameManager.GameState.GameOver && state != GameManager.GameState.Paused;
        if (playButton.gameObject.activeSelf != showButton) playButton.gameObject.SetActive(showButton);
        playButton.interactable = state == GameManager.GameState.Playing;

        // 모드 선택 화면이나 일시정지 중이 아니게 되면(모드 시작·타이틀·다시 시작 등) 닫는다. 다시 열면 첫 장부터.
        bool keep = state == GameManager.GameState.Paused || (state == GameManager.GameState.Ready && !pausedByRulebook);
        if (!keep)
        {
            pausedByRulebook = false;
            Close();
        }
    }

    /// <summary>
    /// 연다. 모드 선택 화면이면 1장부터, 플레이 중이면 일시정지하고 그 모드의 첫 장부터, 일시정지 중이면 패널 위에 그 모드의 첫 장부터.
    /// 판매 중·게임오버·타이틀·화면 전환 중에는 열지 않는다.
    /// </summary>
    public void Open()
    {
        if (IsOpen || PageCount == 0 || flow.IsTransitioning) return;
        var state = game.State;
        int first = game.OrdersEnabled ? Mathf.Clamp(shopFirstPage, 0, PageCount - 1) : 0;
        if (state == GameManager.GameState.Ready) Show(0);
        else if (state == GameManager.GameState.Paused) Show(first);
        else if (state == GameManager.GameState.Playing)
        {
            // 창을 먼저 켜야 일시정지 패널(PauseView)이 뜨지 않고 룰지만 보인다.
            pausedByRulebook = true;
            Show(first);
            if (!flow.Pause())
            {
                pausedByRulebook = false;
                Close();
            }
        }
    }

    /// <summary>닫는다. 플레이 중에 열었던 거라면 이어서 플레이한다.</summary>
    public void Close()
    {
        if (!window.activeSelf) return;
        window.SetActive(false);
        // 이어서 플레이할 때는 먼저 재개해야 일시정지 패널이 잠깐 켜지지 않는다.
        if (pausedByRulebook)
        {
            pausedByRulebook = false;
            flow.Resume();
        }
        OpenChanged?.Invoke(false);
    }

    private void Show(int firstPage)
    {
        window.SetActive(true);
        ShowPage(firstPage);
        OpenChanged?.Invoke(true);
    }

    /// <summary>오른쪽 인덱스 탭을 눌러 그 탭의 첫 장으로 간다.</summary>
    public void GoToTab(int tab)
    {
        if (content == null || tab < 0 || tab >= content.TabCount) return;
        ShowPage(content.GetTab(tab).firstPage);
    }

    public void Prev()
    {
        if (page > 0) ShowPage(page - 1);
    }

    public void Next()
    {
        if (page < PageCount - 1) ShowPage(page + 1);
    }

    private void ShowPage(int index)
    {
        page = Mathf.Clamp(index, 0, PageCount - 1);
        var data = content.GetPage(page);
        titleText.text = data.title;
        pageText.text = $"{page + 1} / {PageCount}";
        SetArrow(prevButton, prevIcon, page > 0);
        SetArrow(nextButton, nextIcon, page < PageCount - 1);
        UpdateTabs();
        Layout(data);
    }

    // 탭 이름을 쓰고, 지금 장이 속한 탭만 바깥으로 내민다. 탭이 모자라거나 남으면 남는 쪽은 숨긴다.
    private void UpdateTabs()
    {
        int active = content.TabOfPage(page);
        for (int i = 0; i < tabSlots.Length; i++)
        {
            bool exists = i < content.TabCount;
            var slot = tabSlots[i];
            if (slot.rect.gameObject.activeSelf != exists) slot.rect.gameObject.SetActive(exists);
            if (!exists) continue;
            slot.label.text = content.GetTab(i).label;
            var pos = slot.rect.anchoredPosition;
            pos.x = tabRestX[i] + (i == active ? activeTabOffset : 0f);
            slot.rect.anchoredPosition = pos;
        }

        if (active < 0 || active >= tabSlots.Length) return;
        var style = tabSlots[active];
        if (ribbonImage != null && style.ribbonSprite != null) ribbonImage.sprite = style.ribbonSprite;
        if (awningImage != null && style.awningSprite != null) awningImage.sprite = style.awningSprite;
        titleText.color = style.label.color;
    }

    private void SetArrow(Button button, Image icon, bool on)
    {
        button.interactable = on;
        icon.color = on ? iconColor : disabledIconColor;
    }

    private static float Snap(float v) => Mathf.Round(v / 4f) * 4f;

    private static float SnapUp(float v) => Mathf.Ceil(v / 4f) * 4f;

    // 항목을 위에서부터 쌓는다: [번호. 요약 / 들여 쓴 설명] + 옆 그림. 글과 그림은 항목 높이 안에서 가운데 맞춤.
    private void Layout(RulebookContent.Page data)
    {
        var area = itemArea.rect;
        float width = area.width;
        int n = Mathf.Min(data.items.Length, slots.Length);
        var heights = new float[n];
        var textHeights = new float[n];
        var frameSizes = new Vector2[n];
        float total = 0f;

        for (int i = 0; i < slots.Length; i++)
        {
            bool active = i < n;
            if (slots[i].root.gameObject.activeSelf != active) slots[i].root.gameObject.SetActive(active);
        }

        for (int i = 0; i < n; i++)
        {
            var item = data.items[i];
            var slot = slots[i];
            bool hasPicture = item.picture != null;
            // 그림은 배율 그대로 (도트가 고르게 보이도록 늘리지 않는다), 틀은 그림 + 안쪽 여백.
            float scale = item.pictureScale > 0f ? item.pictureScale : pictureScale;
            frameSizes[i] = hasPicture
                ? new Vector2(Mathf.Round(item.picture.rect.width * scale), Mathf.Round(item.picture.rect.height * scale))
                    + Vector2.one * framePadding * 2f
                : Vector2.zero;
            float textW = hasPicture ? width - frameSizes[i].x - pictureGap : width;

            slot.headline.text = $"{i + 1}. {item.headline}";
            slot.body.text = item.body;
            float hh = SnapUp(slot.headline.GetPreferredValues(slot.headline.text, textW, 0f).y);
            float bh = string.IsNullOrEmpty(item.body) ? 0f : SnapUp(slot.body.GetPreferredValues(item.body, textW - bodyIndent, 0f).y);
            SetSize(slot.headline.rectTransform, textW, hh);
            SetSize(slot.body.rectTransform, textW - bodyIndent, bh);
            slot.body.gameObject.SetActive(bh > 0f);
            textHeights[i] = hh + (bh > 0f ? headlineGap + bh : 0f);
            heights[i] = Mathf.Max(textHeights[i], frameSizes[i].y);
            total += heights[i];

            slot.frame.gameObject.SetActive(hasPicture);
            if (hasPicture)
            {
                slot.picture.sprite = item.picture;
                SetSize(slot.frame, frameSizes[i].x, frameSizes[i].y);
            }
        }

        // 남는 높이를 항목 사이에 나누되 너무 벌어지면 위아래로 모은다.
        float gap = n > 1 ? Mathf.Clamp((area.height - total) / (n - 1), itemGap.x, itemGap.y) : 0f;
        float used = total + gap * Mathf.Max(0, n - 1);
        float top = Snap(area.yMax - Mathf.Max(0f, (area.height - used) / 2f));
        gap = Snap(gap);

        for (int i = 0; i < n; i++)
        {
            var item = data.items[i];
            var slot = slots[i];
            bool hasPicture = item.picture != null;
            bool left = hasPicture && item.pictureLeft;
            float textX = left ? area.xMin + frameSizes[i].x + pictureGap : area.xMin;
            float textTop = Snap(top - (heights[i] - textHeights[i]) / 2f);
            Place(slot.headline.rectTransform, textX, textTop);
            Place(slot.body.rectTransform, textX + bodyIndent, textTop - slot.headline.rectTransform.rect.height - headlineGap);
            if (hasPicture)
            {
                float frameX = left ? area.xMin : area.xMax - frameSizes[i].x;
                Place(slot.frame, frameX, Snap(top - (heights[i] - frameSizes[i].y) / 2f));
            }
            top -= heights[i] + gap;
        }

        DrawMarks(data, n);
    }

    private static void SetSize(RectTransform rt, float w, float h) => rt.sizeDelta = new Vector2(w, h);

    // 항목 칸들은 itemArea 가운데 기준 좌표. 왼쪽 위 꼭짓점을 (x, y)에 둔다.
    private void Place(RectTransform rt, float x, float y)
    {
        var parent = (RectTransform)rt.parent;
        var local = parent == itemArea ? new Vector2(x, y) : (Vector2)parent.InverseTransformPoint(itemArea.TransformPoint(new Vector3(x, y)));
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = local;
    }

    private void DrawMarks(RulebookContent.Page data, int n)
    {
        marks.Clear();
        for (int i = 0; i < n; i++)
        {
            var item = data.items[i];
            var slot = slots[i];
            textMarks.Clear();
            pictureMarks.Clear();

            if (slot.body.gameObject.activeSelf) CollectLinks(slot.body, textMarks);
            CollectLinks(slot.headline, textMarks);
            if (item.picture != null)
            {
                var pr = slot.picture.rectTransform.rect;
                foreach (var m in item.pictureMarks)
                {
                    var min = pr.min + Vector2.Scale(m.min, pr.size);
                    var max = pr.min + Vector2.Scale(m.max, pr.size);
                    pictureMarks.Add(ToMarks(slot.picture.rectTransform, min, max));
                }
            }
            foreach (var r in textMarks) marks.AddEllipse(r);
            foreach (var r in pictureMarks) marks.AddEllipse(r);

            if (item.arrow && item.picture != null && textMarks.Count > 0)
            {
                var from = textMarks[textMarks.Count - 1];
                var to = pictureMarks.Count > 0 ? pictureMarks[0] : ToMarks(slot.picture.rectTransform, slot.picture.rectTransform.rect.min, slot.picture.rectTransform.rect.max);
                var a = EdgeToward(from, to.center, marks.Dot * 2f);
                var b = EdgeToward(to, from.center, marks.Dot * 2f);
                // 오른쪽으로 가든 왼쪽으로 가든 아래로 살짝 부풀어, 바로 위 글줄을 지나지 않게 한다.
                marks.AddArrow(a, b, b.x >= a.x ? -arrowBend : arrowBend);
            }
        }
    }

    // TMP의 <link> 말마다 그 줄 높이를 두르는 사각형 (PixelMarks 좌표). 줄이 바뀌면 첫 줄 부분만.
    private void CollectLinks(TMP_Text text, List<Rect> into)
    {
        text.ForceMeshUpdate();
        var info = text.textInfo;
        for (int k = 0; k < info.linkCount; k++)
        {
            var link = info.linkInfo[k];
            int first = link.linkTextfirstCharacterIndex;
            if (first >= info.characterCount) continue;
            int line = info.characterInfo[first].lineNumber;
            float xMin = float.MaxValue, xMax = float.MinValue;
            for (int c = first; c < first + link.linkTextLength && c < info.characterCount; c++)
            {
                var ch = info.characterInfo[c];
                if (ch.lineNumber != line) break;
                if (!ch.isVisible) continue;
                xMin = Mathf.Min(xMin, ch.bottomLeft.x);
                xMax = Mathf.Max(xMax, ch.topRight.x);
            }
            if (xMin > xMax) continue;
            var li = info.lineInfo[line];
            // 타원이 사각형 모서리를 깎으므로 가로를 조금 더 벌려 첫·끝 글자를 가리지 않게 한다.
            float widen = (xMax - xMin) * 0.06f;
            var min = new Vector2(xMin - linkPadding.x - widen, li.descender - linkPadding.y);
            var max = new Vector2(xMax + linkPadding.x + widen, li.ascender + linkPadding.y);
            into.Add(ToMarks(text.rectTransform, min, max));
        }
    }

    private Rect ToMarks(Transform from, Vector2 min, Vector2 max)
    {
        Vector2 a = marks.rectTransform.InverseTransformPoint(from.TransformPoint(min));
        Vector2 b = marks.rectTransform.InverseTransformPoint(from.TransformPoint(max));
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    // 타원 r의 테두리에서 target 쪽으로 gap만큼 바깥 점.
    private static Vector2 EdgeToward(Rect r, Vector2 target, float gap)
    {
        var c = r.center;
        var d = target - c;
        if (d.sqrMagnitude < 0.01f) return c;
        float rx = r.width / 2f + gap, ry = r.height / 2f + gap;
        float a = Mathf.Atan2(d.y / ry, d.x / rx);
        return c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
    }
}

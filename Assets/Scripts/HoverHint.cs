using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 버튼 위에 마우스를 올리면 커서 근처에 짧은 힌트창(예: "H키를 눌러 도움말 확인하기")을 띄운다.
/// 힌트창은 커서를 따라다니고, 커서가 버튼을 벗어나거나 버튼을 누르거나 버튼이 꺼지면 사라진다.
/// </summary>
/// <remarks>
/// 힌트창(판 + 글자)은 캔버스에 하나만 두고 여러 버튼이 함께 쓴다. 커서를 가로막지 않게 판·글자는 레이캐스트를 받지 않는다. 판 크기는 글자에 맞추고 UI 도트(4단위) 격자에 맞춘다.
/// 커서 오른쪽 아래에 두되 캔버스 밖으로 나가면 왼쪽·위로 뒤집는다. 누를 수 없는 버튼(interactable 꺼짐)에서는 띄우지 않는다.
/// </remarks>
[RequireComponent(typeof(Selectable))]
public class HoverHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
{
    [Tooltip("힌트창 판 (캔버스 바로 아래, 여러 버튼이 함께 쓴다)")]
    [SerializeField] private RectTransform hint;
    [SerializeField] private TMP_Text label;
    [TextArea]
    [SerializeField] private string text = "H키를 눌러 도움말 확인하기";
    [Tooltip("커서에서 힌트창 모서리까지 (오른쪽, 아래). 커서 그림을 가리지 않게 띄운다")]
    [SerializeField] private Vector2 cursorOffset = new Vector2(16f, 32f);
    [Tooltip("글자 둘레 여백 (가로, 세로)")]
    [SerializeField] private Vector2 padding = new Vector2(24f, 16f);

    private Selectable selectable;
    private bool hovering;

    private void Awake()
    {
        selectable = GetComponent<Selectable>();
        if (hint != null && hint.gameObject.activeSelf) hint.gameObject.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovering = true;
        if (selectable.IsInteractable()) Show();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovering = false;
        Hide();
    }

    public void OnPointerDown(PointerEventData eventData) => Hide();

    private void OnDisable()
    {
        hovering = false;
        Hide();
    }

    private void LateUpdate()
    {
        if (!hovering || hint == null || !hint.gameObject.activeSelf) return;
        // 커서가 머무는 동안 버튼이 꺼지면(판매 시작 등) 함께 숨긴다.
        if (!selectable.IsInteractable()) { Hide(); return; }
        Follow();
    }

    private void Show()
    {
        if (hint == null) return;
        label.text = text;
        var size = label.GetPreferredValues(text, 9999f, 9999f);
        hint.sizeDelta = new Vector2(SnapUp(size.x + padding.x * 2f), SnapUp(size.y + padding.y * 2f));
        hint.gameObject.SetActive(true);
        Follow();
    }

    private void Hide()
    {
        if (hint != null && hint.gameObject.activeSelf) hint.gameObject.SetActive(false);
    }

    // 커서 오른쪽 아래에 두고, 캔버스 밖으로 나가면 반대쪽으로 뒤집는다.
    private void Follow()
    {
        var pointer = Pointer.current;
        if (pointer == null) return;
        var parent = (RectTransform)hint.parent;
        var canvas = hint.GetComponentInParent<Canvas>().rootCanvas;
        var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, pointer.position.ReadValue(), cam, out var local)) return;

        var area = parent.rect;
        var size = hint.sizeDelta;
        bool left = local.x + cursorOffset.x + size.x > area.xMax;
        bool up = local.y - cursorOffset.y - size.y < area.yMin;
        hint.anchorMin = hint.anchorMax = new Vector2(0.5f, 0.5f);
        hint.pivot = new Vector2(left ? 1f : 0f, up ? 0f : 1f);
        var pos = local + new Vector2(left ? -cursorOffset.x : cursorOffset.x, up ? cursorOffset.y : -cursorOffset.y);
        // 뒤집어도 모자라면(커서가 캔버스 가장자리 밖 등) 캔버스 안으로 밀어 넣는다.
        float minX = area.xMin + (left ? size.x : 0f), maxX = area.xMax - (left ? 0f : size.x);
        float minY = area.yMin + (up ? 0f : size.y), maxY = area.yMax - (up ? size.y : 0f);
        pos = new Vector2(Mathf.Clamp(pos.x, minX, maxX), Mathf.Clamp(pos.y, minY, maxY));
        // 판의 도트가 화면 격자에 맞도록 4단위로 맞춘다. 중심 기준이라 캔버스 크기의 절반만큼 어긋나지 않게 모서리 기준으로 계산한다.
        float ox = area.xMin, oy = area.yMin;
        hint.anchoredPosition = new Vector2(Snap(pos.x - ox) + ox, Snap(pos.y - oy) + oy);
    }

    private static float Snap(float v) => Mathf.Round(v / 4f) * 4f;

    private static float SnapUp(float v) => Mathf.Ceil(v / 4f) * 4f;
}

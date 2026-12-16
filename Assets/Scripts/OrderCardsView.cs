using System;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// 손님 주문 카드와 판매 입력. 카드는 Container 왼편에 위에서부터 슬롯 순서대로 세로로 쌓는다.
/// 카드를 누르면 판매를 시작하고(시간 정지), 판 위 조각을 눌러 품목을 고르고, 카드 안 판매 버튼으로 판다.
/// 같은 카드를 다시 누르거나 Esc를 누르면 판매를 취소한다. 손님 주문 규칙이 꺼져 있으면 카드 묶음을 숨긴다.
/// 카드에는 판매하면 받는 보상(별 아이콘 + "매출 +N", 이름은 모드의 점수 이름)을 보여 주고, 카드 높이는 품목 수에 맞춘다.
/// UI 오브젝트는 씬에 미리 만들어 둔다.
/// </summary>
public class OrderCardsView : MonoBehaviour
{
    [Serializable]
    public class Card
    {
        public GameObject root;
        [Tooltip("카드를 누르면 판매 시작·취소")]
        public Button button;
        [Tooltip("카드 배경. 판매 중인 카드는 sellingCardColor로 칠한다")]
        public Image background;
        [Tooltip("품목 목록 (리치 텍스트, 한 줄에 하나)")]
        public TMP_Text items;
        [Tooltip("남은 시간 (초)")]
        public TMP_Text time;
        [Tooltip("Filled·Horizontal 이미지. fillAmount = 남은 시간 / 제한 시간")]
        public Image timeFill;
        [Tooltip("판매 버튼. 판매 중인 카드에만 보이고, 품목을 모두 고르면 누를 수 있다")]
        public Button sellButton;
        public TMP_Text sellLabel;
        [Tooltip("보상 점수 글자 (\"보상 N점\"). 앞에 별 아이콘을 따로 둔다")]
        public TMP_Text reward;
    }

    [SerializeField] private GameManager game;
    [SerializeField] private Camera worldCamera;
    [Tooltip("카드를 붙일 Container의 왼쪽 벽")]
    [SerializeField] private Renderer containerLeftWall;
    [Tooltip("카드 묶음. 피벗이 오른쪽 위이고, 위치는 매 프레임 벽 왼쪽·경계선 높이에 맞춘다")]
    [SerializeField] private RectTransform panel;
    [Tooltip("위에서부터 슬롯 0, 1, 2 ...")]
    [SerializeField] private Card[] cards;

    [Header("판매할 조각 고르기 입력 (드롭과 같은 포인터·클릭)")]
    [SerializeField] private InputActionReference pointAction;
    [SerializeField] private InputActionReference clickAction;

    [Header("배치")]
    [Tooltip("벽 왼쪽 면에서 카드 오른쪽 끝까지의 월드 거리")]
    [SerializeField] private float wallGap = 0.25f;
    [Tooltip("경계선 높이에서 카드 위쪽 끝까지 올리는 월드 높이")]
    [SerializeField] private float topOffset = 0f;
    [Tooltip("품목 줄을 뺀 카드 높이 (위 시간 줄, 아래 보상 줄, 여백). 카드 높이 = 이 값 + 품목 수 × itemLineHeight")]
    [SerializeField] private float cardFixedHeight = 180f;
    [Tooltip("품목 한 줄의 높이 (캔버스 단위)")]
    [SerializeField] private float itemLineHeight = 36f;

    [Header("글자")]
    [Tooltip("보상 점수 글자. {0}은 점수, {1}은 모드의 점수 이름 (영업 \"매출\")")]
    [SerializeField] private string rewardFormat = "{1} +{0}";

    [Header("색")]
    [SerializeField] private Color cardColor = new Color(0f, 0f, 0f, 0.45f);
    [SerializeField] private Color sellingCardColor = new Color(0.35f, 0.25f, 0.05f, 0.85f);
    [SerializeField] private Color pendingItemColor = Color.white;
    [SerializeField] private Color pickedItemColor = new Color(1f, 0.85f, 0.35f, 1f);
    [Tooltip("남은 시간이 이 초 이하면 시간 글자·게이지를 urgentColor로")]
    [SerializeField] private float urgentSeconds = 10f;
    [SerializeField] private Color timeColor = new Color(0.45f, 0.8f, 0.45f, 1f);
    [SerializeField] private Color urgentColor = new Color(0.95f, 0.35f, 0.3f, 1f);

    // 입력 에셋을 건드리지 않고 판매 취소 키만 코드로 둔다.
    private readonly InputAction cancelAction = new InputAction("CancelSelling", InputActionType.Button, "<Keyboard>/escape");

    private void Awake()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            int slot = i;
            cards[i].button.onClick.AddListener(() => OnCardClicked(slot));
            cards[i].sellButton.onClick.AddListener(() => game.Sell());
        }
    }

    private void OnEnable()
    {
        game.OrdersChanged += Refresh;
        game.SellingChanged += Refresh;
        game.Restarted += Refresh;
        pointAction.action.Enable();
        clickAction.action.Enable();
        clickAction.action.performed += OnClickPerformed;
        cancelAction.performed += OnCancelPerformed;
        cancelAction.Enable();
        Refresh();
    }

    private void OnDisable()
    {
        game.OrdersChanged -= Refresh;
        game.SellingChanged -= Refresh;
        game.Restarted -= Refresh;
        clickAction.action.performed -= OnClickPerformed;
        cancelAction.performed -= OnCancelPerformed;
        cancelAction.Disable();
    }

    private void OnDestroy() => cancelAction.Dispose();

    private void OnCardClicked(int slot)
    {
        if (game.IsSelling && game.SellingSlot == slot) game.CancelSelling();
        else game.BeginSelling(slot);
    }

    private void OnCancelPerformed(InputAction.CallbackContext _) => game.CancelSelling();

    private void OnClickPerformed(InputAction.CallbackContext _)
    {
        if (!game.IsSelling) return;
        Vector2 screen = pointAction.action.ReadValue<Vector2>();
        if (UiPointer.IsOverUi(screen)) return;
        SelectPieceAt(screen);
    }

    /// <summary>판매 중일 때 화면 위치의 조각을 고르거나 해제한다. 바뀌었으면 true.</summary>
    public bool SelectPieceAt(Vector2 screenPosition)
    {
        Vector2 world = worldCamera.ScreenToWorldPoint(screenPosition);
        var hit = Physics2D.OverlapPoint(world);
        return hit != null && hit.TryGetComponent(out Piece piece) && game.ToggleSelect(piece);
    }

    private void LateUpdate()
    {
        if (!game.OrdersEnabled) return;

        // 화면 비율이 바뀌어도 카드가 Container 왼쪽, 경계선 높이에 붙어 있게 한다.
        Bounds wall = containerLeftWall.bounds;
        var anchor = new Vector3(wall.min.x - wallGap, game.DeadLine.position.y + topOffset, 0f);
        panel.position = worldCamera.WorldToScreenPoint(anchor);

        var orders = game.Orders;
        for (int i = 0; i < cards.Length && i < orders.Count; i++)
        {
            var order = orders[i];
            bool urgent = order.Remaining <= urgentSeconds;
            cards[i].time.text = $"{Mathf.CeilToInt(order.Remaining)}초";
            cards[i].time.color = urgent ? urgentColor : timeColor;
            cards[i].timeFill.fillAmount = order.RemainingRatio;
            cards[i].timeFill.color = urgent ? urgentColor : timeColor;
        }
    }

    // 품목·판매 상태는 주문이나 선택이 바뀔 때만 다시 그린다 (남은 시간은 LateUpdate).
    private void Refresh()
    {
        bool on = game.OrdersEnabled;
        if (panel.gameObject.activeSelf != on) panel.gameObject.SetActive(on);
        if (!on) return;

        var orders = game.Orders;
        string pending = ColorUtility.ToHtmlStringRGBA(pendingItemColor);
        string picked = ColorUtility.ToHtmlStringRGBA(pickedItemColor);
        for (int i = 0; i < cards.Length; i++)
        {
            var card = cards[i];
            bool visible = i < orders.Count;
            if (card.root.activeSelf != visible) card.root.SetActive(visible);
            if (!visible) continue;

            var order = orders[i];
            bool selling = game.IsSelling && game.SellingSlot == i;
            card.background.color = selling ? sellingCardColor : cardColor;

            var text = new System.Text.StringBuilder();
            for (int n = 0; n < order.ItemCount; n++)
            {
                if (n > 0) text.Append('\n');
                int tier = order.TierAt(n);
                string itemName = game.Config.Get(tier).name;
                text.Append(selling && IsPicked(tier)
                    ? $"<color=#{picked}>v {itemName}</color>"
                    : $"<color=#{pending}>- {itemName}</color>");
            }
            card.items.text = text.ToString();
            if (card.reward != null) card.reward.text = string.Format(rewardFormat, game.OrderBonusOf(order), game.ScoreName);

            // 품목 수에 맞춰 카드 높이를 바꾼다 (세로 레이아웃 그룹이 위에서부터 다시 쌓는다).
            var rootRt = (RectTransform)card.root.transform;
            float height = cardFixedHeight + itemLineHeight * order.ItemCount;
            if (!Mathf.Approximately(rootRt.sizeDelta.y, height)) rootRt.sizeDelta = new Vector2(rootRt.sizeDelta.x, height);

            if (card.sellButton.gameObject.activeSelf != selling) card.sellButton.gameObject.SetActive(selling);
            if (selling)
            {
                card.sellButton.interactable = game.CanSell;
                card.sellLabel.text = "판매";
            }
        }
    }

    private bool IsPicked(int tier)
    {
        foreach (var piece in game.SelectedPieces) if (piece.Tier == tier) return true;
        return false;
    }
}

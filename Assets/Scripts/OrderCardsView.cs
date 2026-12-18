using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 손님 주문 카드와 판매 입력. 카드는 Container 왼편에 위에서부터 슬롯 순서대로 세로로 쌓는다.
/// 카드를 누르면 판매를 시작하고(시간 정지), 판 위 조각을 눌러 품목을 고르고, 카드 안 판매 버튼으로 판다.
/// 같은 카드를 다시 누르거나 Esc를 누르면 판매를 취소한다. 손님 주문 규칙이 꺼져 있으면 카드 묶음을 숨긴다.
/// 품목은 글자 대신 조각 그림을 가로로 늘어놓고(판매 중 고른 품목에는 체크 배지), 아래 줄에 판매하면 받는 보상
/// (별 아이콘 + "매출 +N", 이름은 모드의 점수 이름)을 보여 준다.
/// 주문이 끝나면(판매·시간 초과) 그 카드는 제자리에서 사라지고, 아래 카드들이 위로 올라가 빈자리를 메우고,
/// 새 주문은 맨 아래 카드에 "new!" 글자와 함께 나타난다.
/// 판매하면 먼저 팔린 조각이 판에서 떠올라 카드의 자기 품목 그림으로 날아가 담기고, 다 담기면 카드가 왼쪽으로
/// 빠져나가며(손님이 받아 감) 보상 글자가 떠오른다. 그동안 아래 카드는 기다렸다가 그다음에 올라온다.
/// UI 오브젝트는 씬에 미리 만들어 둔다. 카드의 CanvasGroup과 new! 그림자는 Edit Mode의 "카드 연출 부품 다시 만들기"로 만든다 (#84).
/// 실행 중에 만드는 것은 판매 순간의 일회성 연출(사라지는 카드 복제, 날아가는 조각, 보상 글자)뿐이다.
/// </summary>
/// <remarks>
/// 연출은 보이는 것만 바꾼다. 주문 목록(데이터)은 GameManager가 바꾸는 즉시 카드 i = 주문 i로 다시 그리고,
/// 카드 위치만 예전 자리에서 제자리로 옮겨 간다. 그래서 연출 중에 카드를 눌러도 보이는 주문이 열린다.
/// 사라지는 주문은 카드를 복제한 그림(클릭 안 받음)으로 보여 주고 없앤다.
/// 판매한 조각은 GameManager가 바로 판에서 없애고(점수도 바로), 여기서는 같은 그림의 UI 복사본만 날린다.
/// 직전에 그린 주문 목록과 비교해 빠진 주문·새 주문을 찾는다. 모두 새 주문이면(시작·다시 시작) 연출 없이 그린다.
/// 연출 시간은 일시정지하면 함께 멈춘다 (판매 중 시간 정지와는 상관없이 흐른다).
/// 카드 자리는 처음 한 번 VerticalLayoutGroup으로 잡아 두고, 그다음은 레이아웃을 끄고 이 뷰가 위치를 정한다.
/// </remarks>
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
        [Tooltip("품목 그림 칸 (왼쪽부터). 주문 품목 수만큼 켜고 조각 스프라이트를 넣는다")]
        public Image[] itemIcons;
        [Tooltip("품목 칸마다 체크 배지. 판매 중 그 품목을 골랐을 때만 켠다")]
        public GameObject[] itemChecks;
        [Tooltip("남은 시간 (초)")]
        public TMP_Text time;
        [Tooltip("Filled·Horizontal 이미지. fillAmount = 남은 시간 / 제한 시간")]
        public Image timeFill;
        [Tooltip("판매 버튼. 판매 중인 카드에만 보이고, 품목을 모두 고르면 누를 수 있다")]
        public Button sellButton;
        public TMP_Text sellLabel;
        [Tooltip("보상 점수 글자 (\"보상 N점\"). 앞에 별 아이콘을 따로 둔다")]
        public TMP_Text reward;
        [Tooltip("새 주문이 나타날 때 잠깐 떴다 사라지는 \"new!\" 글자. 평소에는 꺼 둔다")]
        public TMP_Text newBadge;
        [Tooltip("new! 글자 바로 뒤에 깔리는 그림자 글자. \"카드 연출 부품 다시 만들기\"로 만든다")]
        public TMP_Text newBadgeShadow;
        [Tooltip("카드 전체 투명도·클릭 (연출용). \"카드 연출 부품 다시 만들기\"로 붙인다")]
        public CanvasGroup group;
    }

    // 카드 한 장의 연출 상태.
    private class CardMotion
    {
        public CanvasGroup group;
        public Color badgeColor;
        public bool sliding;
        public Vector2 slideFrom;  // 제자리 기준 시작 위치
        public float slideTime;
        public bool appearing;
        public float appearTime;   // 음수면 아직 기다리는 중 (숨김)
        public bool badge;
        public float badgeTime;    // 음수면 아직 기다리는 중
        public TMP_Text badgeShadow;
    }

    private class Ghost
    {
        public RectTransform rect;
        public CanvasGroup group;
        public float startAlpha;
        public float startScale;
        public float time;         // 음수면 조각이 다 담기기를 기다리는 중 (제자리에 그대로)
        public bool handover;      // 판매한 카드: 줄어드는 대신 왼쪽으로 빠져나가고 보상 글자를 띄운다
        public int bonus;
        public Vector2 home;
    }

    // 손님에게 나가는 조각 하나 (UI 복사본). 위치는 panel 로컬 좌표.
    private class Flight
    {
        public RectTransform rect;
        public Vector2 from, to;
        public Vector2 fromSize, toSize;
        public float fromAngle;
        public float time;         // 음수면 출발을 기다리는 중
    }

    private class Popup
    {
        public RectTransform rect;
        public CanvasGroup group;
        public Vector2 from;
        public float time;
    }

    private const string ShadowSuffix = " (그림자)";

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
    [Tooltip("품목 그림 크기: 조각 스프라이트 도트 하나를 몇 캔버스 단위로 그릴지 (2면 1080p에서 도트 = 2px로 고르게)")]
    [SerializeField, Min(0.5f)] private float iconUnitsPerDot = 2f;

    [Header("글자")]
    [Tooltip("보상 점수 글자. {0}은 점수, {1}은 모드의 점수 이름 (영업 \"매출\")")]
    [SerializeField] private string rewardFormat = "{1} +{0}";

    [Header("색")]
    [SerializeField] private Color cardColor = new Color(0f, 0f, 0f, 0.45f);
    [SerializeField] private Color sellingCardColor = new Color(0.35f, 0.25f, 0.05f, 0.85f);
    [Tooltip("남은 시간이 이 초 이하면 시간 글자·게이지를 urgentColor로")]
    [SerializeField] private float urgentSeconds = 10f;
    [SerializeField] private Color timeColor = new Color(0.45f, 0.8f, 0.45f, 1f);
    [SerializeField] private Color urgentColor = new Color(0.95f, 0.35f, 0.3f, 1f);

    [Header("주문 교체 연출 (초)")]
    [Tooltip("끝난 주문 카드가 제자리에서 줄어들며 사라지는 시간")]
    [SerializeField, Min(0.01f)] private float removeDuration = 0.25f;
    [Tooltip("남은 카드가 빈자리로 올라가는 시간")]
    [SerializeField, Min(0.01f)] private float slideDuration = 0.3f;
    [Tooltip("새 주문 카드가 맨 아래에 나타나는 시간")]
    [SerializeField, Min(0.01f)] private float appearDuration = 0.25f;
    [Tooltip("\"new!\" 글자가 떠 있는 전체 시간 (튀어나옴 → 머묾 → 사라짐)")]
    [SerializeField, Min(0.1f)] private float badgeDuration = 1.4f;
    [Tooltip("새 주문 카드가 나타나기 전에 기다리는 시간 (사라짐·올라감을 먼저 보이게)")]
    [SerializeField, Min(0f)] private float appearDelay = 0.2f;

    [Header("주문 완료 연출: 조각이 손님에게 나감 (초·캔버스 단위)")]
    [Tooltip("팔린 조각이 판 위에서 살짝 커지며 떠오르는 시간")]
    [SerializeField, Min(0.01f)] private float liftDuration = 0.1f;
    [Tooltip("떠오른 조각이 카드의 품목 그림까지 날아가는 시간")]
    [SerializeField, Min(0.01f)] private float flyDuration = 0.45f;
    [Tooltip("조각이 여러 개면 이만큼 차례로 출발한다")]
    [SerializeField, Min(0f)] private float flyStagger = 0.06f;
    [Tooltip("날아가는 곡선이 위로 부푸는 높이")]
    [SerializeField] private float flyArc = 140f;
    [Tooltip("다 담긴 카드가 왼쪽으로 빠져나가는 시간 (손님이 받아 감)")]
    [SerializeField, Min(0.01f)] private float handoverDuration = 0.3f;
    [Tooltip("보상 글자가 떠올랐다 사라지는 시간")]
    [SerializeField, Min(0.1f)] private float rewardPopupDuration = 0.9f;
    [Tooltip("보상 글자가 떠오르는 높이")]
    [SerializeField] private float rewardPopupRise = 70f;
    [Tooltip("보상 글자 크기 배율 (카드 안 보상 글자 기준)")]
    [SerializeField, Min(0.5f)] private float rewardPopupScale = 1.4f;
    [Tooltip("보상 글자 색 (별·코인 색). 굵게, 그림자를 깔아 카드 위를 지나가도 읽힌다")]
    [SerializeField] private Color rewardPopupColor = new Color32(0xF0, 0xB2, 0x3A, 0xFF);

    [Header("글자 그림자 (new!, 보상 글자)")]
    [Tooltip("글자 아래에 깔리는 같은 글자의 색")]
    [SerializeField] private Color textShadowColor = new Color32(0x3B, 0x30, 0x30, 0xFF);
    [Tooltip("그림자를 글자에서 옮기는 거리 (캔버스 단위, UI 도트 하나 = 4)")]
    [SerializeField] private Vector2 textShadowOffset = new Vector2(4f, -4f);

    /// <summary>판매한 조각이 카드에 다 담기고 카드가 빠져나가기 시작할 때 (손님이 받아 감). 판매음이 여기에 맞춘다.</summary>
    public event Action OrderHandedOver;

    // 입력 에셋을 건드리지 않고 판매 취소 키만 코드로 둔다.
    private readonly InputAction cancelAction = new InputAction("CancelSelling", InputActionType.Button, "<Keyboard>/escape");

    // 연출 상태. 플레이 중 스크립트가 다시 컴파일되면 직렬화되지 않는 필드(CardMotion·Ghost 목록 등)는 비고
    // Awake는 다시 불리지 않으므로, OnEnable에서 비어 있으면 다시 만든다 (EnsureMotionState). slotPositions는 살아남는다.
    // 직전에 카드 i에 그린 주문 (연출할 때 빠진 주문·새 주문을 찾는 기준).
    private List<CustomerOrder> shownOrders = new List<CustomerOrder>();
    private List<Ghost> ghosts = new List<Ghost>();
    private List<Flight> flights = new List<Flight>();
    private List<Popup> popups = new List<Popup>();
    private CardMotion[] motions;
    private Vector2[] slotPositions;
    private Canvas canvas;

    // 방금 판매한 슬롯과 조각이 다 담길 때까지 걸리는 시간. 바로 이어지는 주문 목록 변경(PlanMotion)이 쓰고 비운다.
    private int pendingSlot = -1;
    private float pendingHold;
    private int pendingBonus;

    private void Awake()
    {
        EnsureMotionState();

        for (int i = 0; i < cards.Length; i++)
        {
            int slot = i;
            cards[i].button.onClick.AddListener(() => OnCardClicked(slot));
            cards[i].sellButton.onClick.AddListener(() => game.Sell());
        }
    }

    private void OnEnable()
    {
        EnsureMotionState();
        game.OrdersChanged += Refresh;
        game.SellingChanged += Refresh;
        game.Restarted += Refresh;
        game.PiecesSold += OnPiecesSold;
        game.OrderCompleted += OnOrderCompleted;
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
        game.PiecesSold -= OnPiecesSold;
        game.OrderCompleted -= OnOrderCompleted;
        clickAction.action.performed -= OnClickPerformed;
        cancelAction.performed -= OnCancelPerformed;
        cancelAction.Disable();
        // 다시 켜질 때는 연출 없이 그린다.
        StopMotion();
        shownOrders.Clear();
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

        // 판매 중(Time.timeScale = 0)에도 연출은 이어 가고, 일시정지 때만 멈춘다.
        Animate(game.IsPaused ? 0f : Time.unscaledDeltaTime);
    }

    // 품목·판매 상태는 주문이나 선택이 바뀔 때만 다시 그린다 (남은 시간은 LateUpdate).
    private void Refresh()
    {
        bool on = game.OrdersEnabled;
        if (panel.gameObject.activeSelf != on) panel.gameObject.SetActive(on);
        if (!on)
        {
            StopMotion();
            shownOrders.Clear();
            return;
        }

        var orders = game.Orders;
        // 새로 보이는 카드는 바로 켜고, 빠지는 카드(주문이 줄어든 끝자리)는 사라지는 복제 카드를 만든 뒤에 끈다 (쿨타임 동안 주문 수가 줄어 있다).
        for (int i = 0; i < cards.Length; i++)
            if (i < orders.Count && !cards[i].root.activeSelf) cards[i].root.SetActive(true);

        // 다시 그리기 전에 연출을 정한다 (사라지는 카드는 지금 그려진 모습을 복제한다).
        CaptureSlotPositions();
        PlanMotion(orders);
        pendingSlot = -1;
        for (int i = orders.Count; i < cards.Length; i++)
            if (cards[i].root.activeSelf) cards[i].root.SetActive(false);

        shownOrders.Clear();
        for (int i = 0; i < cards.Length; i++)
        {
            var card = cards[i];
            if (i >= orders.Count) continue;

            var order = orders[i];
            shownOrders.Add(order);
            bool selling = game.IsSelling && game.SellingSlot == i;
            card.background.color = selling ? sellingCardColor : cardColor;

            for (int n = 0; n < card.itemIcons.Length; n++)
            {
                var icon = card.itemIcons[n];
                bool has = n < order.ItemCount;
                if (icon.gameObject.activeSelf != has) icon.gameObject.SetActive(has);
                bool picked = false;
                if (has)
                {
                    int tier = order.TierAt(n);
                    var sprite = game.Config.Get(tier).sprite;
                    if (icon.sprite != sprite)
                    {
                        icon.sprite = sprite;
                        // 조각 크기 그대로 정수배로 그린다 (큰 품목이 더 크게 보인다).
                        icon.rectTransform.sizeDelta = sprite.rect.size * iconUnitsPerDot;
                    }
                    picked = selling && IsPicked(tier);
                }
                if (n < card.itemChecks.Length && card.itemChecks[n].activeSelf != picked) card.itemChecks[n].SetActive(picked);
            }
            if (card.reward != null) card.reward.text = string.Format(rewardFormat, game.OrderBonusOf(order), game.ScoreName);

            if (card.sellButton.gameObject.activeSelf != selling) card.sellButton.gameObject.SetActive(selling);
            if (selling)
            {
                card.sellButton.interactable = game.CanSell;
                card.sellLabel.text = "판매";
            }
        }
    }

    // ---- 주문 교체 연출 ----

    // 카드마다 연출 상태를 만든다 (처음, 그리고 플레이 중 재컴파일로 비었을 때).
    private void EnsureMotionState()
    {
        shownOrders ??= new List<CustomerOrder>();
        ghosts ??= new List<Ghost>();
        flights ??= new List<Flight>();
        popups ??= new List<Popup>();
        if (canvas == null) canvas = panel.GetComponentInParent<Canvas>();
        if (motions != null && motions.Length == cards.Length && Array.TrueForAll(motions, m => m != null)) return;

        motions = new CardMotion[cards.Length];
        for (int i = 0; i < cards.Length; i++)
        {
            var card = cards[i];
            if (card.group == null)
                Debug.LogError($"OrderCardsView: 카드 {i}의 CanvasGroup이 비어 있음. \"카드 연출 부품 다시 만들기\"를 실행할 것", this);
            motions[i] = new CardMotion { group = card.group, badgeShadow = card.newBadgeShadow };
            var badge = card.newBadge;
            if (badge != null)
            {
                // new!는 연출 중 흐려질 수 있으므로 원래 색은 불투명으로 잡는다.
                var color = badge.color;
                color.a = 1f;
                motions[i].badgeColor = color;
                badge.gameObject.SetActive(false);
                if (card.newBadgeShadow != null) card.newBadgeShadow.gameObject.SetActive(false);
            }
        }
    }

    // 카드 자리를 레이아웃으로 한 번 잡아 두고 레이아웃을 끈다 (그다음은 Animate가 위치를 정한다).
    // 패널이 화면에 없으면(부모 캔버스가 꺼져 있으면) 레이아웃이 자리를 못 잡으므로 다음에 다시 시도한다.
    private void CaptureSlotPositions()
    {
        if (slotPositions != null || !panel.gameObject.activeInHierarchy) return;

        LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        slotPositions = new Vector2[cards.Length];
        for (int i = 0; i < cards.Length; i++) slotPositions[i] = CardRect(i).anchoredPosition;
        var layout = panel.GetComponent<LayoutGroup>();
        if (layout != null) layout.enabled = false;
    }

    // 직전에 그린 주문과 지금 주문을 비교해 카드마다 연출을 정한다. 카드 내용은 아직 예전 그대로다.
    private void PlanMotion(IReadOnlyList<CustomerOrder> orders)
    {
        if (slotPositions == null) return;

        bool anyKept = false;
        foreach (var order in orders) if (shownOrders.Contains(order)) { anyKept = true; break; }
        // 모든 주문을 처리해 비어 있다가 쿨타임이 끝나 첫 주문이 뜨는 경우는 연출 없이 제자리가 아니라 새 주문 등장 연출을 한다.
        bool arrivalToEmpty = shownOrders.Count == 0 && orders.Count > 0 && game.Rules != null && orders.Count < Mathf.Max(1, game.Rules.OrderSlotCount);
        if (!anyKept && !arrivalToEmpty)
        {
            // 처음 그리거나 다시 시작: 연출 없이 제자리.
            StopMotion();
            return;
        }

        bool changed = orders.Count != shownOrders.Count; // 끝자리 주문이 빠지거나 쿨타임 뒤 붙으면 앞쪽 카드는 그대로여도 연출이 필요하다
        for (int i = 0; i < orders.Count && i < cards.Length && !changed; i++)
            if (i >= shownOrders.Count || shownOrders[i] != orders[i]) { changed = true; break; }
        if (!changed) return; // 판매 선택만 바뀜

        // 카드 i의 주문이 다른 카드로 옮겨 가므로, 바꾸기 전 모습을 먼저 적어 둔다.
        int shownCount = Mathf.Min(shownOrders.Count, cards.Length);
        var offsets = new Vector2[shownCount];
        var before = new CardMotion[shownCount];
        for (int j = 0; j < shownCount; j++)
        {
            offsets[j] = SlideOffset(motions[j]);
            var m = motions[j];
            before[j] = new CardMotion
            {
                appearing = m.appearing, appearTime = m.appearTime,
                badge = m.badge, badgeTime = m.badgeTime,
            };
        }

        // 방금 판매했으면 조각이 다 담길 때까지 다른 카드는 제자리에서 기다린다.
        bool handover = pendingSlot >= 0 && pendingSlot < shownCount && !Contains(orders, shownOrders[pendingSlot]);
        float hold = handover ? pendingHold : 0f;

        // 빠진 주문: 그 자리에서 줄어들며 사라지는 복제 카드 (판매한 카드는 기다렸다가 왼쪽으로 빠져나감).
        for (int j = 0; j < shownCount; j++)
            if (!Contains(orders, shownOrders[j])) SpawnGhost(j, offsets[j], handover && j == pendingSlot ? hold : -1f);

        for (int i = 0; i < orders.Count && i < cards.Length; i++)
        {
            var m = motions[i];
            int j = shownOrders.IndexOf(orders[i]);
            if (j == i) continue;

            if (j >= 0 && j < shownCount)
            {
                // 남은 주문: 예전 자리(보이던 위치)에서 이 자리로 올라온다. 진행 중이던 등장·new!도 함께 옮긴다.
                m.sliding = true;
                m.slideTime = -hold;
                m.slideFrom = slotPositions[j] + offsets[j] - slotPositions[i];
                m.appearing = before[j].appearing;
                m.appearTime = before[j].appearTime;
                m.badge = before[j].badge;
                m.badgeTime = before[j].badgeTime;
            }
            else
            {
                // 새 주문: 사라짐·올라감이 조금 보인 뒤 제자리에 나타나고 new!가 뜬다.
                m.sliding = false;
                m.appearing = true;
                m.appearTime = -appearDelay - hold;
                m.badge = cards[i].newBadge != null;
                m.badgeTime = -appearDelay - hold;
            }
        }

        Animate(0f);
    }

    private static bool Contains(IReadOnlyList<CustomerOrder> orders, CustomerOrder order)
    {
        for (int i = 0; i < orders.Count; i++) if (orders[i] == order) return true;
        return false;
    }

    // handoverHold >= 0이면 판매한 카드: 그만큼 제자리에서 기다렸다가 왼쪽으로 빠져나간다.
    private void SpawnGhost(int slot, Vector2 offset, float handoverHold)
    {
        var source = cards[slot].root;
        var copy = Instantiate(source, panel);
        copy.name = source.name + " (사라짐)";
        var rect = (RectTransform)copy.transform;
        rect.anchoredPosition = slotPositions[slot] + offset;
        rect.localScale = source.transform.localScale;
        // 올라오는 카드가 위에 그려지게 맨 뒤로.
        rect.SetAsFirstSibling();
        var group = copy.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        var ghost = new Ghost { rect = rect, group = group, startAlpha = group.alpha, startScale = rect.localScale.x, home = rect.anchoredPosition };
        if (handoverHold >= 0f)
        {
            ghost.handover = true;
            ghost.time = -handoverHold;
            ghost.bonus = pendingBonus;
            // 이미 눌린 판매 버튼은 지운다 (고른 품목 체크는 그대로).
            var sell = copy.transform.Find(PathFrom(source.transform, cards[slot].sellButton.transform));
            if (sell != null) sell.gameObject.SetActive(false);
        }
        ghosts.Add(ghost);
    }

    private static string PathFrom(Transform root, Transform t)
    {
        string path = t.name;
        for (var p = t.parent; p != null && p != root; p = p.parent) path = p.name + "/" + path;
        return path;
    }

    // ---- 주문 완료 연출: 조각이 손님에게 나감 ----

    // 판매하는 순간 (조각이 판에서 없어지기 직전, 카드는 아직 판매한 주문을 그리고 있다).
    private void OnPiecesSold(int slot, IReadOnlyList<Piece> sold)
    {
        if (slotPositions == null || slot < 0 || slot >= cards.Length || slot >= shownOrders.Count || !panel.gameObject.activeInHierarchy) return;

        var order = shownOrders[slot];
        var card = cards[slot];
        Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        int count = 0;
        foreach (var piece in sold)
        {
            if (piece == null) continue;
            var renderer = piece.GetComponentInChildren<SpriteRenderer>();
            if (renderer == null || renderer.sprite == null) continue;

            int n = -1;
            for (int k = 0; k < order.ItemCount; k++) if (order.TierAt(k) == piece.Tier) { n = k; break; }
            if (n < 0 || n >= card.itemIcons.Length) continue;
            var icon = card.itemIcons[n].rectTransform;

            // 조각 그림의 월드 크기를 panel 단위로 (가로 두 점을 화면으로 옮겨 잰다).
            Vector3 center = renderer.bounds.center;
            Vector2 worldSize = renderer.sprite.bounds.size * (Vector2)renderer.transform.lossyScale;
            Vector2 a = ToPanel(center - Vector3.right * worldSize.x * 0.5f, uiCamera);
            Vector2 b = ToPanel(center + Vector3.right * worldSize.x * 0.5f, uiCamera);
            float width = Mathf.Abs(b.x - a.x);
            var size = new Vector2(width, width * worldSize.y / Mathf.Max(0.0001f, worldSize.x));

            var go = new GameObject($"{piece.name} (손님에게)", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(panel, false);
            rect.SetAsLastSibling();
            var image = go.GetComponent<Image>();
            image.sprite = renderer.sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;

            var flight = new Flight
            {
                rect = rect,
                from = ToPanel(center, uiCamera),
                to = panel.InverseTransformPoint(icon.TransformPoint(icon.rect.center)),
                fromSize = size,
                toSize = icon.rect.size,
                fromAngle = Mathf.DeltaAngle(0f, piece.transform.eulerAngles.z),
                time = -flyStagger * count,
            };
            flights.Add(flight);
            PlaceFlight(flight);
            count++;
        }

        if (count == 0) return;
        pendingSlot = slot;
        pendingHold = liftDuration + flyDuration + flyStagger * (count - 1);
    }

    private void OnOrderCompleted(int slot, CustomerOrder order, int bonus) => pendingBonus = bonus;

    private Vector2 ToPanel(Vector3 world, Camera uiCamera)
    {
        Vector2 screen = worldCamera.WorldToScreenPoint(world);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(panel, screen, uiCamera, out var local);
        return local;
    }

    // 떠오름(조금 커지며 위로) → 곡선을 그리며 품목 그림으로 날아가며 줄어듦. 끝나면 true.
    private bool PlaceFlight(Flight f)
    {
        var lifted = f.from + Vector2.up * 12f;
        Vector2 pos;
        Vector2 size;
        float angle;
        if (f.time < liftDuration)
        {
            float k = EaseOutCubic(Mathf.Clamp01(f.time / liftDuration));
            pos = Vector2.Lerp(f.from, lifted, k);
            size = f.fromSize * Mathf.Lerp(1f, 1.15f, k);
            angle = f.fromAngle;
        }
        else
        {
            float u = Mathf.Clamp01((f.time - liftDuration) / flyDuration);
            // 빠르게 튀어 나가 카드에 닿을 때 느려진다.
            float k = EaseOutCubic(u);
            var control = (lifted + f.to) * 0.5f + Vector2.up * flyArc;
            pos = (1f - k) * (1f - k) * lifted + 2f * (1f - k) * k * control + k * k * f.to;
            size = Vector2.Lerp(f.fromSize * 1.15f, f.toSize, k);
            angle = Mathf.Lerp(f.fromAngle, 0f, k);
            if (u >= 1f) return true;
        }
        f.rect.localPosition = pos;
        f.rect.sizeDelta = size;
        f.rect.localEulerAngles = new Vector3(0f, 0f, angle);
        return false;
    }

    // 손님이 받아 갈 때 카드 자리에서 떠오르는 보상 ("매출 +N"). 굵은 글자 + 그림자라 카드 위를 지나가도 읽힌다.
    private void SpawnRewardPopup(Ghost ghost)
    {
        var source = cards[0].reward;
        if (source == null) return;

        var go = new GameObject("보상 글자 (판매)", typeof(RectTransform), typeof(CanvasGroup));
        var rect = (RectTransform)go.transform;
        rect.SetParent(panel, false);
        rect.SetAsLastSibling();
        var group = go.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        var text = Instantiate(source, rect);
        text.name = "Text";
        text.raycastTarget = false;
        text.text = string.Format(rewardFormat, ghost.bonus, game.ScoreName);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = source.fontSize * rewardPopupScale;
        text.fontStyle |= FontStyles.Bold;
        text.color = rewardPopupColor;
        var textRect = text.rectTransform;
        textRect.anchorMin = textRect.anchorMax = textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = Vector2.zero;
        Vector2 size = text.GetPreferredValues(text.text);
        textRect.sizeDelta = size;
        ShadowOf(text);

        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        var from = (Vector2)panel.InverseTransformPoint(ghost.rect.TransformPoint(ghost.rect.rect.center));
        rect.localPosition = from;
        popups.Add(new Popup { rect = rect, group = group, from = from });
    }

    // 글자 바로 뒤(형제 중 앞)에 같은 글자를 그림자 색으로 조금 옮겨 깐다. 이미 있으면 그것을 쓴다 (재컴파일 뒤 다시 불려도 하나만).
    private TMP_Text ShadowOf(TMP_Text text)
    {
        var parent = text.transform.parent;
        var existing = parent.Find(text.name + ShadowSuffix);
        TMP_Text shadow = existing != null ? existing.GetComponent<TMP_Text>() : null;
        if (shadow == null)
        {
            shadow = Instantiate(text, parent);
            shadow.name = text.name + ShadowSuffix;
            shadow.rectTransform.anchoredPosition = text.rectTransform.anchoredPosition + textShadowOffset;
        }
        shadow.transform.SetSiblingIndex(text.transform.GetSiblingIndex());
        shadow.raycastTarget = false;
        shadow.fontStyle = text.fontStyle;
        shadow.color = textShadowColor;
        return shadow;
    }

    private Vector2 SlideOffset(CardMotion m)
    {
        if (!m.sliding) return Vector2.zero;
        float k = Mathf.Clamp01(m.slideTime / slideDuration);
        return m.slideFrom * (1f - EaseOutCubic(k));
    }

    private void Animate(float dt)
    {
        if (slotPositions == null) return;

        for (int i = 0; i < cards.Length; i++)
        {
            var m = motions[i];
            var rect = CardRect(i);

            if (m.sliding)
            {
                m.slideTime += dt;
                if (m.slideTime >= slideDuration) m.sliding = false;
            }
            rect.anchoredPosition = slotPositions[i] + SlideOffset(m);

            float alpha = 1f, scale = 1f;
            if (m.appearing)
            {
                m.appearTime += dt;
                if (m.appearTime < 0f) { alpha = 0f; scale = 0.8f; }
                else if (m.appearTime < appearDuration)
                {
                    float k = m.appearTime / appearDuration;
                    alpha = k;
                    scale = Mathf.LerpUnclamped(0.8f, 1f, EaseOutBack(k));
                }
                else m.appearing = false;
            }
            m.group.alpha = alpha;
            // 아직 안 나타난 새 주문 카드는 눌리지 않게 (그 자리에 보이는 카드가 눌린다).
            m.group.blocksRaycasts = !(m.appearing && m.appearTime < 0f);
            rect.localScale = new Vector3(scale, scale, 1f);

            var badge = cards[i].newBadge;
            if (badge == null) continue;
            if (m.badge)
            {
                m.badgeTime += dt;
                if (m.badgeTime >= badgeDuration) m.badge = false;
            }
            bool showBadge = m.badge && m.badgeTime >= 0f;
            if (badge.gameObject.activeSelf != showBadge) badge.gameObject.SetActive(showBadge);
            var shadow = m.badgeShadow;
            if (shadow != null && shadow.gameObject.activeSelf != showBadge) shadow.gameObject.SetActive(showBadge);
            if (!showBadge) continue;

            // 튀어나옴(0.25초) → 머묾 → 마지막 0.4초 동안 흐려짐.
            float t = m.badgeTime;
            float pop = Mathf.Clamp01(t / 0.25f);
            float fade = Mathf.Clamp01((badgeDuration - t) / 0.4f);
            float s = Mathf.LerpUnclamped(0.3f, 1f, EaseOutBack(pop));
            badge.rectTransform.localScale = new Vector3(s, s, 1f);
            var c = m.badgeColor;
            c.a *= fade;
            badge.color = c;
            if (shadow != null)
            {
                shadow.rectTransform.localScale = badge.rectTransform.localScale;
                var sc = textShadowColor;
                sc.a *= fade;
                shadow.color = sc;
            }
        }

        for (int f = flights.Count - 1; f >= 0; f--)
        {
            var flight = flights[f];
            flight.time += dt;
            if (PlaceFlight(flight))
            {
                Destroy(flight.rect.gameObject);
                flights.RemoveAt(f);
            }
        }

        for (int g = ghosts.Count - 1; g >= 0; g--)
        {
            var ghost = ghosts[g];
            float before = ghost.time;
            ghost.time += dt;
            bool done;
            if (ghost.handover)
            {
                // 조각이 다 담기면 손님이 받아 간다: 보상 글자가 뜨고 카드가 왼쪽으로 빠져나간다.
                if (before < 0f && ghost.time >= 0f)
                {
                    SpawnRewardPopup(ghost);
                    OrderHandedOver?.Invoke();
                }
                float k = Mathf.Clamp01(ghost.time / handoverDuration);
                float x = ghost.rect.rect.width * 1.2f * EaseInCubic(k);
                ghost.rect.anchoredPosition = ghost.home + Vector2.left * x;
                ghost.group.alpha = ghost.startAlpha * Mathf.Clamp01((1f - k) * 2f);
                done = k >= 1f;
            }
            else
            {
                float k = Mathf.Clamp01(ghost.time / removeDuration);
                ghost.group.alpha = ghost.startAlpha * (1f - k);
                float s = ghost.startScale * Mathf.Lerp(1f, 0.6f, EaseOutCubic(k));
                ghost.rect.localScale = new Vector3(s, s, 1f);
                done = k >= 1f;
            }
            if (done)
            {
                Destroy(ghost.rect.gameObject);
                ghosts.RemoveAt(g);
            }
        }

        for (int p = popups.Count - 1; p >= 0; p--)
        {
            var popup = popups[p];
            popup.time += dt;
            float k = Mathf.Clamp01(popup.time / rewardPopupDuration);
            float pop = Mathf.Clamp01(popup.time / 0.2f);
            float s = Mathf.LerpUnclamped(0.5f, 1f, EaseOutBack(pop));
            popup.rect.localScale = new Vector3(s, s, 1f);
            popup.rect.localPosition = popup.from + Vector2.up * rewardPopupRise * EaseOutCubic(k);
            popup.group.alpha = Mathf.Clamp01((1f - k) / 0.4f);
            if (k >= 1f)
            {
                Destroy(popup.rect.gameObject);
                popups.RemoveAt(p);
            }
        }
    }

    // 모든 연출을 끝내고 카드를 제자리·원래 모습으로.
    private void StopMotion()
    {
        foreach (var ghost in ghosts) if (ghost.rect != null) Destroy(ghost.rect.gameObject);
        ghosts.Clear();
        foreach (var flight in flights) if (flight.rect != null) Destroy(flight.rect.gameObject);
        flights.Clear();
        foreach (var popup in popups) if (popup.rect != null) Destroy(popup.rect.gameObject);
        popups.Clear();
        pendingSlot = -1;
        if (motions == null) return;
        for (int i = 0; i < cards.Length; i++)
        {
            var m = motions[i];
            m.sliding = m.appearing = m.badge = false;
            m.group.alpha = 1f;
            m.group.blocksRaycasts = true;
            var rect = CardRect(i);
            rect.localScale = Vector3.one;
            if (slotPositions != null) rect.anchoredPosition = slotPositions[i];
            var badge = cards[i].newBadge;
            if (badge != null && badge.gameObject.activeSelf) badge.gameObject.SetActive(false);
            if (m.badgeShadow != null && m.badgeShadow.gameObject.activeSelf) m.badgeShadow.gameObject.SetActive(false);
        }
    }

    private RectTransform CardRect(int i) => (RectTransform)cards[i].root.transform;

    private static float EaseOutCubic(float k) => 1f - Mathf.Pow(1f - k, 3f);
    private static float EaseInCubic(float k) => k * k * k;

    private static float EaseOutBack(float k)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float x = k - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }

    private bool IsPicked(int tier)
    {
        foreach (var piece in game.SelectedPieces) if (piece.Tier == tier) return true;
        return false;
    }
#if UNITY_EDITOR
    /// <summary>
    /// 카드마다 CanvasGroup을 붙이고, new! 글자를 굵게 한 뒤 바로 뒤에 그림자 글자를 만들어 연결한다 (Edit Mode 전용).
    /// 이미 있으면 그것을 다시 맞춘다. 씬 저장은 부르는 쪽이 한다.
    /// </summary>
    [ContextMenu("카드 연출 부품 다시 만들기")]
    public string RebuildCardParts()
    {
        if (EditorApplication.isPlaying) return "Edit Mode에서만";
        Undo.RecordObject(this, "카드 연출 부품 다시 만들기");
        int shadows = 0;
        foreach (var card in cards)
        {
            if (card.root == null) continue;
            card.group = card.root.GetComponent<CanvasGroup>();
            if (card.group == null) card.group = Undo.AddComponent<CanvasGroup>(card.root);

            var badge = card.newBadge;
            if (badge == null) continue;
            Undo.RecordObject(badge, "카드 연출 부품 다시 만들기");
            // 글자만 띄우면 잘 안 보여서 굵게 + 그림자.
            badge.fontStyle |= FontStyles.Bold;
            bool existed = badge.transform.parent.Find(badge.name + ShadowSuffix) != null;
            card.newBadgeShadow = ShadowOf(badge);
            if (!existed) Undo.RegisterCreatedObjectUndo(card.newBadgeShadow.gameObject, "카드 연출 부품 다시 만들기");
            badge.gameObject.SetActive(false);
            card.newBadgeShadow.gameObject.SetActive(false);
            EditorUtility.SetDirty(badge);
            EditorUtility.SetDirty(card.newBadgeShadow);
            shadows++;
        }
        EditorUtility.SetDirty(this);
        return $"카드 {cards.Length}장, new! 그림자 {shadows}개";
    }
#endif
}

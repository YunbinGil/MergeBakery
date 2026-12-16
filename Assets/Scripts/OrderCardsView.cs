using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// 손님 주문 카드와 판매 입력. 카드는 Container 왼편에 위에서부터 슬롯 순서대로 세로로 쌓는다.
/// 카드를 누르면 판매를 시작하고(시간 정지), 판 위 조각을 눌러 품목을 고르고, 카드 안 판매 버튼으로 판다.
/// 같은 카드를 다시 누르거나 Esc를 누르면 판매를 취소한다. 손님 주문 규칙이 꺼져 있으면 카드 묶음을 숨긴다.
/// 품목은 글자 대신 조각 그림을 가로로 늘어놓고(판매 중 고른 품목에는 체크 배지), 아래 줄에 판매하면 받는 보상
/// (별 아이콘 + "매출 +N", 이름은 모드의 점수 이름)을 보여 준다.
/// 주문이 끝나면(판매·시간 초과) 그 카드는 제자리에서 사라지고, 아래 카드들이 위로 올라가 빈자리를 메우고,
/// 새 주문은 맨 아래 카드에 "new!" 글자와 함께 나타난다.
/// UI 오브젝트는 씬에 미리 만들어 둔다.
/// </summary>
/// <remarks>
/// 연출은 보이는 것만 바꾼다. 주문 목록(데이터)은 GameManager가 바꾸는 즉시 카드 i = 주문 i로 다시 그리고,
/// 카드 위치만 예전 자리에서 제자리로 옮겨 간다. 그래서 연출 중에 카드를 눌러도 보이는 주문이 열린다.
/// 사라지는 주문은 카드를 복제한 그림(클릭 안 받음)으로 보여 주고 없앤다.
/// 직전에 그린 주문 목록과 비교해 빠진 주문·새 주문을 찾는다. 모두 새 주문이면(시작·다시 시작) 연출 없이 그린다.
/// 연출 시간은 Time.deltaTime이라 일시정지하면 함께 멈춘다.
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
    }

    private class Ghost
    {
        public RectTransform rect;
        public CanvasGroup group;
        public float startAlpha;
        public float startScale;
        public float time;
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

    // 입력 에셋을 건드리지 않고 판매 취소 키만 코드로 둔다.
    private readonly InputAction cancelAction = new InputAction("CancelSelling", InputActionType.Button, "<Keyboard>/escape");

    // 연출 상태. 플레이 중 스크립트가 다시 컴파일되면 직렬화되지 않는 필드(CardMotion·Ghost 목록 등)는 비고
    // Awake는 다시 불리지 않으므로, OnEnable에서 비어 있으면 다시 만든다 (EnsureMotionState). slotPositions는 살아남는다.
    // 직전에 카드 i에 그린 주문 (연출할 때 빠진 주문·새 주문을 찾는 기준).
    private List<CustomerOrder> shownOrders = new List<CustomerOrder>();
    private List<Ghost> ghosts = new List<Ghost>();
    private CardMotion[] motions;
    private Vector2[] slotPositions;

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
        for (int i = 0; i < cards.Length; i++)
        {
            bool visible = i < orders.Count;
            if (cards[i].root.activeSelf != visible) cards[i].root.SetActive(visible);
        }

        // 다시 그리기 전에 연출을 정한다 (사라지는 카드는 지금 그려진 모습을 복제한다).
        CaptureSlotPositions();
        PlanMotion(orders);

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
        if (motions != null && motions.Length == cards.Length && Array.TrueForAll(motions, m => m != null)) return;

        motions = new CardMotion[cards.Length];
        for (int i = 0; i < cards.Length; i++)
        {
            var root = cards[i].root;
            var group = root.GetComponent<CanvasGroup>();
            if (group == null) group = root.AddComponent<CanvasGroup>();
            motions[i] = new CardMotion { group = group };
            var badge = cards[i].newBadge;
            if (badge != null)
            {
                // new!는 연출 중 흐려질 수 있으므로 원래 색은 불투명으로 잡는다.
                var color = badge.color;
                color.a = 1f;
                motions[i].badgeColor = color;
                badge.gameObject.SetActive(false);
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
        if (!anyKept)
        {
            // 처음 그리거나 다시 시작: 연출 없이 제자리.
            StopMotion();
            return;
        }

        bool changed = false;
        for (int i = 0; i < orders.Count && i < cards.Length; i++)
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

        // 빠진 주문: 그 자리에서 줄어들며 사라지는 복제 카드.
        for (int j = 0; j < shownCount; j++)
            if (!Contains(orders, shownOrders[j])) SpawnGhost(j, offsets[j]);

        for (int i = 0; i < orders.Count && i < cards.Length; i++)
        {
            var m = motions[i];
            int j = shownOrders.IndexOf(orders[i]);
            if (j == i) continue;

            if (j >= 0 && j < shownCount)
            {
                // 남은 주문: 예전 자리(보이던 위치)에서 이 자리로 올라온다. 진행 중이던 등장·new!도 함께 옮긴다.
                m.sliding = true;
                m.slideTime = 0f;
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
                m.appearTime = -appearDelay;
                m.badge = cards[i].newBadge != null;
                m.badgeTime = -appearDelay;
            }
        }

        Animate(0f);
    }

    private static bool Contains(IReadOnlyList<CustomerOrder> orders, CustomerOrder order)
    {
        for (int i = 0; i < orders.Count; i++) if (orders[i] == order) return true;
        return false;
    }

    private void SpawnGhost(int slot, Vector2 offset)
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
        ghosts.Add(new Ghost { rect = rect, group = group, startAlpha = group.alpha, startScale = rect.localScale.x });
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
        }

        for (int g = ghosts.Count - 1; g >= 0; g--)
        {
            var ghost = ghosts[g];
            ghost.time += dt;
            float k = Mathf.Clamp01(ghost.time / removeDuration);
            ghost.group.alpha = ghost.startAlpha * (1f - k);
            float s = ghost.startScale * Mathf.Lerp(1f, 0.6f, EaseOutCubic(k));
            ghost.rect.localScale = new Vector3(s, s, 1f);
            if (k >= 1f)
            {
                Destroy(ghost.rect.gameObject);
                ghosts.RemoveAt(g);
            }
        }
    }

    // 모든 연출을 끝내고 카드를 제자리·원래 모습으로.
    private void StopMotion()
    {
        foreach (var ghost in ghosts) if (ghost.rect != null) Destroy(ghost.rect.gameObject);
        ghosts.Clear();
        if (motions == null) return;
        for (int i = 0; i < cards.Length; i++)
        {
            var m = motions[i];
            m.sliding = m.appearing = m.badge = false;
            m.group.alpha = 1f;
            var rect = CardRect(i);
            rect.localScale = Vector3.one;
            if (slotPositions != null) rect.anchoredPosition = slotPositions[i];
            var badge = cards[i].newBadge;
            if (badge != null && badge.gameObject.activeSelf) badge.gameObject.SetActive(false);
        }
    }

    private RectTransform CardRect(int i) => (RectTransform)cards[i].root.transform;

    private static float EaseOutCubic(float k) => 1f - Mathf.Pow(1f - k, 3f);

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
}

using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 손님 주문 카드: Container 왼편에 위에서부터 슬롯 순서대로 세로로 쌓는다. 카드마다 품목(채운 품목은 체크)과 남은 시간.
/// 손님 주문 규칙이 꺼져 있으면 카드 묶음을 숨긴다. UI 오브젝트는 씬에 미리 만들어 둔다.
/// </summary>
public class OrderCardsView : MonoBehaviour
{
    [Serializable]
    public class Card
    {
        public GameObject root;
        [Tooltip("품목 목록 (리치 텍스트, 한 줄에 하나)")]
        public Text items;
        [Tooltip("남은 시간 (초)")]
        public Text time;
        [Tooltip("Filled·Horizontal 이미지. fillAmount = 남은 시간 / 제한 시간")]
        public Image timeFill;
    }

    [SerializeField] private GameManager game;
    [SerializeField] private Camera worldCamera;
    [Tooltip("카드를 붙일 Container의 왼쪽 벽")]
    [SerializeField] private Renderer containerLeftWall;
    [Tooltip("카드 묶음. 피벗이 오른쪽 위이고, 위치는 매 프레임 벽 왼쪽·경계선 높이에 맞춘다")]
    [SerializeField] private RectTransform panel;
    [Tooltip("위에서부터 슬롯 0, 1, 2 ...")]
    [SerializeField] private Card[] cards;

    [Header("배치")]
    [Tooltip("벽 왼쪽 면에서 카드 오른쪽 끝까지의 월드 거리")]
    [SerializeField] private float wallGap = 0.25f;
    [Tooltip("경계선 높이에서 카드 위쪽 끝까지 올리는 월드 높이")]
    [SerializeField] private float topOffset = 0f;

    [Header("색")]
    [SerializeField] private Color pendingItemColor = Color.white;
    [SerializeField] private Color filledItemColor = new Color(0.55f, 0.55f, 0.55f, 1f);
    [Tooltip("남은 시간이 이 초 이하면 시간 글자·게이지를 urgentColor로")]
    [SerializeField] private float urgentSeconds = 10f;
    [SerializeField] private Color timeColor = new Color(0.45f, 0.8f, 0.45f, 1f);
    [SerializeField] private Color urgentColor = new Color(0.95f, 0.35f, 0.3f, 1f);

    private void OnEnable()
    {
        game.OrdersChanged += RefreshItems;
        game.Restarted += RefreshItems;
        RefreshItems();
    }

    private void OnDisable()
    {
        game.OrdersChanged -= RefreshItems;
        game.Restarted -= RefreshItems;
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

    // 품목 글자는 주문이 바뀔 때만 다시 쓴다 (남은 시간은 LateUpdate).
    private void RefreshItems()
    {
        bool on = game.OrdersEnabled;
        if (panel.gameObject.activeSelf != on) panel.gameObject.SetActive(on);
        if (!on) return;

        var orders = game.Orders;
        string pending = ColorUtility.ToHtmlStringRGBA(pendingItemColor);
        string filled = ColorUtility.ToHtmlStringRGBA(filledItemColor);
        for (int i = 0; i < cards.Length; i++)
        {
            bool visible = i < orders.Count;
            if (cards[i].root.activeSelf != visible) cards[i].root.SetActive(visible);
            if (!visible) continue;

            var order = orders[i];
            var text = new System.Text.StringBuilder();
            for (int n = 0; n < order.ItemCount; n++)
            {
                if (n > 0) text.Append('\n');
                string itemName = game.Config.Get(order.TierAt(n)).name;
                text.Append(order.IsFilledAt(n)
                    ? $"<color=#{filled}>✓ {itemName}</color>"
                    : $"<color=#{pending}>· {itemName}</color>");
            }
            cards[i].items.text = text.ToString();
        }
    }
}

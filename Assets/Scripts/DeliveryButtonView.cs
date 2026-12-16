using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// 영업 모드 웨딩케이크 배달 버튼 (HUD 캔버스). 판에 웨딩케이크가 있을 때만 누를 수 있고,
/// 지금 누르면 받을 보상("매출 +90 + 하트 1" / "매출 +90", 숫자는 배달 점수, 이름은 모드의 점수 이름)을 보여 준다.
/// 글자 위에는 배달원 그림(icon)을 두고, 누를 수 없을 때는 흐리게 칠한다. 누르면 GameManager.Deliver.
/// 가게 평판이 꺼져 있으면(클래식, 시작 화면) 숨긴다. 규칙은 docs/game-design.md "영업 모드: 가게 평판".
/// </summary>
/// <remarks>
/// 버튼·글자는 씬에 미리 만들어 둔다. 판 위 조각은 머지·삭제로 매 프레임 바뀔 수 있어 LateUpdate에서 읽고,
/// 바뀔 때만 다시 칠한다. 배달 연출은 아직 없다.
/// </remarks>
public class DeliveryButtonView : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [Tooltip("배달 버튼 (보이기·누를 수 있음을 이 뷰가 정한다)")]
    [SerializeField] private Button button;
    [Tooltip("버튼 글자: 제목과 받을 보상")]
    [SerializeField] private TMP_Text label;
    [SerializeField] private string title = "웨딩케이크 배달";
    [Tooltip("하트가 최대보다 적을 때의 보상 글자. {0}은 배달 점수, {1}은 모드의 점수 이름")]
    [SerializeField] private string rewardWithHeart = "{1} +{0} + 하트 1";
    [Tooltip("하트가 꽉 찼을 때의 보상 글자. {0}은 배달 점수, {1}은 모드의 점수 이름")]
    [SerializeField] private string rewardScoreOnly = "{1} +{0}";
    [Tooltip("글자 위 배달원 그림. 누를 수 없을 때 disabledIconColor로 칠한다")]
    [SerializeField] private Image icon;
    [SerializeField] private Color disabledIconColor = new Color(1f, 1f, 1f, 0.45f);
    [Tooltip("보상 줄의 글자 크기")]
    [SerializeField, Min(1)] private int rewardSize = 24;

    private bool shown;
    private bool interactable;
    private bool givesHeart;
    private int score;
    private bool painted;

    private void Awake() => button.onClick.AddListener(OnClicked);

    private void OnDestroy() => button.onClick.RemoveListener(OnClicked);

    private void OnEnable()
    {
        painted = false;
        Refresh();
    }

    private void LateUpdate() => Refresh();

    private void OnClicked() => game.Deliver();

    private void Refresh()
    {
        bool show = game.ReputationEnabled;
        bool canDeliver = show && game.CanDeliver;
        bool heart = show && game.DeliveryGivesHeart;
        int deliveryScore = show ? game.DeliveryScore : 0;
        if (painted && show == shown && canDeliver == interactable && heart == givesHeart && deliveryScore == score) return;

        painted = true;
        shown = show;
        interactable = canDeliver;
        givesHeart = heart;
        score = deliveryScore;

        if (button.gameObject.activeSelf != show) button.gameObject.SetActive(show);
        if (!show) return;
        button.interactable = canDeliver;
        if (icon != null) icon.color = canDeliver ? Color.white : disabledIconColor;
        string reward = string.Format(heart ? rewardWithHeart : rewardScoreOnly, deliveryScore, game.ScoreName);
        label.text = $"{title}\n<size={rewardSize}>{reward}</size>";
    }
}

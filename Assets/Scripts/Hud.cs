using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// 점수와 최고 점수, 다음 조각 라벨·품목 이름, 게임오버(영업 모드는 폐점) 문구와 이번 점수·최고 점수·신기록, 경계선 게이지를 갱신한다. UI 오브젝트는 씬에 미리 만들어 둔다.
/// 게임오버 패널의 "다시 하기"·"모드 선택" 버튼은 ScreenFlow로 보낸다.
/// </summary>
public class Hud : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private TMP_Text scoreText;
    [Tooltip("점수·최고 점수 뒤 패널. 글자 길이에 맞춰 너비를 늘리고, 모드를 고르기 전에는 숨긴다")]
    [SerializeField] private RectTransform scorePanel;
    [Tooltip("패널 안쪽 좌우 여백 (글자 너비에 더한다)")]
    [SerializeField] private float scorePanelPadding = 24f;
    [Tooltip("점수 패널의 최소 너비")]
    [SerializeField] private float scorePanelMinWidth = 240f;
    [Tooltip("영업 모드에서 점수(매출) 글자 앞에 두는 별 (주문 카드 보상과 같은 ui_star). 원래 점수 글자 자리에 두고, 보일 때는 점수 글자를 그만큼 오른쪽으로 민다")]
    [SerializeField] private Image scoreIcon;
    [Tooltip("별과 점수 글자 사이 간격")]
    [SerializeField] private float scoreIconGap = 12f;
    [SerializeField] private TMP_Text nextLabel;
    [SerializeField] private Transform nextPreview;
    [SerializeField] private GameObject gameOverPanel;
    [Tooltip("게임오버 패널의 문구. 영업 모드(가게 평판)에서는 closedMessage로 바꾼다")]
    [SerializeField] private TMP_Text gameOverText;
    [Tooltip("영업 모드에서 하트가 0이 되어 폐점했을 때의 문구")]
    [SerializeField, TextArea] private string closedMessage = "영업 종료";
    [Tooltip("영업 모드에서 플레이어가 매장 문 닫기로 직접 마감했을 때의 문구")]
    [SerializeField, TextArea] private string selfClosedMessage = "오늘 영업 끝!";
    [Tooltip("클래식 모드에서 플레이어가 기록 저장하고 끝내기로 마쳤을 때의 문구")]
    [SerializeField, TextArea] private string endedRecordMessage = "기록 저장!";
    [SerializeField] private float nextLabelOffset = 1.1f;

    [Header("게임오버 버튼")]
    [SerializeField] private ScreenFlow flow;
    [Tooltip("같은 모드로 다시 하기 (R과 같음)")]
    [SerializeField] private Button playAgainButton;
    [Tooltip("모드 선택 화면으로 돌아가기")]
    [SerializeField] private Button modeSelectButton;

    [Header("최고 점수")]
    [Tooltip("점수 옆 BEST 점수. 플레이 중 현재 점수가 기록을 넘으면 함께 올라간다. 모드를 고르기 전에는 숨긴다")]
    [SerializeField] private TMP_Text bestText;
    [Tooltip("게임오버(폐점) 패널의 이번 점수·최고 점수·신기록 줄")]
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Color newRecordColor = new Color(1f, 0.82f, 0.2f, 1f);
    [Tooltip("결과 줄: 이번 점수 글자 크기 (가장 크게)")]
    [SerializeField, Min(1)] private int resultScoreSize = 72;
    [Tooltip("결과 줄: 최고 점수·라벨 글자 크기")]
    [SerializeField, Min(1)] private int resultBestSize = 36;

    [Header("다음 조각 품목 이름")]
    [Tooltip("다음 조각이 바뀔 때 알려 주는 Dropper")]
    [SerializeField] private Dropper dropper;
    [Tooltip("NEXT 미리보기 아래에 띄우는 품목 이름")]
    [SerializeField] private TMP_Text nextNameText;
    [Tooltip("미리보기 중심에서 이름 중심까지의 월드 높이 (아래쪽)")]
    [SerializeField] private float nextNameOffset = 0.9f;

    [Header("경계선 게이지 (게임오버까지 남은 정도)")]
    [Tooltip("게이지 전체 (배경). 경계선 위에 조각이 없으면 숨긴다")]
    [SerializeField] private RectTransform deadLineGauge;
    [Tooltip("배경 이미지. 유예 중에는 graceColor로 칠한다")]
    [SerializeField] private Image deadLineGaugeBackground;
    [Tooltip("Filled·Horizontal 이미지. fillAmount = 머문 시간 / gameOverDelay")]
    [SerializeField] private Image deadLineGaugeFill;
    [Tooltip("경계선 중심에서 게이지 아래쪽까지의 월드 높이")]
    [SerializeField] private float deadLineGaugeOffset = 0.1f;
    [SerializeField] private Color gaugeBackgroundColor = new Color(0f, 0f, 0f, 0.45f);
    [SerializeField] private Color gaugeGraceColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);

    [Header("점수 차감 글자 (생쥐에게 조각을 뺏겼을 때)")]
    [Tooltip("점수 패널 아래에서 \"혈당 -N\"이 아래로 떨어지며 사라진다. {0}=잃은 점수, {1}=점수 이름")]
    [SerializeField] private string penaltyFormat = "{1} -{0}";
    [SerializeField, Min(0.1f)] private float penaltyPopupDuration = 1.1f;
    [Tooltip("글자가 아래로 떨어지는 거리 (캔버스 단위)")]
    [SerializeField] private float penaltyPopupFall = 70f;
    [Tooltip("점수 패널 아래쪽 가장자리와 글자 사이 간격")]
    [SerializeField] private float penaltyPopupGap = 16f;
    [SerializeField, Min(0.5f)] private float penaltyPopupScale = 1.2f;
    [SerializeField] private Color penaltyPopupColor = new Color32(0xC8, 0x55, 0x3D, 0xFF);

    private class PenaltyPopup
    {
        public RectTransform rect;
        public TMP_Text text;
        public Vector2 from;
        public float time;
    }

    private readonly System.Collections.Generic.List<PenaltyPopup> penaltyPopups = new System.Collections.Generic.List<PenaltyPopup>();
    private Canvas canvas;
    private Renderer deadLineRenderer;
    private string gameOverMessage;

    private void Awake()
    {
        canvas = deadLineGauge.GetComponentInParent<Canvas>();
        deadLineRenderer = game.DeadLine.GetComponent<Renderer>();
        if (gameOverText != null) gameOverMessage = gameOverText.text;
        if (playAgainButton != null) playAgainButton.onClick.AddListener(OnPlayAgainClicked);
        if (modeSelectButton != null) modeSelectButton.onClick.AddListener(OnModeSelectClicked);
    }

    private void OnDestroy()
    {
        if (playAgainButton != null) playAgainButton.onClick.RemoveListener(OnPlayAgainClicked);
        if (modeSelectButton != null) modeSelectButton.onClick.RemoveListener(OnModeSelectClicked);
    }

    private void OnPlayAgainClicked() => flow.PlayAgain();

    private void OnModeSelectClicked() => flow.ToModeSelect();

    private void OnEnable()
    {
        game.ScoreChanged += OnScoreChanged;
        game.StateChanged += OnStateChanged;
        game.StolenPenalty += OnStolenPenalty;
        dropper.NextChanged += OnNextChanged;
        OnScoreChanged(game.Score);
        OnStateChanged(game.State);
        // 큐가 아직 비어 있으면 Dropper.Start가 처음 채울 때 이벤트로 받는다.
        if (dropper.IsQueueReady) OnNextChanged(dropper.Next);
        else nextNameText.text = "";
    }

    private void OnDisable()
    {
        game.ScoreChanged -= OnScoreChanged;
        game.StateChanged -= OnStateChanged;
        game.StolenPenalty -= OnStolenPenalty;
        dropper.NextChanged -= OnNextChanged;
        ClearPenaltyPopups();
    }

    private void LateUpdate()
    {
        // 화면 비율이 바뀌어도 라벨이 다음 조각 미리보기 위에 붙어 있게 한다.
        nextLabel.transform.position =
            worldCamera.WorldToScreenPoint(nextPreview.position + Vector3.up * nextLabelOffset);
        nextNameText.transform.position =
            worldCamera.WorldToScreenPoint(nextPreview.position + Vector3.down * nextNameOffset);

        UpdateDeadLineGauge();
        UpdatePenaltyPopups();
    }

    // 생쥐에게 조각을 뺏겨 점수가 깎임: 점수 패널 아래에 "혈당 -N"을 띄워 아래로 떨어뜨리며 지운다 (주문 보상 글자의 반대 방향).
    private void OnStolenPenalty(int lost)
    {
        var anchor = scorePanel != null ? scorePanel : scoreText.rectTransform;
        var parent = (RectTransform)anchor.parent;
        var go = new GameObject("차감 글자 (생쥐)", typeof(RectTransform), typeof(CanvasGroup));
        go.layer = gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.SetAsLastSibling();
        var group = go.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        var text = Instantiate(scoreText, rect);
        text.name = "Text";
        text.raycastTarget = false;
        text.text = string.Format(penaltyFormat, lost, game.ScoreName);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = scoreText.fontSize * penaltyPopupScale;
        text.fontStyle |= FontStyles.Bold;
        text.color = penaltyPopupColor;
        var tr = text.rectTransform;
        tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(0.5f, 0.5f);
        tr.anchoredPosition = Vector2.zero;
        Vector2 size = text.GetPreferredValues(text.text);
        tr.sizeDelta = size;

        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        Vector2 center = parent.InverseTransformPoint(anchor.TransformPoint(anchor.rect.center));
        float below = anchor.rect.height * 0.5f * anchor.lossyScale.y / parent.lossyScale.y + penaltyPopupGap + size.y * 0.5f;
        var from = center + Vector2.down * below;
        rect.localPosition = from;
        penaltyPopups.Add(new PenaltyPopup { rect = rect, text = text, from = from });
    }

    private void UpdatePenaltyPopups()
    {
        for (int i = penaltyPopups.Count - 1; i >= 0; i--)
        {
            var p = penaltyPopups[i];
            p.time += Time.deltaTime;
            float k = Mathf.Clamp01(p.time / penaltyPopupDuration);
            float pop = Mathf.Clamp01(p.time / 0.15f);
            float sc = Mathf.Lerp(1.3f, 1f, pop);
            p.rect.localScale = new Vector3(sc, sc, 1f);
            p.rect.localPosition = p.from + Vector2.down * penaltyPopupFall * (1f - (1f - k) * (1f - k));
            var c = p.text.color; c.a = Mathf.Clamp01((1f - k) / 0.4f); p.text.color = c;
            if (k >= 1f)
            {
                Destroy(p.rect.gameObject);
                penaltyPopups.RemoveAt(i);
            }
        }
    }

    private void ClearPenaltyPopups()
    {
        foreach (var p in penaltyPopups) if (p.rect != null) Destroy(p.rect.gameObject);
        penaltyPopups.Clear();
    }

    // 없음: 숨김. 유예 중인 조각만 선 위: 빈 회색 게이지(진행하지 않음). 시간 쌓는 중: 진행도만큼 채움.
    private void UpdateDeadLineGauge()
    {
        var status = game.DeadLineStatus;
        bool visible = status != DeadLineJudge.LineStatus.None;
        if (deadLineGauge.gameObject.activeSelf != visible) deadLineGauge.gameObject.SetActive(visible);
        if (!visible) return;

        bool grace = status == DeadLineJudge.LineStatus.GraceOnly;
        deadLineGaugeBackground.color = grace ? gaugeGraceColor : gaugeBackgroundColor;
        deadLineGaugeFill.fillAmount = grace ? 0f : game.DeadLineProgress;

        // 화면 비율이 바뀌어도 경계선 바로 위에, 경계선과 같은 너비로 붙어 있게 한다.
        Bounds line = deadLineRenderer.bounds;
        float y = line.center.y + deadLineGaugeOffset;
        Vector3 left = worldCamera.WorldToScreenPoint(new Vector3(line.min.x, y, 0f));
        Vector3 right = worldCamera.WorldToScreenPoint(new Vector3(line.max.x, y, 0f));
        deadLineGauge.position = (left + right) * 0.5f;
        deadLineGauge.sizeDelta = new Vector2((right.x - left.x) / canvas.scaleFactor, deadLineGauge.sizeDelta.y);
    }

    private void OnScoreChanged(int score)
    {
        // 점수 이름은 모드마다 다르다 (영업 "매출", 클래식 "혈당").
        string label = game.ScoreName;
        scoreText.text = $"{label} {score}";
        if (bestText != null) bestText.text = $"최고 {label} {Mathf.Max(game.BestScore, score)}";
        FitScorePanel();
    }

    // 점수가 길어지면(6자리 이상) 패널을 글자에 맞춰 넓힌다. 글자는 패널 왼쪽에 붙어 있다.
    private void FitScorePanel()
    {
        // 별은 영업 모드에서만. 점수 글자는 별 오른쪽으로 (별이 없으면 별 자리 = 원래 글자 자리).
        bool icon = scoreIcon != null && game.HasStarted && game.ReputationEnabled;
        float shift = 0f;
        if (scoreIcon != null)
        {
            if (scoreIcon.enabled != icon) scoreIcon.enabled = icon;
            if (icon) shift = scoreIcon.rectTransform.sizeDelta.x + scoreIconGap;
            var textPos = scoreText.rectTransform.anchoredPosition;
            textPos.x = scoreIcon.rectTransform.anchoredPosition.x + shift;
            scoreText.rectTransform.anchoredPosition = textPos;
        }

        if (scorePanel == null) return;
        float width = scoreText.GetPreferredValues(scoreText.text).x + shift;
        if (bestText != null) width = Mathf.Max(width, bestText.GetPreferredValues(bestText.text).x);
        // UI 도트(4단위)에 맞춰 올린다.
        float panelWidth = Mathf.Max(scorePanelMinWidth, Mathf.Ceil((width + scorePanelPadding * 2f) / 4f) * 4f);
        scorePanel.sizeDelta = new Vector2(panelWidth, scorePanel.sizeDelta.y);
        scoreText.rectTransform.sizeDelta = new Vector2(panelWidth - scorePanelPadding * 2f - shift, scoreText.rectTransform.sizeDelta.y);
        if (bestText != null)
            bestText.rectTransform.sizeDelta = new Vector2(panelWidth - scorePanelPadding * 2f, bestText.rectTransform.sizeDelta.y);
    }

    // 게임오버(폐점) 패널: 이번 점수를 가장 크게, 최고 점수는 작게. 기록을 깼으면 최고 점수 줄 대신 신기록 표시.
    private void ShowResult()
    {
        if (resultText == null) return;
        string colorHex = ColorUtility.ToHtmlStringRGB(newRecordColor);
        string label = game.ScoreName;
        string scoreLine = $"<size={resultBestSize}>이번 {label}</size>\n<size={resultScoreSize}>{game.Score}</size>";
        resultText.text = game.IsNewRecord
            ? $"{scoreLine}\n<size={resultBestSize}><color=#{colorHex}>신기록!</color></size>"
            : $"{scoreLine}\n<size={resultBestSize}>최고 {label} {game.BestScore}</size>";
    }

    private string GameOverMessage()
    {
        if (!game.ReputationEnabled)
        {
            if (!game.ClosedByPlayer) return gameOverMessage;
            return endedRecordMessage;
        }
        return game.ClosedByPlayer ? selfClosedMessage : closedMessage;
    }

    private void OnNextChanged(DropSpec next) => nextNameText.text = game.Config.NameOf(next);

    private void OnStateChanged(GameManager.GameState state)
    {
        bool over = state == GameManager.GameState.GameOver;
        gameOverPanel.SetActive(over);
        if (over && gameOverText != null) gameOverText.text = GameOverMessage();
        // 모드를 고르기 전(타이틀·모드 선택 화면)에는 NEXT 라벨·품목 이름을 숨긴다.
        bool started = game.HasStarted;
        nextLabel.enabled = started;
        nextNameText.enabled = started;
        if (bestText != null) bestText.enabled = started;
        scoreText.enabled = started;
        if (scorePanel != null && scorePanel.gameObject.activeSelf != started) scorePanel.gameObject.SetActive(started);
        if (over) ShowResult();
        OnScoreChanged(game.Score);
    }
}

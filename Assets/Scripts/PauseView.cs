using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 일시정지 버튼(HUD 오른쪽 위)과 일시정지 패널. Esc로도 일시정지·재개한다 (ScreenFlow).
/// 패널 메뉴: 하던 게임 계속하기 · 다시 시작 · 모드 선택 · 타이틀로 돌아가기, 효과음·BGM 음량 슬라이더.
/// 영업 모드에서는 매장 문 닫기 버튼도 보인다: 확인 창에서 마감하기를 누르면 지금 매출 그대로 폐점하고 최고 점수에 반영한다.
/// </summary>
/// <remarks>
/// 버튼은 판이 시작된 뒤 게임오버 전까지 보이고, 플레이 중일 때만 누를 수 있다 (판매 중에는 꺼짐). 패널은 Paused일 때만 보인다.
/// 다시 시작·모드 선택은 확인 창 없이 하던 판을 버린다 (최고 점수에 반영하지 않음). 타이틀로 돌아가기는 확인 창을 거친다 (#110).
/// 매장 문 닫기·타이틀 확인 창은 패널이 닫히면(재개·다른 화면) 함께 닫힌다.
/// 클래식 모드에서는 끝내기 버튼이 보인다: 지금 점수가 최고 점수보다 높으면 "기록 저장하고 끝내기"(저장 후 결과 화면), 아니면 "저장 없이 끝내기"(저장 없이 결과 화면) (#118).
/// 룰지(도움말)가 열려 있는 동안은 일시정지 중이어도 패널을 숨긴다 (룰지를 닫으면 다시 보인다).
/// </remarks>
public class PauseView : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private ScreenFlow flow;
    [SerializeField] private Button pauseButton;
    [Tooltip("열려 있는 동안 일시정지 패널을 숨긴다")]
    [SerializeField] private RulebookView rulebook;
    [Tooltip("일시정지 패널 전체. Paused일 때만 켠다")]
    [SerializeField] private GameObject panel;
    [Tooltip("하던 게임 계속하기")]
    [SerializeField] private Button resumeButton;
    [Tooltip("같은 모드로 처음부터 다시 시작")]
    [SerializeField] private Button restartButton;
    [SerializeField] private Button modeSelectButton;
    [SerializeField] private Button titleButton;
    [Header("매장 문 닫기 (영업 모드)")]
    [Tooltip("영업 모드에서만 보이는 매장 문 닫기 버튼. 누르면 확인 창을 연다")]
    [SerializeField] private Button closeShopButton;
    [Tooltip("매장 문 닫기 확인 창 (일시정지 패널 안)")]
    [SerializeField] private GameObject closeShopConfirm;
    [Tooltip("확인 창: 지금 매출로 마감하기")]
    [SerializeField] private Button confirmCloseButton;
    [Tooltip("확인 창: 계속 영업하기 (확인 창만 닫는다)")]
    [SerializeField] private Button cancelCloseButton;
    [Header("기록 저장하고 끝내기 (클래식 모드, #118)")]
    [Tooltip("클래식 모드에서만 보이는 끝내기 버튼. 신기록이면 저장하고, 아니면 저장 없이 결과 화면으로 간다")]
    [SerializeField] private Button endRunButton;
    [Tooltip("끝내기 버튼 글자. 신기록이 될 때와 아닐 때 문구가 다르다")]
    [SerializeField] private TMP_Text endRunLabel;
    [Header("타이틀로 돌아가기 확인 (#110)")]
    [Tooltip("타이틀로 돌아가기 확인 창 (일시정지 패널 안)")]
    [SerializeField] private GameObject titleConfirm;
    [Tooltip("확인 창: 하던 판을 버리고 타이틀로 돌아가기")]
    [SerializeField] private Button confirmTitleButton;
    [Tooltip("확인 창: 계속 플레이 (확인 창만 닫는다)")]
    [SerializeField] private Button cancelTitleButton;
    [Header("음량")]
    [Tooltip("효과음 음량 (0~1)")]
    [SerializeField] private Slider sfxSlider;
    [Tooltip("BGM 음량 (0~1)")]
    [SerializeField] private Slider bgmSlider;

    private const string RecordLabel = "기록 저장하고 끝내기";
    private const string NoRecordLabel = "저장 없이 끝내기";

    private void Awake()
    {
        pauseButton.onClick.AddListener(OnPauseClicked);
        resumeButton.onClick.AddListener(OnResumeClicked);
        restartButton.onClick.AddListener(OnRestartClicked);
        modeSelectButton.onClick.AddListener(OnModeSelectClicked);
        titleButton.onClick.AddListener(OnTitleClicked);
        closeShopButton.onClick.AddListener(OnCloseShopClicked);
        endRunButton.onClick.AddListener(OnEndRunClicked);
        confirmCloseButton.onClick.AddListener(OnConfirmCloseClicked);
        cancelCloseButton.onClick.AddListener(OnCancelCloseClicked);
        confirmTitleButton.onClick.AddListener(OnConfirmTitleClicked);
        cancelTitleButton.onClick.AddListener(OnCancelTitleClicked);
        sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        bgmSlider.onValueChanged.AddListener(OnBgmChanged);
    }

    private void OnDestroy()
    {
        pauseButton.onClick.RemoveListener(OnPauseClicked);
        resumeButton.onClick.RemoveListener(OnResumeClicked);
        restartButton.onClick.RemoveListener(OnRestartClicked);
        modeSelectButton.onClick.RemoveListener(OnModeSelectClicked);
        titleButton.onClick.RemoveListener(OnTitleClicked);
        closeShopButton.onClick.RemoveListener(OnCloseShopClicked);
        endRunButton.onClick.RemoveListener(OnEndRunClicked);
        confirmCloseButton.onClick.RemoveListener(OnConfirmCloseClicked);
        cancelCloseButton.onClick.RemoveListener(OnCancelCloseClicked);
        confirmTitleButton.onClick.RemoveListener(OnConfirmTitleClicked);
        cancelTitleButton.onClick.RemoveListener(OnCancelTitleClicked);
        sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
        bgmSlider.onValueChanged.RemoveListener(OnBgmChanged);
    }

    private void OnEnable()
    {
        game.StateChanged += OnStateChanged;
        rulebook.OpenChanged += OnRulebookChanged;
        OnStateChanged(game.State);
    }

    private void OnDisable()
    {
        game.StateChanged -= OnStateChanged;
        rulebook.OpenChanged -= OnRulebookChanged;
    }

    private void OnRulebookChanged(bool _) => OnStateChanged(game.State);

    private void OnPauseClicked() => flow.Pause();

    private void OnResumeClicked() => flow.Resume();

    private void OnRestartClicked() => flow.PlayAgain();

    private void OnModeSelectClicked() => flow.ToModeSelect();

    private void OnTitleClicked() => titleConfirm.SetActive(true);

    private void OnConfirmTitleClicked()
    {
        if (flow.ToTitle()) titleConfirm.SetActive(false);
    }

    private void OnCancelTitleClicked() => titleConfirm.SetActive(false);

    private void OnEndRunClicked() => flow.EndRun();

    private void OnCloseShopClicked() => closeShopConfirm.SetActive(true);

    private void OnConfirmCloseClicked()
    {
        if (flow.CloseShop()) closeShopConfirm.SetActive(false);
    }

    private void OnCancelCloseClicked() => closeShopConfirm.SetActive(false);

    private void OnSfxChanged(float value) => SoundVolume.Set(SoundVolume.Channel.Sfx, value);

    private void OnBgmChanged(float value) => SoundVolume.Set(SoundVolume.Channel.Bgm, value);

    private void OnStateChanged(GameManager.GameState state)
    {
        bool paused = state == GameManager.GameState.Paused;
        bool showButton = game.HasStarted && state != GameManager.GameState.GameOver && !paused;
        if (pauseButton.gameObject.activeSelf != showButton) pauseButton.gameObject.SetActive(showButton);
        pauseButton.interactable = state == GameManager.GameState.Playing;
        bool showPanel = paused && !rulebook.IsOpen;
        if (panel.activeSelf != showPanel)
        {
            // 패널을 열 때 저장된 음량으로 맞춘다 (이벤트 없이 값만).
            if (showPanel)
            {
                sfxSlider.SetValueWithoutNotify(SoundVolume.Sfx);
                bgmSlider.SetValueWithoutNotify(SoundVolume.Bgm);
            }
            panel.SetActive(showPanel);
        }
        // 확인 창은 패널을 열 때마다 닫힌 채로 시작한다.
        if (!paused && closeShopConfirm.activeSelf) closeShopConfirm.SetActive(false);
        if (!paused && titleConfirm.activeSelf) titleConfirm.SetActive(false);
        bool shop = game.ReputationEnabled;
        if (closeShopButton.gameObject.activeSelf != shop) closeShopButton.gameObject.SetActive(shop);
        bool classic = game.HasStarted && !shop;
        if (endRunButton.gameObject.activeSelf != classic) endRunButton.gameObject.SetActive(classic);
        if (classic) endRunLabel.text = game.WouldSetRecord ? RecordLabel : NoRecordLabel;
    }
}

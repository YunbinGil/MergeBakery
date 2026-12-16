using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 일시정지 버튼(HUD 오른쪽 위)과 일시정지 패널. Esc로도 일시정지·재개한다 (ScreenFlow).
/// 패널 메뉴: 하던 게임 계속하기 · 다시 시작 · 모드 선택 · 타이틀로 돌아가기, 효과음·BGM 음량 슬라이더.
/// </summary>
/// <remarks>
/// 버튼은 판이 시작된 뒤 게임오버 전까지 보이고, 플레이 중일 때만 누를 수 있다 (판매 중에는 꺼짐). 패널은 Paused일 때만 보인다.
/// 다시 시작·모드 선택·타이틀은 확인 창 없이 하던 판을 버린다 (최고 점수에 반영하지 않음).
/// </remarks>
public class PauseView : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private ScreenFlow flow;
    [SerializeField] private Button pauseButton;
    [Tooltip("일시정지 패널 전체. Paused일 때만 켠다")]
    [SerializeField] private GameObject panel;
    [Tooltip("하던 게임 계속하기")]
    [SerializeField] private Button resumeButton;
    [Tooltip("같은 모드로 처음부터 다시 시작")]
    [SerializeField] private Button restartButton;
    [SerializeField] private Button modeSelectButton;
    [SerializeField] private Button titleButton;
    [Tooltip("효과음 음량 (0~1)")]
    [SerializeField] private Slider sfxSlider;
    [Tooltip("BGM 음량 (0~1)")]
    [SerializeField] private Slider bgmSlider;

    private void Awake()
    {
        pauseButton.onClick.AddListener(OnPauseClicked);
        resumeButton.onClick.AddListener(OnResumeClicked);
        restartButton.onClick.AddListener(OnRestartClicked);
        modeSelectButton.onClick.AddListener(OnModeSelectClicked);
        titleButton.onClick.AddListener(OnTitleClicked);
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
        sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
        bgmSlider.onValueChanged.RemoveListener(OnBgmChanged);
    }

    private void OnEnable()
    {
        game.StateChanged += OnStateChanged;
        OnStateChanged(game.State);
    }

    private void OnDisable() => game.StateChanged -= OnStateChanged;

    private void OnPauseClicked() => flow.Pause();

    private void OnResumeClicked() => flow.Resume();

    private void OnRestartClicked() => flow.PlayAgain();

    private void OnModeSelectClicked() => flow.ToModeSelect();

    private void OnTitleClicked() => flow.ToTitle();

    private void OnSfxChanged(float value) => SoundVolume.Set(SoundVolume.Channel.Sfx, value);

    private void OnBgmChanged(float value) => SoundVolume.Set(SoundVolume.Channel.Bgm, value);

    private void OnStateChanged(GameManager.GameState state)
    {
        bool paused = state == GameManager.GameState.Paused;
        bool showButton = game.HasStarted && state != GameManager.GameState.GameOver && !paused;
        if (pauseButton.gameObject.activeSelf != showButton) pauseButton.gameObject.SetActive(showButton);
        pauseButton.interactable = state == GameManager.GameState.Playing;
        if (panel.activeSelf != paused)
        {
            // 패널을 열 때 저장된 음량으로 맞춘다 (이벤트 없이 값만).
            if (paused)
            {
                sfxSlider.SetValueWithoutNotify(SoundVolume.Sfx);
                bgmSlider.SetValueWithoutNotify(SoundVolume.Bgm);
            }
            panel.SetActive(paused);
        }
    }
}

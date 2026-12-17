using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 타이틀 화면 오른쪽 위 설정 버튼과 설정 창: 효과음·배경음악 음량 슬라이더(<see cref="SoundVolume"/>),
/// 화면 모드 창모드·전체화면 버튼(<see cref="DisplayMode"/>, 고른 쪽에 체크 표시), 닫기 버튼(Esc로도 닫힘).
/// </summary>
/// <remarks>
/// 창은 열 때마다 저장된 값으로 맞춘다. Title이 아닌 상태가 되면 닫힌다.
/// 창이 열려 있는 동안과 Esc로 닫은 그 프레임에는 <see cref="TitleView"/>가 아무 키로 시작하지 않는다 (<see cref="BlocksStartKey"/>).
/// </remarks>
public class SettingsView : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [Tooltip("타이틀 화면의 설정 버튼")]
    [SerializeField] private Button openButton;
    [Tooltip("설정 창 전체 (어두운 덮개 + 창)")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Button closeButton;
    [Tooltip("효과음 음량 (0~1)")]
    [SerializeField] private Slider sfxSlider;
    [Tooltip("BGM 음량 (0~1)")]
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Button windowedButton;
    [SerializeField] private Button fullScreenButton;
    [Tooltip("창모드 버튼의 체크 표시 (고른 쪽만 켠다)")]
    [SerializeField] private GameObject windowedCheck;
    [Tooltip("전체화면 버튼의 체크 표시 (고른 쪽만 켠다)")]
    [SerializeField] private GameObject fullScreenCheck;
    [Tooltip("설정 창을 닫는 키 (Gameplay/Pause, Esc). 켜고 끄는 건 ScreenFlow가 한다")]
    [SerializeField] private InputActionReference closeAction;

    private int closedFrame = -1;

    /// <summary>설정 창이 열려 있는지.</summary>
    public bool IsOpen => panel.activeSelf;

    /// <summary>타이틀의 아무 키 시작을 막을지: 창이 열려 있거나 이번 프레임에 닫혔으면 (닫은 Esc로 시작하지 않게).</summary>
    public bool BlocksStartKey => IsOpen || closedFrame == Time.frameCount;

    private void Awake()
    {
        openButton.onClick.AddListener(Open);
        closeButton.onClick.AddListener(Close);
        sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        bgmSlider.onValueChanged.AddListener(OnBgmChanged);
        windowedButton.onClick.AddListener(OnWindowedClicked);
        fullScreenButton.onClick.AddListener(OnFullScreenClicked);
    }

    private void OnDestroy()
    {
        openButton.onClick.RemoveListener(Open);
        closeButton.onClick.RemoveListener(Close);
        sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
        bgmSlider.onValueChanged.RemoveListener(OnBgmChanged);
        windowedButton.onClick.RemoveListener(OnWindowedClicked);
        fullScreenButton.onClick.RemoveListener(OnFullScreenClicked);
    }

    private void OnEnable()
    {
        game.StateChanged += OnStateChanged;
        closeAction.action.performed += OnClosePerformed;
        OnStateChanged(game.State);
    }

    private void OnDisable()
    {
        game.StateChanged -= OnStateChanged;
        closeAction.action.performed -= OnClosePerformed;
    }

    private void OnClosePerformed(InputAction.CallbackContext _) => Close();

    /// <summary>설정 창을 연다 (Title일 때만). 저장된 음량·화면 모드로 맞춘다.</summary>
    public void Open()
    {
        if (game.State != GameManager.GameState.Title || IsOpen) return;
        sfxSlider.SetValueWithoutNotify(SoundVolume.Sfx);
        bgmSlider.SetValueWithoutNotify(SoundVolume.Bgm);
        ShowDisplayMode(DisplayMode.IsFullScreen);
        panel.SetActive(true);
    }

    public void Close()
    {
        if (!IsOpen) return;
        panel.SetActive(false);
        closedFrame = Time.frameCount;
    }

    private void OnSfxChanged(float value) => SoundVolume.Set(SoundVolume.Channel.Sfx, value);

    private void OnBgmChanged(float value) => SoundVolume.Set(SoundVolume.Channel.Bgm, value);

    private void OnWindowedClicked() => SetDisplayMode(false);

    private void OnFullScreenClicked() => SetDisplayMode(true);

    private void SetDisplayMode(bool fullScreen)
    {
        DisplayMode.SetFullScreen(fullScreen);
        ShowDisplayMode(fullScreen);
    }

    private void ShowDisplayMode(bool fullScreen)
    {
        windowedCheck.SetActive(!fullScreen);
        fullScreenCheck.SetActive(fullScreen);
    }

    private void OnStateChanged(GameManager.GameState state)
    {
        if (state != GameManager.GameState.Title) Close();
    }
}

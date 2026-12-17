using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 타이틀 화면 오른쪽 위 설정 버튼과 설정 창: 효과음·배경음악 음량 슬라이더(<see cref="SoundVolume"/>),
/// 화면 모드 창모드·전체화면 버튼(<see cref="DisplayMode"/>, 고른 쪽에 체크 표시), 창모드 해상도 드롭다운(전체화면일 때는 꺼 둠), 닫기 버튼(Esc로도 닫힘).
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
    [Tooltip("창모드 해상도 드롭다운 (전체화면일 때는 누를 수 없음)")]
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [Tooltip("해상도 드롭다운의 화살표 (누를 수 없으면 흰색)")]
    [SerializeField] private Graphic resolutionArrow;
    [Tooltip("설정 창을 닫는 키 (Gameplay/Pause, Esc). 켜고 끄는 건 ScreenFlow가 한다")]
    [SerializeField] private InputActionReference closeAction;

    private static readonly Color EnabledInk = new Color32(0x3B, 0x30, 0x30, 0xFF);
    private int closedFrame = -1;
    private readonly List<Vector2Int> resolutionOptions = new List<Vector2Int>();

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
        resolutionDropdown.onValueChanged.AddListener(OnResolutionChanged);
    }

    private void OnDestroy()
    {
        openButton.onClick.RemoveListener(Open);
        closeButton.onClick.RemoveListener(Close);
        sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
        bgmSlider.onValueChanged.RemoveListener(OnBgmChanged);
        windowedButton.onClick.RemoveListener(OnWindowedClicked);
        fullScreenButton.onClick.RemoveListener(OnFullScreenClicked);
        resolutionDropdown.onValueChanged.RemoveListener(OnResolutionChanged);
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

    /// <summary>설정 창을 연다 (Title일 때만). 저장된 음량·화면 모드·해상도로 맞춘다.</summary>
    public void Open()
    {
        if (game.State != GameManager.GameState.Title || IsOpen) return;
        sfxSlider.SetValueWithoutNotify(SoundVolume.Sfx);
        bgmSlider.SetValueWithoutNotify(SoundVolume.Bgm);
        FillResolutions();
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
        resolutionDropdown.interactable = !fullScreen;
        // 누를 수 없을 땐 ui_button_disabled(어두운 바탕) 위라 글자·화살표를 흰색으로 (아트 가이드)
        Color ink = fullScreen ? Color.white : EnabledInk;
        resolutionDropdown.captionText.color = ink;
        if (resolutionArrow != null) resolutionArrow.color = ink;
    }

    // 이 모니터에 들어가는 해상도로 목록을 채우고 저장된 값을 고른다 (알림 없이).
    private void FillResolutions()
    {
        resolutionOptions.Clear();
        resolutionOptions.AddRange(DisplayMode.AvailableResolutions());
        var labels = new List<string>(resolutionOptions.Count);
        foreach (var r in resolutionOptions) labels.Add(ResolutionLabel(r));
        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(labels);
        int selected = resolutionOptions.IndexOf(DisplayMode.WindowSize);
        resolutionDropdown.SetValueWithoutNotify(Mathf.Max(selected, 0));
        resolutionDropdown.RefreshShownValue();
    }

    private void OnResolutionChanged(int index)
    {
        if (index < 0 || index >= resolutionOptions.Count) return;
        DisplayMode.SetWindowSize(resolutionOptions[index]);
    }

    /// <summary>드롭다운에 보이는 글: "1920x1080 (16:9)".</summary>
    public static string ResolutionLabel(Vector2Int size)
    {
        float ratio = (float)size.x / size.y;
        string aspect = ratio > 2f ? "21:9" : ratio > 1.7f ? "16:9" : ratio > 1.5f ? "16:10" : "4:3";
        return $"{size.x}x{size.y} ({aspect})";
    }

    private void OnStateChanged(GameManager.GameState state)
    {
        if (state != GameManager.GameState.Title) Close();
    }
}

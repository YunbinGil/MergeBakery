using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 타이틀 화면: 게임 이름과 시작·게임 종료 버튼. 시작 버튼이나 아무 키를 누르면 전환 효과를 거쳐 모드 선택 화면으로 간다.
/// GameManager가 Title일 때만 보인다. 설정 창(SettingsView)이 열려 있으면 아무 키로 시작하지 않는다.
/// </summary>
public class TitleView : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private ScreenFlow flow;
    [Tooltip("타이틀 화면 전체. Title일 때만 켠다")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Button startButton;
    [Tooltip("게임 종료 버튼. 빌드에서는 프로그램을 끝내고, 에디터에서는 Play Mode를 멈춘다")]
    [SerializeField] private Button quitButton;
    [Tooltip("타이틀에서 시작하는 키 (Gameplay/Start, 기본 아무 키)")]
    [SerializeField] private InputActionReference startAction;
    [Tooltip("설정 창이 열려 있는 동안은 키로 시작하지 않는다")]
    [SerializeField] private SettingsView settings;

    private void Awake()
    {
        startButton.onClick.AddListener(OnStart);
        if (quitButton != null) quitButton.onClick.AddListener(OnQuit);
    }

    private void OnDestroy()
    {
        startButton.onClick.RemoveListener(OnStart);
        if (quitButton != null) quitButton.onClick.RemoveListener(OnQuit);
    }

    private void OnEnable()
    {
        game.StateChanged += OnStateChanged;
        startAction.action.performed += OnStartPerformed;
        startAction.action.Enable();
        OnStateChanged(game.State);
    }

    private void OnDisable()
    {
        game.StateChanged -= OnStateChanged;
        startAction.action.performed -= OnStartPerformed;
        startAction.action.Disable();
    }

    private void OnStartPerformed(InputAction.CallbackContext _)
    {
        if (game.State == GameManager.GameState.Title && !settings.BlocksStartKey) OnStart();
    }

    private void OnStart() => flow.ToModeSelect();

    private void OnQuit()
    {
        if (game.State != GameManager.GameState.Title || flow.IsTransitioning) return;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnStateChanged(GameManager.GameState state)
    {
        bool on = state == GameManager.GameState.Title;
        if (panel.activeSelf != on) panel.SetActive(on);
    }
}

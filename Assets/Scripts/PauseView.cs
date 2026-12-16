using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 일시정지 버튼(HUD 오른쪽 위)과 일시정지 패널("일시정지", 재개 버튼). Esc로도 일시정지·재개한다 (ScreenFlow).
/// </summary>
/// <remarks>
/// 버튼은 판이 시작된 뒤 게임오버 전까지 보이고, 플레이 중일 때만 누를 수 있다 (판매 중에는 꺼짐). 패널은 Paused일 때만 보인다.
/// </remarks>
public class PauseView : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private ScreenFlow flow;
    [SerializeField] private Button pauseButton;
    [Tooltip("일시정지 패널 전체. Paused일 때만 켠다")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Button resumeButton;

    private void Awake()
    {
        pauseButton.onClick.AddListener(OnPauseClicked);
        resumeButton.onClick.AddListener(OnResumeClicked);
    }

    private void OnDestroy()
    {
        pauseButton.onClick.RemoveListener(OnPauseClicked);
        resumeButton.onClick.RemoveListener(OnResumeClicked);
    }

    private void OnEnable()
    {
        game.StateChanged += OnStateChanged;
        OnStateChanged(game.State);
    }

    private void OnDisable() => game.StateChanged -= OnStateChanged;

    private void OnPauseClicked() => flow.Pause();

    private void OnResumeClicked() => flow.Resume();

    private void OnStateChanged(GameManager.GameState state)
    {
        bool paused = state == GameManager.GameState.Paused;
        bool showButton = game.HasStarted && state != GameManager.GameState.GameOver && !paused;
        if (pauseButton.gameObject.activeSelf != showButton) pauseButton.gameObject.SetActive(showButton);
        pauseButton.interactable = state == GameManager.GameState.Playing;
        if (panel.activeSelf != paused) panel.SetActive(paused);
    }
}

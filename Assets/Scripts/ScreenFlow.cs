using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 화면 사이 이동: 타이틀 ⇄ 모드 선택 → 플레이 ⇄ 일시정지 → 게임오버(폐점) → 다시 하기 / 모드 선택.
/// 일시정지 중에는 다시 시작·모드 선택·타이틀로 나갈 수도 있다 (하던 판은 버리고 최고 점수에 반영하지 않음).
/// 영업 모드는 일시정지 중 매장 문 닫기로 지금 매출 그대로 폐점할 수 있다 (최고 점수에 반영).
/// 화면이 통째로 바뀌는 이동은 ScreenTransition의 전환 효과를 거친다. 키 입력(R: 다시 하기, Esc: 일시정지·재개, 모드 선택에서 타이틀로)도 여기서 받는다.
/// </summary>
/// <remarks>
/// 판 상태를 바꾸는 일은 GameManager(ShowTitle, ShowModeSelect, StartGame, Restart, Pause, Resume, CloseShop)가 한다. 화면(View)들은 버튼을 이 클래스에 연결한다.
/// 판매 중 Esc는 판매 취소(OrderCardsView)라서, 판매가 끝난 그 프레임의 Esc로는 일시정지하지 않는다.
/// 룰지가 열려 있으면 Esc는 룰지만 닫는다 (플레이 중에 연 룰지면 닫히면서 이어서 플레이).
/// </remarks>
public class ScreenFlow : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [Tooltip("비어 있으면 전환 효과 없이 바로 바꾼다")]
    [SerializeField] private ScreenTransition transition;
    [Tooltip("게임오버(폐점) 화면에서 같은 모드로 다시 하기 (Gameplay/Restart)")]
    [SerializeField] private InputActionReference restartAction;
    [Tooltip("플레이 중 일시정지, 일시정지 중 재개 (Gameplay/Pause)")]
    [SerializeField] private InputActionReference pauseAction;
    [Tooltip("열려 있으면 Esc가 룰지를 먼저 닫는다")]
    [SerializeField] private RulebookView rulebook;
    private GameManager.GameState lastState;
    private int sellingEndedFrame = -1;

    /// <summary>전환 효과가 진행 중인지. 진행 중에는 다른 이동과 키 입력을 받지 않는다.</summary>
    public bool IsTransitioning => transition != null && transition.IsBusy;

    private void OnEnable()
    {
        lastState = game.State;
        game.StateChanged += OnStateChanged;
        restartAction.action.performed += OnRestartPerformed;
        restartAction.action.Enable();
        pauseAction.action.performed += OnPausePerformed;
        pauseAction.action.Enable();
    }

    private void OnDisable()
    {
        game.StateChanged -= OnStateChanged;
        restartAction.action.performed -= OnRestartPerformed;
        restartAction.action.Disable();
        pauseAction.action.performed -= OnPausePerformed;
        pauseAction.action.Disable();
    }

    /// <summary>타이틀, 게임오버(폐점) 화면 또는 일시정지 중에 모드 선택 화면으로 간다. 일시정지 중이면 하던 판을 버린다.</summary>
    public bool ToModeSelect()
    {
        var state = game.State;
        if (state != GameManager.GameState.Title && state != GameManager.GameState.GameOver && state != GameManager.GameState.Paused) return false;
        return Go(game.ShowModeSelect);
    }

    /// <summary>모드 선택 화면에서, 또는 일시정지 중에 하던 판을 버리고 타이틀 화면으로 간다.</summary>
    public bool ToTitle()
    {
        if (game.State != GameManager.GameState.Paused && game.State != GameManager.GameState.Ready) return false;
        return Go(game.ShowTitle);
    }

    /// <summary>모드 선택 화면에서 그 모드로 한 판을 시작한다.</summary>
    public bool StartMode(RuleSet rules)
    {
        if (game.State != GameManager.GameState.Ready) return false;
        return Go(() => game.StartGame(rules));
    }

    /// <summary>게임오버(폐점) 화면 또는 일시정지 중에 같은 모드로 다시 한다. 일시정지 중이면 하던 판을 버린다.</summary>
    public bool PlayAgain()
    {
        var state = game.State;
        if (state != GameManager.GameState.GameOver && state != GameManager.GameState.Paused) return false;
        return Go(game.Restart);
    }

    /// <summary>플레이 중이면 일시정지한다. 일시정지 패널은 겹쳐 뜨는 화면이라 전환 효과 대신 패널이 서서히 나타난다.</summary>
    public bool Pause() => !IsTransitioning && game.Pause();

    /// <summary>일시정지를 풀고 이어서 플레이한다.</summary>
    public bool Resume() => !IsTransitioning && game.Resume();

    /// <summary>
    /// 영업 모드 일시정지 중에 매장 문을 닫는다: 지금 매출 그대로 폐점하고 최고 점수에 반영한다.
    /// 하트 소진 폐점과 같이 화면 전환 없이 폐점 패널이 뜬다.
    /// </summary>
    public bool CloseShop() => !IsTransitioning && game.CloseShop();

    /// <summary>클래식 모드 일시정지 중에 죽기 전에 판을 끝낸다: 신기록이면 저장하고, 아니면 저장 없이 결과 화면으로 간다.</summary>
    public bool EndRun() => !IsTransitioning && game.EndRun();

    private bool Go(Action change)
    {
        if (IsTransitioning) return false;
        if (transition != null) return transition.Play(change);
        change();
        return true;
    }

    // R은 게임오버(폐점) 화면에서만 다시 하기다. 일시정지 중에는 버튼으로만 다시 시작한다 (실수로 판을 버리지 않게).
    private void OnRestartPerformed(InputAction.CallbackContext _)
    {
        if (game.State == GameManager.GameState.GameOver) PlayAgain();
    }

    private void OnPausePerformed(InputAction.CallbackContext _)
    {
        if (IsTransitioning) return;
        if (rulebook != null && rulebook.IsOpen) rulebook.Close();
        else if (game.State == GameManager.GameState.Ready) ToTitle();
        else if (game.IsPaused) Resume();
        else if (game.IsPlaying && Time.frameCount != sellingEndedFrame) Pause();
    }

    private void OnStateChanged(GameManager.GameState state)
    {
        // 판매·앞발 드래그 중 Esc는 각자 취소로 쓰므로, 그 프레임의 Esc로는 일시정지하지 않는다.
        bool wasEscScoped = lastState == GameManager.GameState.Selling || lastState == GameManager.GameState.Dragging;
        if (wasEscScoped && state != lastState)
            sellingEndedFrame = Time.frameCount;
        lastState = state;
    }
}

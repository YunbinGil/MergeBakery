using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 위기 이벤트 "오븐 고장" (#90, 규칙 세트에서 켠다: 클래식·영업). 고장 → 반죽 소나기 → 쿠키로 수리(온도 맞추기) 흐름을 맡는다.
/// 오븐 표시는 <see cref="OvenView"/>, 알림은 <see cref="EventAnnouncer"/>, 시간은 <see cref="EventTimers"/>(게임 시간)를 쓴다.
/// </summary>
/// <remarks>
/// 고장은 판 시작(수리) 뒤 BreakdownMin~MaxDelay초 사이 무작위로 한 번 난다. 고장 중에는 다시 나지 않고 저절로 고쳐지지 않는다.
/// 고장 중: 반죽 굽기·반죽끼리 머지 정지(<see cref="GameManager.SetBakingHalted"/>, 반죽 드롭은 계속),
/// 오븐 말풍선은 쿠키 그림 + "DRAG", 판의 쿠키는 외곽선이 빛난다 (<see cref="GameManager.SetDragFilter"/>).
/// 쿠키를 앞발로 오븐에 넣으면 온도 맞추기(<see cref="OvenTempGame"/>, 시간 정지): 성공하면 수리, 실패하면 쿠키가 타서 없어지고 다시 쿠키부터.
/// 못 고치고 ShowerDelay초가 지나면 판 위쪽에 반죽 ShowerCount개가 가로 한 줄로 쏟아지고, 이후 ShowerInterval초마다 반복한다.
/// 소나기 반죽은 그을린 색이고 굽기·머지가 없다. 수리하는 순간 소나기 반죽만 사라지고 일반 반죽은 남아 다시 굽기 시작한다.
/// 수치는 모두 규칙 세트(RuleSet 인스펙터)에 있다. 앞발 드래그 필터는 고장 동안만 이 이벤트가 쥔다.
/// </remarks>
public class OvenBreakdown : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private OvenView oven;
    [SerializeField] private EventAnnouncer announcer;
    [SerializeField] private OvenTempGame tempGame;

    [Header("소나기 반죽이 생기는 줄 (월드, 컨테이너 안쪽)")]
    [Tooltip("Dropper의 드롭 범위와 같게 둔다")]
    [SerializeField] private float minX = -3.5f;
    [SerializeField] private float maxX = 3.5f;
    [Tooltip("판 위쪽 (Dropper의 드롭 높이)")]
    [SerializeField] private float spawnY = 4.3f;

    private int breakTimer;
    private int showerTimer;

    /// <summary>지금 오븐이 고장 난 상태인지.</summary>
    public bool IsBroken { get; private set; }
    /// <summary>이번 판에서 고장 중 쏟아진 소나기 횟수 (고장이 새로 나면 0부터).</summary>
    public int ShowerCountThisBreak { get; private set; }
    /// <summary>이번 판의 규칙이 오븐 고장을 켰는지.</summary>
    public bool IsEnabledByRules => game != null && game.Rules != null && game.Rules.OvenBreakdown;
    /// <summary>다음 고장까지 남은 게임 시간(초). 걸려 있지 않으면 -1.</summary>
    public float SecondsUntilBreak => game.Timers.RemainingOf(breakTimer);
    /// <summary>다음 소나기까지 남은 게임 시간(초). 걸려 있지 않으면 -1.</summary>
    public float SecondsUntilShower => game.Timers.RemainingOf(showerTimer);

    private void OnEnable()
    {
        if (game == null) return;
        game.Restarted += OnRestarted;
        game.PieceDragEnded += OnPieceDragEnded;
    }

    private void OnDisable()
    {
        if (game == null) return;
        game.Restarted -= OnRestarted;
        game.PieceDragEnded -= OnPieceDragEnded;
        if (tempGame != null) tempGame.Cancel();
    }

    /// <summary>이 조각을 앞발로 집어 오븐에 넣어 수리할 수 있는지: 고장 중이고 수리 단계(쿠키)의 일반 조각.</summary>
    public bool IsRepairable(Piece piece) =>
        IsBroken && piece != null && piece.Kind == PieceKind.Normal && piece.Tier == game.Rules.RepairTier;

    /// <summary>
    /// 오븐을 고장 낸다 (무작위 발생 시각에 불리고, 테스트·스크립트용으로도 쓴다). 이미 고장 중이거나 플레이 중이 아니면 false.
    /// 알림 "오븐 고장!"(펑·카메라 흔들림), 굽기·머지 정지, 말풍선, 소나기 예약.
    /// </summary>
    public bool Break()
    {
        if (IsBroken || !IsEnabledByRules || !game.IsPlaying) return false;

        IsBroken = true;
        ShowerCountThisBreak = 0;
        game.Timers.Cancel(breakTimer);
        game.SetBakingHalted(true);
        game.SetDragFilter(IsRepairable);
        oven.SetState(OvenState.Broken);
        oven.SetBubbleContent(game.Config.Get(game.Rules.RepairTier).sprite, "DRAG");
        showerTimer = game.Timers.Every(game.Rules.ShowerInterval, game.Rules.ShowerDelay, () => Shower());
        announcer.Announce(EventAlert.OvenBroken);
        return true;
    }

    /// <summary>
    /// 오븐을 고친다 (온도 맞추기에 성공하면 불리고, 테스트·스크립트용으로도 쓴다). 고장 중이 아니면 false.
    /// 소나기 반죽만 사라지고 굽기·머지가 돌아오며, 알림 "오븐 수리 완료!"(띵). 다음 고장이 예약된다.
    /// </summary>
    public bool Repair()
    {
        if (!IsBroken) return false;

        IsBroken = false;
        game.Timers.Cancel(showerTimer);
        game.SetBakingHalted(false);
        game.SetDragFilter(null);
        game.ClearDebris();
        oven.SetState(OvenState.Normal);
        announcer.Announce(EventAlert.OvenRepaired);
        ScheduleBreak();
        return true;
    }

    /// <summary>
    /// 반죽 소나기를 한 번 쏟는다 (고장 중 타이머가 부르고, 테스트·스크립트용으로도 쓴다). 고장 중이 아니면 false.
    /// 판 위쪽에 가로 한 줄로 ShowerCount개가 생겨 한꺼번에 떨어진다. 알림 "반죽이 쏟아져요!"(우르르·카메라 흔들림).
    /// </summary>
    public bool Shower()
    {
        if (!IsBroken || !game.IsPlaying) return false;

        var rules = game.Rules;
        int count = rules.ShowerCount;
        float r = game.Config.RadiusOf(DropSpec.Dough);
        float left = minX + r, right = maxX - r;
        var positions = new List<Vector2>(count);
        for (int i = 0; i < count; i++)
        {
            float k = count == 1 ? 0.5f : (float)i / (count - 1);
            positions.Add(new Vector2(Mathf.Lerp(left, right, k), spawnY));
        }
        game.SpawnDebris(positions, rules.ShowerTint);
        ShowerCountThisBreak++;
        announcer.Announce(EventAlert.DoughShower);
        return true;
    }

    private void OnRestarted()
    {
        IsBroken = false;
        ShowerCountThisBreak = 0;
        breakTimer = showerTimer = 0;
        if (tempGame != null) tempGame.Cancel();
        if (IsEnabledByRules) ScheduleBreak();
    }

    private void ScheduleBreak()
    {
        var rules = game.Rules;
        breakTimer = game.Timers.After(Random.Range(rules.BreakdownMinDelay, rules.BreakdownMaxDelay), () => Break());
    }

    // 앞발로 쿠키를 오븐에 넣었다: 온도 맞추기를 연다 (시간은 다시 멈춘다).
    private void OnPieceDragEnded(Piece piece, bool inOven)
    {
        if (!inOven || !IsRepairable(piece)) return;
        if (!game.BeginMinigame()) return;
        tempGame.Begin(game.Rules.NeedlePeriod, game.Rules.NeedleGreenRatio, OnTempGameDone);
    }

    private void OnTempGameDone(bool success)
    {
        game.EndMinigame();
        if (success) Repair();
        // 실패하면 쿠키는 이미 사라졌다. 오븐은 그대로 고장이라 다시 쿠키부터 시작한다.
    }
}

// Play Mode (#90): 오븐 고장과 반죽 소나기. 클래식·영업 모드 모두에서 확인한다.
// 고장 시점(60~90초)·굽기/반죽 머지 정지·말풍선+쿠키 발광·온도 맞추기(성공/실패)·소나기(10개 한 줄·반복·굽기/머지 없음)·수리 후 복구.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var log = new System.Text.StringBuilder();
int fails = 0;
void Check(bool ok, string what) { if (!ok) fails++; log.Append(ok ? "OK " : "FAIL ").Append(what).Append("; "); }
async System.Threading.Tasks.Task Real(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }

var game = Object.FindFirstObjectByType<GameManager>();
var ctrl = Object.FindFirstObjectByType<PieceDragController>();
var oven = Object.FindFirstObjectByType<OvenView>(FindObjectsInactive.Include);
var ob = Object.FindFirstObjectByType<OvenBreakdown>(FindObjectsInactive.Include);
var temp = Object.FindFirstObjectByType<OvenTempGame>(FindObjectsInactive.Include);
Check(ctrl && oven && ob && temp, "연결");

foreach (var path in new[] { "Assets/Settings/ClassicRuleSet.asset", "Assets/Settings/ShopRuleSet.asset" })
{
    var rules = AssetDatabase.LoadAssetAtPath<RuleSet>(path);
    string tag = rules.name + ": ";
    Check(rules.OvenBreakdown, tag + "오븐 고장 켜짐");
    game.StartGame(rules);
    await Real(0.3f);
    Check(game.IsPlaying && !ob.IsBroken, tag + "시작, 아직 정상");
    float until = ob.SecondsUntilBreak;
    Check(until >= rules.BreakdownMinDelay - 1f && until <= rules.BreakdownMaxDelay + 0.01f, tag + $"고장까지 {until:0.0}초 (규칙 세트 범위)");

    // 정상일 때 반죽 굽기는 흐른다
    var d0 = game.SpawnPiece(DropSpec.Dough, new Vector2(-2f, -4.3f));
    float r0 = d0.BakeRemaining;
    await Real(0.6f);
    Check(d0.BakeRemaining < r0, tag + "정상: 굽기 진행");

    // ── 고장 ──
    Check(ob.Break() && ob.IsBroken && game.BakingHalted, tag + "고장 + 굽기 정지");
    Check(!ob.Break(), tag + "고장 중 재발생 없음");
    Check(oven.State == OvenState.Broken && oven.IsBubbleShown && oven.BubbleText == "DRAG", tag + "검은 연기 + 말풍선 DRAG");
    float r1 = d0.BakeRemaining;
    await Real(0.6f);
    Check(Mathf.Approximately(d0.BakeRemaining, r1), tag + "고장: 굽기 타이머 정지");
    var d1 = game.SpawnPiece(DropSpec.Dough, new Vector2(2.5f, -4.3f));
    game.RequestMerge(d0, d1);
    await Real(0.8f);
    Check(d0 != null && d1 != null && !d0.IsMerging && !d1.IsMerging, tag + "고장: 반죽끼리 머지 안 됨");

    // 쿠키가 없으면 수리 불가 / 새 쿠키는 바로 집을 수 있음
    Piece cookieOf() => game.Pieces.Count > 0 ? System.Linq.Enumerable.FirstOrDefault(game.Pieces, p => p.Kind == PieceKind.Normal && p.Tier == game.Rules.RepairTier) : null;
    Check(cookieOf() == null && !game.CanGrab(d0), tag + "쿠키 없으면 집을 것이 없음 (반죽은 못 집음)");
    var c1 = game.SpawnPiece(game.Rules.RepairTier, new Vector2(1.5f, -4.4f));
    await Real(0.3f);
    Check(game.CanGrab(c1) && c1.CurrentGlow == Piece.SellGlow.Selectable, tag + "새 쿠키는 바로 집을 수 있고 빛남");

    // ── 온도 맞추기: 실패 ──
    Check(ctrl.Grab(c1, c1.Body.position), tag + "쿠키 집기");
    await Real(0.3f);
    Check(ctrl.Release(true), tag + "오븐에 놓기");
    await Wait.Until(() => game.IsMinigame && temp.IsRunning, 5000);
    Check(game.IsMinigame && Time.timeScale == 0f && temp.IsRunning, tag + "온도 맞추기: 시간 정지");
    var green = temp.GreenRange;
    Check(Mathf.Approximately(green.y - green.x, game.Rules.NeedleGreenRatio), tag + $"초록 구간 {(green.y - green.x):0.00}");
    float t0 = temp.NeedleValue;
    await Real(0.25f);
    Check(temp.NeedleValue != t0, tag + "바늘이 움직임");
    await Wait.Until(() => temp.NeedleValue < green.x - 0.05f || temp.NeedleValue > green.y + 0.05f, 5000);
    temp.Stop();
    await Real(1.0f);
    Check(game.IsPlaying && ob.IsBroken && game.BakingHalted, tag + "실패: 오븐은 그대로 고장, 시간은 다시 흐름");

    // ── 반죽 소나기 ──
    int before = game.Pieces.Count;
    Check(ob.Shower(), tag + "소나기");
    var debris = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Where(game.Pieces, p => p.IsDebris));
    Check(debris.Count == game.Rules.ShowerCount && game.Pieces.Count == before + debris.Count, tag + $"그을린 반죽 {debris.Count}개");
    float y0 = debris[0].transform.position.y;
    bool oneRow = true; foreach (var p in debris) if (Mathf.Abs(p.transform.position.y - y0) > 0.3f) oneRow = false;
    Check(oneRow, tag + "가로 한 줄에서 생김");
    float rd = debris[0].BakeRemaining;
    await Real(0.6f);
    Check(Mathf.Approximately(debris[0].BakeRemaining, rd) && debris[0].IsDebris, tag + "소나기 반죽은 굽지 않음");
    game.RequestMerge(debris[0], debris[1]);
    await Real(0.5f);
    Check(!debris[0].IsMerging, tag + "소나기 반죽은 머지 안 됨");
    Check(ob.SecondsUntilShower > 0f && ob.SecondsUntilShower <= game.Rules.ShowerInterval, tag + $"다음 소나기 {ob.SecondsUntilShower:0.0}초 뒤 (반복)");

    // ── 온도 맞추기: 성공 ──
    var c2 = game.SpawnPiece(game.Rules.RepairTier, new Vector2(1.5f, -4.4f));
    await Real(0.3f);
    Check(ctrl.Grab(c2, c2.Body.position), tag + "다시 쿠키 집기");
    await Real(0.2f);
    ctrl.Release(true);
    await Wait.Until(() => game.IsMinigame && temp.IsRunning, 5000);
    await Wait.Until(() => temp.NeedleValue > temp.GreenRange.x + 0.03f && temp.NeedleValue < temp.GreenRange.y - 0.03f, 5000);
    temp.Stop();
    await Real(1.0f);
    Check(!ob.IsBroken && !game.BakingHalted && game.IsPlaying, tag + "성공: 수리 완료, 굽기 재개");
    Check(oven.State == OvenState.Normal && !oven.IsBubbleShown, tag + "오븐 평소로");
    Check(!System.Linq.Enumerable.Any(game.Pieces, p => p.IsDebris), tag + "소나기 반죽만 사라짐");
    Check(d0 != null && game.Pieces.Contains(d0) && !d0.IsDebris, tag + "일반 반죽은 남음");
    float r2 = d0.BakeRemaining;
    await Real(0.6f);
    Check(d0 == null || d0.BakeRemaining < r2, tag + "수리 후 굽기 다시 진행");
    float next = ob.SecondsUntilBreak;
    Check(next >= rules.BreakdownMinDelay - 1f && next <= rules.BreakdownMaxDelay + 0.01f, tag + $"수리 후 다시 {next:0.0}초 뒤 고장 예약");
    await Real(0.3f);
}
game.Restart();
await Real(0.3f);
Check(!ob.IsBroken && !game.BakingHalted, "다시 시작하면 고장 상태 정리");
// ── 고장 중 반죽 확률 절반 ──
{
    var classic = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ClassicRuleSet.asset");
    Check(Mathf.Approximately(classic.BrokenDoughChanceScale, 0.5f), "고장 중 반죽 확률 배율 0.5");
    var pk = new DropPicker(game.Config, classic);
    int Count(float scale) { pk.DoughChanceScale = scale; pk.Reset(); int n = 0; for (int i = 0; i < 20000; i++) if (pk.Pick().Kind == PieceKind.Dough) n++; return n; }
    int full = Count(1f), half = Count(classic.BrokenDoughChanceScale);
    Check(half < full * 0.65f && half > full * 0.35f, $"반죽 {full} → 고장 중 {half}회 (20000번 중, 대략 절반)");
}
return (fails == 0 ? "PASS " : $"FAIL({fails}) ") + log;

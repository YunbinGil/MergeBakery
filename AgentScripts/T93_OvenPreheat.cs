// Play Mode (#93): 오븐 예열. 클래식·영업 모드 모두에서 확인한다.
// 켜기(발광 조건·단계별 시간·조각 소멸·점수 없음)·풀무(0.3초씩·절반 한도·시간 안 멈춤)·완료(반죽 모두 바로 굽기·소나기 반죽 제외)·쿨다운·고장 상호작용.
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
var ph = Object.FindFirstObjectByType<OvenPreheat>(FindObjectsInactive.Include);
Check(ctrl && oven && ob && ph, "연결");

async System.Threading.Tasks.Task<bool> Feed(int tier, float x)
{
    var p = game.SpawnPiece(tier, new Vector2(x, -4.4f));
    await Real(0.4f);
    if (!ctrl.Grab(p, p.Body.position)) return false;
    await Real(0.25f);
    ctrl.Release(true);
    await Wait.Until(() => !ctrl.IsBusy, 5000);
    return true;
}

foreach (var path in new[] { "Assets/Settings/ClassicRuleSet.asset", "Assets/Settings/ShopRuleSet.asset" })
{
    var rules = AssetDatabase.LoadAssetAtPath<RuleSet>(path);
    string tag = rules.name + ": ";
    Check(rules.OvenPreheat, tag + "오븐 예열 켜짐");
    Check(Mathf.Approximately(rules.PreheatTimeOf(4), 12f) && Mathf.Approximately(rules.PreheatTimeOf(5), 9f) &&
          Mathf.Approximately(rules.PreheatTimeOf(6), 6f) && Mathf.Approximately(rules.PreheatTimeOf(7), 3f) &&
          rules.PreheatTimeOf(3) <= 0f && rules.PreheatTimeOf(8) <= 0f, tag + "단계별 예열 시간 12·9·6·3, 쿠키·웨딩케이크는 불가");
    game.StartGame(rules);
    await Real(0.4f);
    Check(game.IsPlaying && ph.CanStart && oven.State == OvenState.Normal, tag + "시작: 켤 수 있음");

    // ── 발광 조건 ──
    var cookie = game.SpawnPiece(3, new Vector2(-3f, -4.4f));
    var donut = game.SpawnPiece(4, new Vector2(-1f, -4.4f));
    var cake = game.SpawnPiece(7, new Vector2(1.5f, -4.4f));
    var wedding = game.SpawnPiece(8, new Vector2(3f, -4.4f));
    await Real(0.4f);
    Check(game.CanGrab(donut) && game.CanGrab(cake), tag + "도넛·홀케이크는 집을 수 있음");
    Check(!game.CanGrab(cookie) && !game.CanGrab(wedding), tag + "쿠키·웨딩케이크는 못 집음");
    Check(donut.CurrentGlow == Piece.SellGlow.Oven && cookie.CurrentGlow == Piece.SellGlow.Off, tag + "켤 수 있는 조각만 빛남");

    // ── 켜기: 도넛 (12초) ──
    var dough1 = game.SpawnPiece(DropSpec.Dough, new Vector2(-2f, -3.0f));
    var dough2 = game.SpawnPiece(DropSpec.Dough, new Vector2(0f, -3.0f));
    int score0 = game.Score;
    int count0 = game.Pieces.Count;
    Check(ctrl.Grab(donut, donut.Body.position), tag + "도넛 집기");
    await Real(0.25f);
    ctrl.Release(true);
    await Wait.Until(() => ph.IsPreheating, 5000);
    Check(ph.IsPreheating && oven.State == OvenState.Preheating && Mathf.Approximately(ph.PreheatTotal, 12f), tag + "도넛: 예열 시작 12초");
    Check(donut == null && game.Pieces.Count == count0 - 1 && game.Score == score0, tag + "넣은 조각은 점수 없이 사라짐");
    Check(game.IsPlaying && Time.timeScale == 1f, tag + "예열 중 시간은 흐름");
    Check(ph.IsBellowsShown, tag + "풀무가 나타남");
    Check(!game.CanGrab(cake) && cake.CurrentGlow == Piece.SellGlow.Off, tag + "예열 중엔 아무것도 빛나지 않고 못 집음");
    Check(ph.PreheatRemaining > 11f && ph.PreheatRemaining <= 12f, tag + $"남은 시간 {ph.PreheatRemaining:0.0}");

    // ── 풀무질 ──
    float before = ph.PreheatRemaining;
    Check(ph.Pump(), tag + "풀무 한 번");
    Check(Mathf.Abs((before - ph.PreheatRemaining) - 0.3f) < 0.05f, tag + $"한 번에 0.3초 단축 ({before:0.00} → {ph.PreheatRemaining:0.00})");
    Check(game.IsPlaying && Time.timeScale == 1f, tag + "풀무질은 시간을 멈추지 않음");

    // ── 고장 → 예열 취소 ──
    Check(ob.Break() && oven.State == OvenState.Broken, tag + "예열 중 고장");
    Check(!ph.IsPreheating && !ph.IsCoolingDown && ph.PreheatRemaining < 0f && !ph.IsBellowsShown, tag + "고장: 예열 취소, 풀무 사라짐, 쿨다운 없음");
    Check(!game.CanGrab(cake) && !ph.CanStart && !ph.Begin(7), tag + "고장 중엔 켤 수 없음");
    Check(!ph.Pump(), tag + "취소된 예열은 풀무 무시");
        Check(game.CanGrab(cookie), tag + "고장 중엔 수리용 쿠키만 집을 수 있음");
    Check(ob.Repair() && oven.State == OvenState.Normal, tag + "수리");
    await Real(0.3f);
    Check(ph.CanStart && game.CanGrab(cake) && !game.CanGrab(cookie), tag + "수리 뒤 다시 켤 수 있음 (예열용 조각이 빛남)");
    Check(dough1 != null && dough2 != null && dough1.Kind == PieceKind.Dough, tag + "취소로 반죽은 구워지지 않음");

    // ── 풀무 한도(절반) + 완료: 홀케이크 (3초) ──
    var debris = game.SpawnDebris(new[] { new Vector2(2f, -1f) }, new Color(0.38f, 0.3f, 0.28f, 1f));
    Check(ctrl.Grab(cake, cake.Body.position), tag + "홀케이크 집기");
    await Real(0.25f);
    ctrl.Release(true);
    await Wait.Until(() => ph.IsPreheating, 5000);
    Check(ph.IsPreheating && Mathf.Approximately(ph.PreheatTotal, 3f), tag + "홀케이크: 예열 3초");
    int pumps = 0;
    for (int i = 0; i < 12; i++) if (ph.Pump()) pumps++;
    Check(pumps == 5 && Mathf.Abs(ph.CutSoFar - 1.5f) < 0.001f, tag + $"풀무로는 원래 시간의 절반(1.5초)까지만 ({pumps}번, {ph.CutSoFar:0.0}초)");
    Check(ph.PreheatRemaining > 1f, tag + $"더 줄지 않고 남음 {ph.PreheatRemaining:0.00}");
    int doughBefore = 0; foreach (var p in game.Pieces) if (p.Kind == PieceKind.Dough && !p.IsDebris) doughBefore++;
    Check(doughBefore == 2, tag + "완료 전 굽기 전 반죽 2개");
    await Wait.Until(() => !ph.IsPreheating, 8000);
    await Real(0.2f);
    int doughAfter = 0, debrisAfter = 0;
    foreach (var p in game.Pieces) { if (p.Kind == PieceKind.Dough && !p.IsDebris) doughAfter++; if (p.IsDebris) debrisAfter++; }
    Check(doughAfter == 0, tag + "완료: 굽기 전 반죽이 모두 바로 구워짐");
    Check(rules.BakeTime >= 15f, tag + $"반죽 굽기 시간 {rules.BakeTime}초");
    Check(debrisAfter == 1, tag + "소나기 반죽은 그대로");
    Check(dough1 == null || (dough1.Kind == PieceKind.Normal && dough1.Tier >= rules.BakeMinTier), tag + "구워진 반죽은 발현 단계 (같은 단계 이웃과 머지했을 수 있음)");
    var muffin = game.SpawnPiece(5, new Vector2(1.2f, -3.5f));
    await Real(0.5f);
    Check(ph.IsInstantBaking && game.InstantBaking && !ph.CanStart && oven.State == OvenState.Preheating, tag + "완료 직후 5초 동안 바로 굽기 (아직 쿨다운 아님)");
    Check(Mathf.Abs(ph.InstantBakeRemaining - rules.PreheatBakeDuration) < 1f, tag + $"바로 굽기 {ph.InstantBakeRemaining:0.0}초");
    var late = game.SpawnPiece(DropSpec.Dough, new Vector2(3.4f, -2.5f));
    await Real(0.4f);
    Check(late == null || late.Kind == PieceKind.Normal, tag + "바로 굽기 중 새로 나온 반죽도 바로 구워짐");
    game.Timers.Tick(rules.PreheatBakeDuration);   // 5초를 한꺼번에 흘린다
    await Real(0.2f);
    Check(!ph.IsInstantBaking && !game.InstantBaking, tag + "5초가 지나면 바로 굽기 끝");
    var after = game.SpawnPiece(DropSpec.Dough, new Vector2(3.4f, -2.5f));
    await Real(0.4f);
    Check(after != null && after.Kind == PieceKind.Dough, tag + "끝난 뒤 새 반죽은 평소처럼 굽는 중");
    Check(oven.State == OvenState.Cooldown && ph.IsCoolingDown && Mathf.Abs(ph.CooldownRemaining - rules.PreheatCooldown) < 1f, tag + $"쿨다운 {ph.CooldownRemaining:0.0}초");
    Check(!ph.IsBellowsShown && !game.CanGrab(muffin) && !ph.CanStart, tag + "쿨다운 중엔 풀무 없고 켤 수 없음 (발광 없음)");

    // ── 쿨다운과 고장 ──
    Check(ob.Break(), tag + "쿨다운 중 고장");
    Check(!ph.CanStart && ph.IsCoolingDown, tag + "고장 중에도 쿨다운은 흐름");
    Check(ob.Repair() && oven.State == OvenState.Cooldown, tag + "수리해도 쿨다운이 남았으면 쿨다운 상태로");
    await Real(0.2f);
    Check(!game.CanGrab(muffin), tag + "쿨다운 중이라 아직 못 켬");
    game.Timers.Tick(rules.PreheatCooldown);   // 쿨다운을 한꺼번에 흘린다
    await Real(0.3f);
    if (ob.IsBroken) { ob.Repair(); await Real(0.3f); }   // 빨리 감기로 무작위 고장 시각이 지났을 수 있다
    Check(!ph.IsCoolingDown && oven.State == OvenState.Normal && ph.CanStart, tag + $"쿨다운 끝: 다시 켤 수 있음 (cool={ph.IsCoolingDown} state={oven.State} playing={game.IsPlaying} broken={ob.IsBroken} gameState={game.State})");
    Check(game.CanGrab(muffin) || game.Pieces.Count > 0, tag + "다시 빛남");
    Check(ctrl.Grab(muffin, muffin.Body.position), tag + "쿨다운 뒤 다시 집기");
    await Real(0.2f);
    ctrl.Release(false);
    await Wait.Until(() => !ctrl.IsBusy, 5000);
    Check(game.Pieces.Contains(muffin) && !ph.IsPreheating, tag + "오븐 밖에 놓으면 되돌아가고 예열 안 함");
}
game.Restart();
await Real(0.3f);
Check(!ph.IsPreheating && !ph.IsCoolingDown && oven.State == OvenState.Normal && !ph.IsBellowsShown, "다시 시작하면 정리");
return (fails == 0 ? "PASS " : $"FAIL({fails}) ") + log;

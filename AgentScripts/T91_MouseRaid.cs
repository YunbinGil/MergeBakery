// Play Mode (#91): 생쥐 출몰. 클래식·영업 모드 모두에서 확인한다.
// 발생 간격(45~75초 예약)·대상 고르기(가장 높은 단계, 같으면 가장자리에 가까운 것, 반죽·휘핑크림·소나기 반죽 제외)·건너뛰기·
// 달려옴→끌기(조각이 판 목록·물리에서 빠짐)·일시정지 중 정지·쫓아내기(조각이 그 자리에 남음)·놓침(조각 소멸, 점수·하트 그대로)·클릭 판정·다시 시작 정리.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var log = new System.Text.StringBuilder();
int fails = 0;
void Check(bool ok, string what) { if (!ok) fails++; log.Append(ok ? "OK " : "FAIL ").Append(what).Append("; "); }
async System.Threading.Tasks.Task Real(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }

var game = Object.FindFirstObjectByType<GameManager>();
var mouse = Object.FindFirstObjectByType<MouseRaid>(FindObjectsInactive.Include);
var announcer = Object.FindFirstObjectByType<EventAnnouncer>(FindObjectsInactive.Include);
Check(mouse && announcer, "연결");

foreach (var path in new[] { "Assets/Settings/ClassicRuleSet.asset", "Assets/Settings/ShopRuleSet.asset" })
{
    var rules = AssetDatabase.LoadAssetAtPath<RuleSet>(path);
    string tag = rules.name + ": ";
    game.StartGame(rules);
    await Real(0.3f);
    Check(mouse.IsEnabledByRules && mouse.Phase == MouseRaid.MousePhase.Idle, tag + "규칙이 켜져 있고 처음엔 생쥐 없음");
    float until = mouse.SecondsUntilRaid;
    Check(until >= 44.5f && until <= 75f, tag + $"45~75초 사이 예약 ({until:F1}초)");

    // ── 대상이 없으면 건너뜀 ──
    Check(!mouse.Appear() && mouse.Phase == MouseRaid.MousePhase.Idle, tag + "조각이 없으면 건너뜀");
    game.SpawnPiece(DropSpec.Dough, new Vector2(0f, -4.4f));
    game.SpawnPiece(DropSpec.WhipCream, new Vector2(-2.5f, -4.4f));
    game.SpawnDebris(new[] { new Vector2(2.5f, 4.3f) }, Color.gray);
    await Real(0.6f);
    Check(mouse.PickTarget() == null && !mouse.Appear(), tag + "반죽·휘핑크림·소나기 반죽만 있으면 대상 없음");
    Check(!announcer.IsShowing, tag + "건너뛴 회차는 알림도 없음");
    game.Restart();
    await Real(0.3f);

    // ── 대상 고르기 ──
    var cookie = game.SpawnPiece(3, new Vector2(0f, -4.4f));
    var pieNear = game.SpawnPiece(6, new Vector2(-2.6f, -4.0f));   // 왼쪽 벽 가까이
    var pieFar = game.SpawnPiece(6, new Vector2(1.2f, -4.0f));
    var dough = game.SpawnPiece(DropSpec.Dough, new Vector2(3.0f, -4.4f));
    await Real(1.0f);
    Check(mouse.PickTarget() != null && mouse.PickTarget().Tier == 6, tag + "가장 높은 단계(파이)를 고름");
    float edgeNear = Mathf.Abs(pieNear.Body.position.x), edgeFar = Mathf.Abs(pieFar.Body.position.x);
    var expected = edgeNear >= edgeFar ? pieNear : pieFar;
    Check(mouse.PickTarget() == expected, tag + "같은 단계면 가장자리에 가까운 쪽");
    var cake = game.SpawnPiece(8, new Vector2(0f, -3.5f));
    await Real(1.0f);
    Check(mouse.PickTarget() == cake, tag + "웨딩케이크도 대상 (가장 높은 단계)");
    cake.IsMerging = true;
    Check(mouse.PickTarget() != cake, tag + "머지 중인 조각은 대상 아님");
    cake.IsMerging = false;

    // ── 나타남 → 달려옴 → 끌기 ──
    int scoreBefore = game.Score, heartsBefore = game.Hearts;
    var target = mouse.PickTarget();
    float side = target.Body.position.x >= 0f ? 1f : -1f;
    Check(mouse.Appear() && mouse.Phase == MouseRaid.MousePhase.Approach && mouse.Target == target, tag + "생쥐 등장, 달려오는 중");
    Check(announcer.IsShowing && announcer.Current == EventAlert.MouseAppears && announcer.ShownText == "생쥐다!", tag + "알림 \"생쥐다!\"");
    Check(Mathf.Sign(mouse.MousePosition.x) == side && Mathf.Abs(mouse.MousePosition.x) > 3.5f, tag + "대상 쪽 판 바깥 가장자리에서 시작");
    Check(!mouse.Appear(), tag + "생쥐가 있는 동안 또 나오지 않음");
    await Real(1.4f);
    Check(mouse.Phase == MouseRaid.MousePhase.Drag && game.SnatchedPiece == target, tag + "조각을 물고 끌기 시작");
    Check(!game.Pieces.Contains(target) && !target.Body.simulated, tag + "물린 조각은 판 목록·물리에서 빠짐");
    float x0 = target.transform.position.x;
    await Real(0.6f);
    Check(Mathf.Sign(target.transform.position.x - x0) == side && Mathf.Abs(target.transform.position.x) > Mathf.Abs(x0), tag + "조각이 가장자리 쪽으로 끌려감");

    // ── 일시정지 중엔 생쥐도 멈춤 ──
    Check(game.Pause(), tag + "일시정지");
    Vector2 frozen = mouse.MousePosition;
    float frozenX = target.transform.position.x;
    await Real(0.6f);
    Check(Vector2.Distance(frozen, mouse.MousePosition) < 0.001f && Mathf.Abs(frozenX - target.transform.position.x) < 0.001f, tag + "일시정지 동안 생쥐·조각이 멈춤");
    game.Resume();

    // ── 클릭 판정 → 쫓아내기 ──
    var screen = Camera.main.WorldToScreenPoint(mouse.MousePosition);
    Check(mouse.IsMouseAt(screen), tag + "생쥐 위 클릭은 생쥐 클릭으로 봄 (드롭·집기에 안 씀)");
    Check(!mouse.IsMouseAt(Camera.main.WorldToScreenPoint(new Vector2(0f, 8f))), tag + "다른 곳은 아님");
    float xAtScare = target.transform.position.x;
    Check(mouse.Scare() && mouse.Phase == MouseRaid.MousePhase.Flee, tag + "쫓아내면 도망감");
    Check(game.SnatchedPiece == null && game.Pieces.Contains(target) && target.Body.simulated, tag + "조각이 판에 남아 다시 물리를 받음");
    float r = target.Radius;
    Check(Mathf.Abs(target.Body.position.x - Mathf.Clamp(xAtScare, -3.5f + r, 3.5f - r)) < 0.5f, tag + "조각은 끌려가던 그 자리(벽 안쪽)에 남음");
    Check(game.Score == scoreBefore && game.Hearts == heartsBefore, tag + "쫓아내도 점수·하트 그대로");
    await Real(1.2f);
    Check(mouse.Phase == MouseRaid.MousePhase.Idle && mouse.ChasedAwayCount == 1, tag + "도망간 뒤 사라짐");
    Check(mouse.SecondsUntilRaid >= 44f, tag + "다음 생쥐가 다시 예약됨");
    Check(!mouse.Scare(), tag + "생쥐가 없으면 쫓을 수 없음");

    // ── 놓치면 조각이 사라짐 ──
    target = mouse.PickTarget();
    int count = game.Pieces.Count;
    Check(mouse.Appear() && mouse.Target == target, tag + "다시 나타나 같은 조각을 노림");
    await Real(1.2f + 3.4f);
    Check(mouse.Phase == MouseRaid.MousePhase.Idle && mouse.StolenCount == 1, tag + "3초 안에 못 쫓으면 끌고 나감");
    Check(target == null && !game.Pieces.Contains(target) && game.Pieces.Count == count - 1, tag + "조각이 사라짐");
    Check(game.Score == scoreBefore && game.Hearts == heartsBefore && game.IsPlaying, tag + "점수·하트 그대로, 게임은 계속");
    Check(mouse.SecondsUntilRaid >= 44f, tag + "다음 생쥐 예약");

    // ── 생쥐가 있는 채로 다시 시작하면 정리 ──
    Check(mouse.Appear(), tag + "또 나타남");
    game.Restart();
    await Real(0.3f);
    Check(mouse.Phase == MouseRaid.MousePhase.Idle && game.SnatchedPiece == null, tag + "다시 시작하면 생쥐와 물린 조각 정리");
}

// ── 물려 가는 중 다시 시작해도 조각이 남지 않음 ──
game.Restart();
await Real(0.3f);
var p = game.SpawnPiece(5, new Vector2(2f, -4.4f));
await Real(0.6f);
mouse.Appear();
await Real(1.5f);
Check(game.SnatchedPiece == p, "끌려가는 중");
game.Restart();
await Real(0.2f);
Check(p == null && game.SnatchedPiece == null && mouse.Phase == MouseRaid.MousePhase.Idle && game.Pieces.Count == 0, "끌려가던 조각도 다시 시작하면 지워짐");

// ── 모드 선택으로 나가면 사라짐 ──
var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");
game.StartGame(shop);
await Real(0.2f);
game.SpawnPiece(4, new Vector2(-2f, -4.4f));
await Real(0.6f);
mouse.Appear();
game.ShowModeSelect();
await Real(0.2f);
Check(mouse.Phase == MouseRaid.MousePhase.Idle, "모드 선택으로 나가면 생쥐가 사라짐");
game.StartGame(shop);
return (fails == 0 ? "PASS " : $"FAIL({fails}) ") + log;

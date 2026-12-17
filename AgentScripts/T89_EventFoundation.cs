// Play Mode (#89): 특수 이벤트 기반. 테스트용 호출로 확인한다.
// 오븐 상태 표시(연기·말풍선), 중앙 알림(글씨·소리 이벤트·카메라 흔들림·사라짐), 이벤트 타이머(시간이 멈추면 함께 멈춤·판이 끝나면 정리),
// 앞발 드래그(집을 수 있는 조각만·발광·시간 정지·판 물리에서 빠짐·되돌리기·오븐에 넣기·Esc), 이벤트가 없는 판은 그대로.
using System.Reflection;
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var log = new System.Text.StringBuilder();
int fails = 0;
void Check(bool ok, string what) { if (!ok) fails++; log.Append(ok ? "OK " : "FAIL ").Append(what).Append("; "); }
async System.Threading.Tasks.Task Real(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;

var game = Object.FindFirstObjectByType<GameManager>();
var ctrl = Object.FindFirstObjectByType<PieceDragController>();
var oven = Object.FindFirstObjectByType<OvenView>(FindObjectsInactive.Include);
var announcer = Object.FindFirstObjectByType<EventAnnouncer>(FindObjectsInactive.Include);
var shake = Camera.main.GetComponent<CameraShake>();
var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");
Check(ctrl && oven && announcer && shake && shop, "연결 (PieceDragController·OvenView·EventAnnouncer·CameraShake)");

var ended = new System.Collections.Generic.List<bool>();
var started = 0;
game.PieceDragEnded += (p, inOven) => ended.Add(inOven);
game.PieceDragStarted += p => started++;

game.StartGame(shop);
await Real(0.3f);
Check(game.IsPlaying, "영업 모드 시작");

// ── 1. 오븐 상태 표시 ──
var visual = (GameObject)typeof(OvenView).GetField("visual", F).GetValue(oven);
Check(visual.activeSelf, "판이 시작되면 오븐이 보임");
Check(oven.State == OvenState.Normal && oven.IsNormalSmokeOn && !oven.IsBrokenSmokeOn && !oven.IsBubbleShown, "평소: 굽는 연기만");
oven.SetState(OvenState.Broken);
Check(oven.IsBrokenSmokeOn && !oven.IsNormalSmokeOn && oven.IsBubbleShown, "고장: 검은 연기 + 말풍선");
oven.SetBubbleContent(null, "DRAG");
Check(oven.BubbleText == "DRAG", "말풍선 글자를 바꿀 수 있음");
oven.SetState(OvenState.Preheating);
Check(oven.IsNormalSmokeOn && !oven.IsBrokenSmokeOn && !oven.IsBubbleShown, "예열 중: 평소 연기, 말풍선 없음");
Check(oven.BubbleText == "!", "고장이 아니면 말풍선 내용은 기본으로");
oven.SetState(OvenState.Cooldown);
Check(!oven.IsBrokenSmokeOn && !oven.IsBubbleShown, "쿨다운");
oven.SetState(OvenState.Broken);
game.Restart();
await Real(0.2f);
Check(oven.State == OvenState.Normal && !oven.IsBubbleShown, "새 판이 시작되면 오븐은 평소");

// ── 2. 중앙 알림 ──
var heard = new System.Collections.Generic.List<EventAlert>();
announcer.Announced += a => heard.Add(a);
foreach (EventAlert alert in System.Enum.GetValues(typeof(EventAlert)))
{
    bool ok = announcer.Announce(alert);
    Check(ok && announcer.IsShowing && announcer.ShownText.Length > 0, $"알림 {alert}: \"{announcer.ShownText}\"");
}
Check(heard.Count == 5, "알림마다 Announced 이벤트 (소리용)");
announcer.Announce(EventAlert.OvenBroken);
Check(shake.IsShaking, "오븐 고장 알림은 카메라 흔들림");
shake.Stop();
announcer.Announce(EventAlert.MouseAppears);
Check(!shake.IsShaking, "생쥐 알림은 흔들림 없음");
await Real(2.2f);
Check(!announcer.IsShowing, "알림은 잠깐 떴다 사라짐");

// ── 3. 이벤트가 없는 판은 그대로 ──
var cookie = game.SpawnPiece(3, new Vector2(0f, -4.5f));
var muffin = game.SpawnPiece(5, new Vector2(-2f, -4.4f));
await Real(0.8f);
Check(cookie.CurrentGlow == Piece.SellGlow.Off && muffin.CurrentGlow == Piece.SellGlow.Off, "필터가 없으면 발광 없음");
Check(!game.CanGrab(cookie) && !game.BeginPieceDrag(cookie), "필터가 없으면 집을 수 없음");

// ── 4. 앞발 드래그 ──
game.SetDragFilter(p => p.Kind == PieceKind.Normal && p.Tier == 3);
await Real(0.2f);
Check(cookie.CurrentGlow == Piece.SellGlow.Selectable && muffin.CurrentGlow == Piece.SellGlow.Off, "넣을 수 있는 조각(쿠키)만 빛남");
Check(game.CanGrab(cookie) && !game.CanGrab(muffin) && !game.BeginPieceDrag(muffin), "넣을 수 없는 조각은 못 집음");
var cookieScreen = Camera.main.WorldToScreenPoint(cookie.transform.position);
Check(ctrl.GrabbableAt(cookieScreen) == cookie, "화면 좌표로 쿠키를 찾음 (Dropper가 이 클릭을 드롭으로 쓰지 않음)");

float orderBefore = game.Orders[0].Remaining;
bool timerFired = false;
game.Timers.After(0.3f, () => timerFired = true);
Vector2 home = cookie.Body.position;
Check(ctrl.Grab(cookie, home), "집기");
await Real(0.5f);
Check(game.IsDragging && started == 1 && game.DraggingPiece == cookie, "Dragging 상태");
Check(Time.timeScale == 0f, "시간 정지");
Check(!game.Pieces.Contains(cookie) && !cookie.Body.simulated, "조각이 판 목록·물리에서 빠짐");
Check(Mathf.Approximately(game.Orders[0].Remaining, orderBefore), "주문 시간 정지");
Check(!timerFired && game.Timers.Count == 1, "이벤트 타이머 정지");
Check(!game.Pause(), "드래그 중에는 일시정지 안 됨");
Check(cookie.CurrentGlow == Piece.SellGlow.Off, "집으면 발광이 꺼짐");
game.MoveDraggedPiece(new Vector2(-1f, 2f));
Check(Vector2.Distance(cookie.transform.position, new Vector2(-1f, 2f)) < 0.01f, "끌고 가면 조각이 따라감");

// 다른 곳에 놓기 → 원래 자리로
Check(ctrl.Release(false), "다른 곳에 놓기");
await Real(0.7f);
Check(game.IsPlaying && Time.timeScale > 0f, "되돌린 뒤 시간이 다시 흐름");
Check(game.Pieces.Contains(cookie) && cookie.Body.simulated, "조각이 판 목록·물리로 돌아옴");
Check(Vector2.Distance(cookie.Body.position, home) < 0.5f, $"집었던 자리로 돌아옴 ({Vector2.Distance(cookie.Body.position, home):0.00})");
Check(ended.Count == 1 && ended[0] == false, "PieceDragEnded(inOven=false)");
await Real(0.5f);
Check(timerFired, "시간이 다시 흐르자 이벤트 타이머가 불림");
Check(game.Orders[0].Remaining < orderBefore, "주문 시간도 다시 흐름");

// Esc로 취소
await Real(0.3f);
Check(ctrl.Grab(cookie, cookie.Body.position), "다시 집기");
await Real(0.3f);
typeof(PieceDragController).GetMethod("OnCancelPerformed", F).Invoke(ctrl, new object[] { default(UnityEngine.InputSystem.InputAction.CallbackContext) });
await Real(0.6f);
Check(game.IsPlaying && ended.Count == 2 && ended[1] == false && game.Pieces.Contains(cookie), "Esc → 되돌아감");

// 오븐에 넣기
await Real(0.2f);
Check(oven.Contains(oven.InsertPoint) && !oven.Contains(Vector2.zero), "오븐 놓는 자리 판정");
Check(ctrl.Grab(cookie, cookie.Body.position), "또 집기");
await Real(0.3f);
Check(ctrl.Release(true), "오븐에 놓기");
await Real(0.8f);
Check(game.IsPlaying && Time.timeScale > 0f, "넣은 뒤 시간이 다시 흐름");
Check(ended.Count == 3 && ended[2] == true, "PieceDragEnded(inOven=true)");
Check(cookie == null && game.Pieces.Count == 1, "조각이 판에서 사라짐");
Check(!ctrl.IsBusy, "앞발이 빠지고 연출 끝");

// ── 5. 판이 끝나면 정리 ──
game.Timers.After(100f, () => { });
var spare = game.SpawnPiece(3, new Vector2(1f, -4.5f));
await Real(0.3f);
Check(game.CanGrab(spare), "필터 유지 중");
game.Restart();
await Real(0.2f);
Check(game.Timers.Count == 0, "다시 시작하면 이벤트 타이머가 모두 사라짐");
var again = game.SpawnPiece(3, new Vector2(0f, -4.5f));
Check(!game.CanGrab(again), "다시 시작하면 집기 필터도 사라짐");

// 끌던 중 다시 시작
game.SetDragFilter(p => true);
await Real(0.2f);
Check(ctrl.Grab(again, again.Body.position), "끌던 중 다시 시작: 집기");
await Real(0.3f);
game.Restart();
await Real(0.3f);
Check(game.IsPlaying && Time.timeScale > 0f && !ctrl.IsBusy && game.Pieces.Count == 0, "끌던 중 다시 시작 → 시간 흐름, 앞발 접힘, 판 비움");

game.ShowTitle();
return $"fails={fails} | {log}";

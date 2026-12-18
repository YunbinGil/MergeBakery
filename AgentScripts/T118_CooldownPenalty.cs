// Play Mode (#118): 주문 처리 쿨타임(처리한 주문의 인내 시간에 비례, 5~20초)과 생쥐 점수 차감 글자.
using System.Reflection;
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var log = new System.Text.StringBuilder();
int fails = 0;
void Check(bool ok, string what) { if (!ok) fails++; log.Append(ok ? "OK " : "FAIL ").Append(what).Append("; "); }

const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
var game = Object.FindFirstObjectByType<GameManager>();
var flow = Object.FindFirstObjectByType<ScreenFlow>();
var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");
if (game.State == GameManager.GameState.Title) { flow.ToModeSelect(); await Wait.Until(() => !flow.IsTransitioning, 10000); }
else { flow.ToModeSelect(); await Wait.Until(() => !flow.IsTransitioning, 10000); }
flow.StartMode(shop);
await Wait.Until(() => !flow.IsTransitioning, 10000);
var board = (OrderBoard)typeof(GameManager).GetProperty("Board", F).GetValue(game);
int slots = shop.OrderSlotCount;
Check(board.Orders.Count == slots && board.CooldownCount == 0, "시작: 주문 " + slots + "개");
var sold = board.Complete(0);
float expect = shop.OrderCooldownFor(sold.TimeLimit);
Check(board.Orders.Count == slots - 1 && board.CooldownCount == 1, "처리 후 주문 하나 줄고 쿨타임 대기");
Check(expect >= 5f && expect <= 20f, "쿨타임 5~20초: " + expect + " (제한 " + sold.TimeLimit + ")");
Check(Mathf.Abs(board.NextArrivalIn - expect) < 0.01f, "남은 쿨타임 = 계산값");
board.Tick(expect - 0.5f);
Check(board.Orders.Count == slots - 1, "쿨타임 중에는 새 주문 없음");
board.Tick(0.6f);
Check(board.Orders.Count == slots && board.CooldownCount == 0, "쿨타임 뒤 새 주문 붙음");
Check(Mathf.Approximately(shop.OrderCooldownFor(1000f), 20f) && Mathf.Approximately(shop.OrderCooldownFor(1f), 5f), "최소 5·최대 20으로 맞춤");

// 생쥐 차감 글자
var hud = Object.FindFirstObjectByType<Hud>();
typeof(Hud).GetMethod("OnStolenPenalty", F).Invoke(hud, new object[] { 30 });
GameObject found = null;
foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t.name.StartsWith("차감 글자")) found = t.gameObject;
Check(found != null, "차감 글자 생김");
var txt = found != null ? found.GetComponentInChildren<TMPro.TMP_Text>().text : "";
Check(txt.Contains("-30"), "문구: " + txt);
await Wait.Until(() => found == null, 5000);
Check(found == null, "잠시 뒤 사라짐");
flow.ToModeSelect();
return $"fails={fails} | {log}";

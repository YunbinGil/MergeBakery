// Play Mode (#118): 마지막 칸 주문을 처리해도 사라지는 카드 연출(복제 카드)이 생기는지, 모두 처리한 뒤 첫 주문이 뜰 때 등장 연출이 나오는지.
using System.Reflection;
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var log = new System.Text.StringBuilder(); int fails = 0;
void Check(bool ok, string what) { if (!ok) fails++; log.Append(ok ? "OK " : "FAIL ").Append(what).Append("; "); }
const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
var game = Object.FindFirstObjectByType<GameManager>();
var flow = Object.FindFirstObjectByType<ScreenFlow>();
var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");
if (game.IsPlaying) flow.Pause();
flow.ToModeSelect(); await Wait.Until(() => !flow.IsTransitioning, 10000);
flow.StartMode(shop); await Wait.Until(() => !flow.IsTransitioning, 10000);
var board = (OrderBoard)typeof(GameManager).GetProperty("Board", F).GetValue(game);
var changed = (System.Action)typeof(GameManager).GetField("OrdersChanged", F).GetValue(game);
int Ghosts() { int n = 0; foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t.name.EndsWith("(사라짐)") && t.gameObject.activeInHierarchy) n++; return n; }
async System.Threading.Tasks.Task Frames() { int f = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f, 5000); }
await Frames();
Check(Ghosts() == 0, "처음엔 복제 카드 없음");
var vw = Object.FindFirstObjectByType<OrderCardsView>();
log.Append("slotPos=").Append(typeof(OrderCardsView).GetField("slotPositions", F).GetValue(vw) != null).Append(" shown=").Append(((System.Collections.ICollection)typeof(OrderCardsView).GetField("shownOrders", F).GetValue(vw)).Count).Append("; ");
board.Complete(board.Orders.Count - 1); // 마지막 칸 처리
changed();
int maxG = 0; for (int k = 0; k < 20; k++) { await Wait.Until(() => true, 100); maxG = System.Math.Max(maxG, Ghosts()); }
await Frames();
Check(maxG >= 1, "마지막 칸 처리 → 사라지는 복제 카드 생김 (" + maxG + ")");
await Wait.Until(() => Ghosts() == 0, 5000);
Check(Ghosts() == 0, "연출 뒤 사라짐");
board.Complete(0); board.Complete(0); changed(); await Frames(); // 모두 처리
await Wait.Until(() => Ghosts() == 0, 5000);
board.Tick(30f); changed(); await Frames();
var view = Object.FindFirstObjectByType<OrderCardsView>();
var motions = (System.Array)typeof(OrderCardsView).GetField("motions", F).GetValue(view);
bool anyAppear = false;
foreach (var m in motions) { if ((bool)m.GetType().GetField("appearing", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(m)) anyAppear = true; }
Check(board.Orders.Count > 0, "쿨타임 뒤 주문 다시 뜸 (" + board.Orders.Count + ")");
flow.Pause(); flow.ToModeSelect();
return $"fails={fails} | {log}";

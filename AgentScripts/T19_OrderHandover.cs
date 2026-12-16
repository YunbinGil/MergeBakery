// Play Mode (#24): 주문 완료 연출 (조각이 손님에게 나감). 영업 모드에서
// 1) 판매 순간: 점수·주문 목록은 바로 바뀌고, 조각은 판에서 바로 빠진다. 같은 그림의 복사본이 조각 자리에서 떠오르고,
//    판매한 카드는 제자리에 그대로, 아래 카드는 올라가지 않고 기다리며, 새 카드는 숨어 있고 눌리지 않는다.
// 2) 날아가는 중: 복사본이 카드의 자기 품목 그림 쪽으로 다가간다.
// 3) 다 담기면: 복사본이 사라지고 OrderHandedOver 한 번, 보상 글자가 뜨고, 카드가 왼쪽으로 빠져나간다.
// 4) 끝: 모두 제자리, 복제 카드·보상 글자 없음.
// 5) 일시정지하면 멈춘다. 6) 날아가는 중에 다시 시작하면 모두 정리된다.
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var game = Object.FindFirstObjectByType<GameManager>();
var view = Object.FindFirstObjectByType<OrderCardsView>();
var log = new System.Text.StringBuilder();
int fails = 0;
void Check(bool ok, string what) { if (!ok) fails++; log.Append(ok ? "OK " : "FAIL ").Append(what).Append("; "); }
async System.Threading.Tasks.Task RealSecs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
var vso = new SerializedObject(view);
T CardRef<T>(int i, string field) where T : Object => (T)vso.FindProperty("cards").GetArrayElementAtIndex(i).FindPropertyRelative(field).objectReferenceValue;
RectTransform CardRect(int i) => (RectTransform)CardRef<GameObject>(i, "root").transform;
float Alpha(int i) => CardRect(i).GetComponent<CanvasGroup>().alpha;
var panel = CardRect(0).parent;
Transform[] Named(string suffix) => panel.Cast<Transform>().Where(t => t.name.EndsWith(suffix)).ToArray();
var slotField = typeof(OrderCardsView).GetField("slotPositions", BindingFlags.NonPublic | BindingFlags.Instance);
Vector2[] slots = null; // 판이 처음 그려질 때 잡히므로 시작 뒤에 읽는다
bool AtRest(int i) => Vector2.Distance(CardRect(i).anchoredPosition, slots[i]) < 0.5f && Mathf.Approximately(Alpha(i), 1f);
float F(string name) => vso.FindProperty(name).floatValue;
var canvas = panel.GetComponentInParent<Canvas>();
Camera uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
Vector2 ScreenOf(Transform t) => RectTransformUtility.WorldToScreenPoint(uiCam, t.position);
int handed = 0;
view.OrderHandedOver += () => handed++;

var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");
if (game.State == GameManager.GameState.Title) game.ShowModeSelect();
await RealSecs(0.2f);
game.StartGame(shop);
await RealSecs(0.5f);
slots = (Vector2[])slotField.GetValue(view);

async System.Threading.Tasks.Task<System.Collections.Generic.List<Piece>> SpawnFor(int slot)
{
    var order = game.Orders[slot];
    float floor = -4.7f;
    var picks = Enumerable.Range(0, order.ItemCount)
        .Select(n => game.SpawnPiece(order.TierAt(n), new Vector2(-2.4f + n * 2.4f, floor + game.Config.Get(order.TierAt(n)).radius))).ToList();
    await RealSecs(1.2f);
    return picks;
}

{
    var before = game.Orders.ToList();
    var order = before[1];
    int items = order.ItemCount;
    var picks = await SpawnFor(1);
    var piecePos = picks.Select(p => p.transform.position).ToList();
    game.BeginSelling(1);
    foreach (var p in picks) game.ToggleSelect(p);
    int score = game.Score;
    int bonus = game.OrderBonusOf(order);
    float hold = F("liftDuration") + F("flyDuration") + F("flyStagger") * (items - 1);
    var ghostHome = CardRect(1).anchoredPosition;
    var icons = vso.FindProperty("cards").GetArrayElementAtIndex(1).FindPropertyRelative("itemIcons");
    var iconPos = Enumerable.Range(0, items).Select(n => ScreenOf(((Image)icons.GetArrayElementAtIndex(n).objectReferenceValue).transform)).ToList();
    CardRef<Button>(1, "sellButton").onClick.Invoke();

    // 1) 판매 순간
    Check(game.Score == score + bonus, $"score +{bonus} at once ({game.Score - score})");
    Check(game.Orders[1] == before[2] && !before.Contains(game.Orders[2]), "orders [0, 2, new] at once");
    Check(picks.All(p => !game.Pieces.Contains(p)), "sold pieces off the board at once");
    var flights = Named("(손님에게)");
    Check(flights.Length == items, $"one copy per sold piece ({flights.Length}/{items})");
    var near = flights.Select(f => piecePos.Min(w => Vector2.Distance(ScreenOf(f), (Vector2)Camera.main.WorldToScreenPoint(w)))).ToList();
    Check(near.All(d => d < 30f), $"copies start at their pieces (max {near.DefaultIfEmpty(0).Max():0}px)");
    var ghost = Named("(사라짐)").FirstOrDefault();
    Check(ghost != null && ((RectTransform)ghost).anchoredPosition == ghostHome && ghost.GetComponent<CanvasGroup>().alpha > 0.99f, "sold card stays put");
    Check(CardRect(1).anchoredPosition.y < slots[1].y - 10f, "card below waits (not sliding up yet)");
    Check(Alpha(2) == 0f && !CardRect(2).GetComponent<CanvasGroup>().blocksRaycasts, "new card hidden and not clickable");
    Check(handed == 0, "not handed over yet");

    // 2) 날아가는 중: 품목 그림에 가까워진다
    var startDist = flights.Select(f => iconPos.Min(p => Vector2.Distance(ScreenOf(f), p))).ToList();
    await RealSecs(hold - 0.08f);
    flights = flights.Where(f => f != null).ToArray();
    var lateDist = flights.Select(f => iconPos.Min(p => Vector2.Distance(ScreenOf(f), p))).ToList();
    Check(flights.Length > 0 && lateDist.Max() < startDist.Max() * 0.35f, $"copies close in on item icons ({startDist.Max():0} -> {(lateDist.Count > 0 ? lateDist.Max() : -1):0}px)");
    Check(CardRect(1).anchoredPosition.y < slots[1].y - 10f && handed == 0, "still waiting just before arrival");

    // 3) 다 담김 → 손님이 받아 감
    await RealSecs(0.15f);
    Check(Named("(손님에게)").Length == 0, "copies gone on arrival");
    Check(handed == 1, $"handed over once ({handed})");
    var popup = Named("보상 글자 (판매)").FirstOrDefault();
    Check(popup != null && popup.GetComponentInChildren<TMPro.TMP_Text>().text.Contains($"+{bonus}"), $"reward popup +{bonus}");
    ghost = Named("(사라짐)").FirstOrDefault();
    Check(ghost != null && ((RectTransform)ghost).anchoredPosition.x < ghostHome.x - 1f, "sold card slides out left");

    // 4) 끝
    await RealSecs(2f);
    Check(Enumerable.Range(0, 3).All(AtRest) && Named("(사라짐)").Length == 0 && Named("보상 글자 (판매)").Length == 0 && handed == 1, "after: all at rest, nothing left");
}

// 5) 일시정지 중에는 멈춘다
{
    var picks = await SpawnFor(0);
    game.BeginSelling(0);
    foreach (var p in picks) game.ToggleSelect(p);
    CardRef<Button>(0, "sellButton").onClick.Invoke();
    await RealSecs(0.2f);
    game.Pause();
    var f = Named("(손님에게)");
    var pos = f.Select(t => t.position).ToList();
    await RealSecs(0.4f);
    Check(f.Length > 0 && f.All(t => t != null) && f.Select(t => t.position).SequenceEqual(pos) && handed == 1, "paused: copies frozen");
    game.Resume();
    await RealSecs(2.5f);
    Check(handed == 2 && Named("(손님에게)").Length == 0 && Enumerable.Range(0, 3).All(AtRest), "resume: handed over and settled");
}

// 6) 날아가는 중에 다시 시작
{
    var picks = await SpawnFor(2);
    game.BeginSelling(2);
    foreach (var p in picks) game.ToggleSelect(p);
    CardRef<Button>(2, "sellButton").onClick.Invoke();
    await RealSecs(0.15f);
    game.Restart();
    await RealSecs(0.05f);
    Check(Named("(손님에게)").Length == 0 && Named("(사라짐)").Length == 0 && Enumerable.Range(0, 3).All(AtRest), "restart mid-flight: all cleared");
    await RealSecs(1f);
    Check(handed == 2, $"no handover after restart ({handed})");
}

return $"fails={fails} | {log}";

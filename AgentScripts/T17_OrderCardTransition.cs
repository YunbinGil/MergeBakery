// Play Mode (#45): 주문 교체 연출. 영업 모드에서
// 1) 가운데 주문 판매 (#24: 조각이 다 담길 때까지 기다린 뒤) → 주문 목록 [0, 2, 새] / 사라지는 복제 카드 / 카드 1이 아래에서 올라옴 / 카드 2는 숨었다가 나타나고 new!
//    연출 중 카드 1을 누르면 보이는 주문(예전 2번)이 판매 시작됨 / 끝나면 모두 제자리·불투명·new! 꺼짐·복제 카드 없음
// 2) 한 프레임에 두 주문 시간 초과 → [2, 새, 새], 실패 슬롯 0·0, 복제 카드 2장
// 3) 일시정지 중에는 연출이 멈춘다
// 4) 다시 시작하면 연출 없이 그린다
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
bool BadgeOn(int i) => CardRef<TMPro.TMP_Text>(i, "newBadge").gameObject.activeSelf;
var panel = CardRect(0).parent;
int Ghosts() => panel.Cast<Transform>().Count(t => t.name.EndsWith("(사라짐)"));
var slotField = typeof(OrderCardsView).GetField("slotPositions", BindingFlags.NonPublic | BindingFlags.Instance);
Vector2 Slot(int i) => ((Vector2[])slotField.GetValue(view))[i];
bool AtRest(int i) => Vector2.Distance(CardRect(i).anchoredPosition, Slot(i)) < 0.5f && Mathf.Approximately(Alpha(i), 1f)
    && Mathf.Approximately(CardRect(i).localScale.x, 1f) && !BadgeOn(i);
var remainingProp = typeof(CustomerOrder).GetProperty("Remaining");

var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");
if (game.State == GameManager.GameState.Title) game.ShowModeSelect();
await RealSecs(0.2f);
game.StartGame(shop);
await RealSecs(0.5f);
Check(game.Orders.Count == 3 && Enumerable.Range(0, 3).All(AtRest) && Ghosts() == 0, "start: 3 cards at rest, no new!");

// 1) 가운데 주문 판매
{
    var before = game.Orders.ToList();
    var order = before[1];
    float floor = -4.7f;
    var picks = Enumerable.Range(0, order.ItemCount)
        .Select(n => game.SpawnPiece(order.TierAt(n), new Vector2(-2.4f + n * 2.4f, floor + game.Config.Get(order.TierAt(n)).radius))).ToList();
    await RealSecs(1.2f);
    game.BeginSelling(1);
    foreach (var p in picks) game.ToggleSelect(p);
    bool canSell = game.CanSell;
    CardRef<Button>(1, "sellButton").onClick.Invoke();
    Check(canSell && game.Orders[0] == before[0] && game.Orders[1] == before[2] && !before.Contains(game.Orders[2]),
        "sell slot 1 -> orders [0, 2, new]");
    Check(Ghosts() == 1, $"ghost card spawned ({Ghosts()})");
    Check(CardRect(1).anchoredPosition.y < Slot(1).y - 10f, $"card 1 starts below its slot ({CardRect(1).anchoredPosition.y:0} vs {Slot(1).y:0})");
    Check(Alpha(2) == 0f && !BadgeOn(2), "new card hidden while waiting");
    Check(AtRest(0), "card 0 untouched");

    // 연출 중 카드 1 클릭 → 보이는 주문(예전 2번)
    await RealSecs(0.1f);
    CardRef<Button>(1, "button").onClick.Invoke();
    Check(game.IsSelling && game.SellingSlot == 1 && game.Orders[1] == before[2], "click during slide opens shown order");
    game.CancelSelling();

    // #24: 판매하면 조각이 카드에 다 담길 때까지 (떠오름 + 날아감 + 차례 출발) 다른 카드가 기다린다.
    float hold = vso.FindProperty("liftDuration").floatValue + vso.FindProperty("flyDuration").floatValue
        + vso.FindProperty("flyStagger").floatValue * (order.ItemCount - 1);
    await RealSecs(0.25f + hold);
    Check(BadgeOn(2) && Alpha(2) > 0f, $"new card appearing with new! (alpha {Alpha(2):0.00})");
    await RealSecs(1.6f);
    Check(Enumerable.Range(0, 3).All(AtRest) && Ghosts() == 0, "after: all at rest, ghost gone, new! off");
}

// 2) 한 프레임에 두 주문 실패
{
    var before = game.Orders.ToList();
    var failedSlots = new System.Collections.Generic.List<int>();
    System.Action<int, CustomerOrder> onFail = (s, o) => failedSlots.Add(s);
    game.OrderFailed += onFail;
    int hearts = game.Hearts;
    remainingProp.SetValue(before[0], 0.001f);
    remainingProp.SetValue(before[1], 0.001f);
    await Wait.Until(() => failedSlots.Count >= 2, 5000);
    game.OrderFailed -= onFail;
    Check(game.Orders[0] == before[2] && !before.Contains(game.Orders[1]) && !before.Contains(game.Orders[2]) && game.Orders.Count == 3,
        "two timeouts -> [2, new, new]");
    Check(failedSlots.SequenceEqual(new[] { 0, 0 }), $"failed slots {string.Join(",", failedSlots)}");
    Check(Ghosts() == 2, $"two ghosts ({Ghosts()})");
    Check(game.Hearts == hearts - 2, $"hearts {hearts}->{game.Hearts}");

    // 3) 일시정지 중 정지
    game.Pause();
    var y = CardRect(0).anchoredPosition.y;
    int ghosts = Ghosts();
    await RealSecs(0.6f);
    Check(Mathf.Approximately(CardRect(0).anchoredPosition.y, y) && Ghosts() == ghosts && ghosts > 0, "paused: motion frozen");
    game.Resume();
    await RealSecs(2f);
    Check(Enumerable.Range(0, 3).All(AtRest) && Ghosts() == 0, "after resume: all at rest");
}

// 4) 다시 시작: 연출 없음
{
    game.Restart();
    Check(Enumerable.Range(0, 3).All(AtRest) && Ghosts() == 0, "restart: no motion");
}

return $"fails={fails} | {log}";

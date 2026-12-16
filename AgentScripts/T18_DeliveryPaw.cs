// Play Mode (#46): 웨딩케이크 배달 연출 (영업 모드).
// 1) 누르면 케이크가 판에서 빠지고(조각 목록·경계선 판정 제외, 물리 꺼짐) 앞발이 나오고 버튼이 잠긴다. 아직 보상 없음
//    → 경계선 위로 끌려가도 하트 그대로 → 버튼에 닿을 때 점수·하트 +1, 케이크 사라짐 → 배달원 오른쪽으로 나갔다 제자리 → 버튼 풀림
// 2) 케이크 2개: 연출 중 다시 눌러도 하나만, 끝나면 남은 하나로 다시 배달 가능
// 3) 일시정지 중 연출 멈춤
// 4) 연출 중 다시 시작: 케이크 남지 않음, 보상 없음, 앞발 꺼짐
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var game = Object.FindFirstObjectByType<GameManager>();
var view = Object.FindFirstObjectByType<DeliveryButtonView>();
var log = new System.Text.StringBuilder();
int fails = 0;
void Check(bool ok, string what) { if (!ok) fails++; log.Append(ok ? "OK " : "FAIL ").Append(what).Append("; "); }
async System.Threading.Tasks.Task RealSecs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
var vso = new SerializedObject(view);
var button = (Button)vso.FindProperty("button").objectReferenceValue;
var icon = (Image)vso.FindProperty("icon").objectReferenceValue;
var paw = (RectTransform)vso.FindProperty("paw").objectReferenceValue;
var iconHome = icon.rectTransform.anchoredPosition;
var remainingProp = typeof(CustomerOrder).GetProperty("Remaining");
int top = game.Config.MaxTier;
float floor = -4.7f;
var delivered = 0;
var camHome = Camera.main.transform.position;
int grabs = 0;
view.PawGrabbed += () => grabs++;
var player = Object.FindFirstObjectByType<SoundPlayer>();
var catalog = (SoundCatalog)new SerializedObject(player).FindProperty("catalog").objectReferenceValue;
Check(catalog.dogBark.clip != null && new SerializedObject(player).FindProperty("delivery").objectReferenceValue == view, "bark clip and SoundPlayer wired");
game.Delivered += (s, h) => delivered++;

var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");
if (game.State == GameManager.GameState.Title) game.ShowModeSelect();
await RealSecs(0.2f);
game.StartGame(shop);
await RealSecs(0.4f);

Piece Cake(float x) => game.SpawnPiece(top, new Vector2(x, floor + game.Config.Get(top).radius));

// 1) 한 번 배달 (앞발이 잡을 때 PawGrabbed → 멍멍)
{
    // 하트 하나를 잃어 둔다 (배달하면 +1).
    remainingProp.SetValue(game.Orders[0], 0.001f);
    await RealSecs(0.2f);
    var cake = Cake(0f);
    await RealSecs(1.2f);
    int hearts = game.Hearts, score0 = game.Score, expect = game.DeliveryScore;
    Check(hearts < game.MaxHearts && button.interactable, $"ready: hearts {hearts}, button on");

    button.onClick.Invoke();
    await RealSecs(0.05f);
    Check(game.DeliveringPiece == cake && !game.Pieces.Contains(cake) && !cake.Body.simulated, "begin: cake out of board, physics off");
    Check(paw.gameObject.activeSelf && !button.interactable, "paw shown, button locked");
    Check(game.Score == score0 && game.Hearts == hearts && delivered == 0, "no reward yet");

    float maxY = float.MinValue;
    bool sawCourierOut = false;
    float start = Time.realtimeSinceStartup;
    while (Time.realtimeSinceStartup - start < 3f && delivered == 0)
    {
        if (cake != null) maxY = Mathf.Max(maxY, cake.transform.position.y);
        await RealSecs(0.02f);
    }
    Check(delivered == 1 && game.Score == score0 + expect && game.Hearts == hearts + 1, $"delivered at button: score +{game.Score - score0} (expect {expect}), hearts {hearts}->{game.Hearts}");
    Check(cake == null && game.DeliveringPiece == null, "cake gone");
    Check(grabs == 1, $"paw grabbed once (bark) ({grabs})");
    // 끌려가는 끝(버튼)이 경계선 위라 케이크는 선을 넘어간다. 그래도 하트는 위에서 +1만 바뀌었다.
    float buttonY = Camera.main.ScreenToWorldPoint(RectTransformUtility.WorldToScreenPoint(null, button.transform.position)).y;
    Check(buttonY > game.DeadLine.position.y && maxY > floor + 2f, $"dragged across dead line (button y {buttonY:0.0} > {game.DeadLine.position.y:0.0}, sampled max {maxY:0.0}) without heart loss");
    start = Time.realtimeSinceStartup;
    while (Time.realtimeSinceStartup - start < 1.5f)
    {
        if (icon.rectTransform.anchoredPosition.x > iconHome.x + 100f) sawCourierOut = true;
        await RealSecs(0.02f);
    }
    Check(sawCourierOut, "courier swooshed right");
    Check(!paw.gameObject.activeSelf && Vector2.Distance(icon.rectTransform.anchoredPosition, iconHome) < 0.5f, "paw hidden, courier home");
    Check(!button.interactable && !game.CanDeliver, "no cake -> button off");
}

// 2) 케이크 2개: 중복 입력
{
    var a = Cake(-1.5f); var b = Cake(1.5f);
    await RealSecs(1.2f);
    button.onClick.Invoke();
    var first = game.DeliveringPiece;
    await RealSecs(0.1f);
    button.onClick.Invoke();
    Check(first == a && game.DeliveringPiece == a && game.Pieces.Contains(b) && !button.interactable, "second click ignored while delivering");
    await RealSecs(2.2f);
    Check(delivered == 2 && b != null && game.Pieces.Contains(b) && button.interactable, $"one delivered, other stays, button back ({delivered})");

    // 3) 일시정지 중 멈춤
    button.onClick.Invoke();
    await RealSecs(0.45f);
    game.Pause();
    var p0 = paw.anchoredPosition; var c0 = b.transform.position;
    await RealSecs(0.5f);
    Check(paw.anchoredPosition == p0 && b.transform.position == c0 && delivered == 2, "paused: paw and cake frozen");
    game.Resume();
    await RealSecs(2.2f);
    Check(delivered == 3, "resumed and delivered");
}

// 4) 연출 중 다시 시작
{
    var c = Cake(0f);
    await RealSecs(1.2f);
    button.onClick.Invoke();
    await RealSecs(0.5f);
    game.Restart();
    await RealSecs(0.1f);
    Check(c == null && game.DeliveringPiece == null && game.Pieces.Count == 0 && delivered == 3 && game.Score == 0, "restart mid-delivery: cake discarded, no reward");
    Check(!paw.gameObject.activeSelf && Vector2.Distance(icon.rectTransform.anchoredPosition, iconHome) < 0.5f, "restart: paw hidden, courier home");
    Check(Camera.main.transform.position == camHome, "camera back home after shakes");
}

return $"fails={fails} | {log}";

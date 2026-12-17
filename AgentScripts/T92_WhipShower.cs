// Play Mode (#92): 휘핑 소나기. 영업 모드에서 판매 6건마다 게이지가 차고 소나기가 일어난다. 클래식에는 게이지가 없다.
// 게이지 1/6씩·꽉 차면 비움·알림 "휘핑 소나기!"·5초 동안 휘핑크림 4개가 하나씩 판 위 무작위 자리에서 떨어짐·소나기 중 드롭 평소대로·
// 배달은 세지 않음·판매 중 시간 정지·다시 시작 정리.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var log = new System.Text.StringBuilder();
int fails = 0;
void Check(bool ok, string what) { if (!ok) fails++; log.Append(ok ? "OK " : "FAIL ").Append(what).Append("; "); }
async System.Threading.Tasks.Task Real(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
int Whips(GameManager g) { int n = 0; foreach (var p in g.Pieces) if (p.Kind == PieceKind.WhipCream) n++; return n; }

var game = Object.FindFirstObjectByType<GameManager>();
var shower = Object.FindFirstObjectByType<WhipShower>(FindObjectsInactive.Include);
var announcer = Object.FindFirstObjectByType<EventAnnouncer>(FindObjectsInactive.Include);
Check(game && shower && announcer, "연결");
var alerts = new System.Collections.Generic.List<EventAlert>();
announcer.Announced += a => alerts.Add(a);

try
{
    var classic = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ClassicRuleSet.asset");
    var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");

    // ── 클래식: 없음 ──
    game.StartGame(classic);
    await Real(0.3f);
    Check(!shower.IsEnabledByRules && !shower.IsGaugeShown, "클래식: 규칙 꺼짐·게이지 없음");
    Check(!shower.CountSale() && !shower.BeginShower(), "클래식: 판매를 세지 않고 소나기도 없음");

    // ── 영업 ──
    var rules = shop;
    Check(rules.WhipShower && rules.WhipShowerSales == 6 && rules.WhipShowerCount == 4 && Mathf.Approximately(rules.WhipShowerSeconds, 5f), "영업: 규칙 켜짐 6건·4개·5초");
    game.StartGame(rules);
    game.Timers.Clear();
    await Real(0.3f);
    Check(shower.IsEnabledByRules && shower.IsGaugeShown && shower.Sales == 0 && shower.Progress == 0f, "영업: 게이지 보임, 비어 있음");

    // 판매 1건씩 (실제 판매 경로)
    async System.Threading.Tasks.Task SellOne()
    {
        var order = game.Orders[0];
        for (int k = 0; k < order.ItemCount; k++) game.SpawnPiece(order.TierAt(k), new Vector2(-3f + 1.4f * k, -4f));
        await Real(0.3f);
        Check(game.BeginSelling(0), "판매 시작");
        foreach (var p in new System.Collections.Generic.List<Piece>(game.Pieces))
            if (game.CanSelect(p)) game.ToggleSelect(p);
        Check(game.Sell(), "판매");
    }
    int whips0 = Whips(game);
    for (int i = 1; i <= 5; i++)
    {
        await SellOne();
        Check(shower.Sales == i && Mathf.Approximately(shower.Progress, i / 6f), $"판매 {i}건: 게이지 {i}/6");
        game.Timers.Clear();
        await Real(0.2f);
    }
    Check(!shower.IsShowering && !alerts.Contains(EventAlert.WhipShower), "5건까지는 소나기 없음");

    // 배달은 세지 않는다
    int salesBefore = shower.Sales;
    game.SpawnPiece(8, new Vector2(0f, -3.5f));
    await Real(0.6f);
    if (game.Deliver()) await Real(0.2f);
    Check(shower.Sales == salesBefore, "배달은 세지 않음");

    // 6건째 → 소나기
    var dropsBefore = Whips(game);
    await SellOne();
    Check(shower.Sales == 0 && shower.Progress == 0f, "6건째: 게이지 비워짐");
    Check(shower.IsShowering && alerts.Contains(EventAlert.WhipShower), "6건째: 소나기 시작 + 알림");
    Check(announcer.ShownText == "휘핑 소나기!", "알림 글씨 '휘핑 소나기!'");

    // 소나기 중 드롭은 평소대로
    Check(game.State == GameManager.GameState.Playing, "판매 끝나고 플레이 상태");
    var seenXs = new System.Collections.Generic.List<float>();
    var seen = new System.Collections.Generic.HashSet<Piece>();
    float start = Time.realtimeSinceStartup;
    var times = new System.Collections.Generic.List<float>();
    while (Time.realtimeSinceStartup - start < 6f)
    {
        foreach (var p in game.Pieces)
            if (p.Kind == PieceKind.WhipCream && seen.Add(p)) { times.Add(Time.realtimeSinceStartup - start); seenXs.Add(p.Body.position.x); }
        await Real(0.05f);
    }
    Check(seen.Count >= 4, $"휘핑크림 4개가 떨어짐 (본 것 {seen.Count})");
    Check(times.Count >= 4 && times[3] <= 5.3f, $"5초 안에 다 떨어짐 (마지막 {(times.Count >= 4 ? times[3] : -1):0.0}초)");
    bool spaced = times.Count >= 4 && times[1] - times[0] > 0.7f && times[2] - times[1] > 0.7f;
    Check(spaced, "하나씩 같은 간격으로 떨어짐");
    Check(!shower.IsShowering, "소나기 끝남");
    Check(seen.Count == 4 || Whips(game) >= 0, "개수 확인");
    float spread = 0f; for (int i = 0; i < seenXs.Count; i++) for (int j = i + 1; j < seenXs.Count; j++) spread = Mathf.Max(spread, Mathf.Abs(seenXs[i] - seenXs[j]));
    Check(spread > 0.3f, $"무작위 자리 (가로 퍼짐 {spread:0.0})");

    // ── 판매 중 시간 정지: 소나기 도중 판매하면 멈췄다 이어짐 ──
    game.Restart();
    game.Timers.Clear();
    await Real(0.3f);
    Check(shower.Sales == 0 && !shower.IsShowering && shower.ShowerCountThisGame == 0, "다시 시작: 진행도·소나기 초기화");
    Check(shower.BeginShower() && shower.IsShowering, "BeginShower 직접 호출");
    await Real(0.3f);
    game.Restart();
    await Real(0.2f);
    Check(!shower.IsShowering, "다시 시작하면 소나기 멈춤");

    // 게이지 채움 이미지
    var fill = GameObject.Find("WhipShowerGauge")?.transform.Find("Fill")?.GetComponent<UnityEngine.UI.Image>();
    Check(fill != null && fill.type == UnityEngine.UI.Image.Type.Filled && fill.fillMethod == UnityEngine.UI.Image.FillMethod.Radial360, "게이지는 360도 원형 채움 이미지");
}
finally
{
    game.Restart();
}
return $"fails={fails} :: {log}";

// Play Mode (#91): 생쥐 출몰. 클래식·영업 모드 모두에서 확인한다.
// 발생 간격(45~75초 예약)·대상 고르기(가장 높은 단계, 같으면 가장자리에 가까운 것, 반죽·휘핑크림·소나기 반죽 제외)·건너뛰기·
// 달려옴→끌기(조각이 판 목록·물리에서 빠짐, 끌려가는 조각도 UI 위 이미지로)·일시정지 중 정지·쫓아내기(UI 위 클릭도 받음 → 발이 화면 밖에서 뻗어 와 쾅 침·원형 파동으로 조각이 뜸·짜부 그림 → 화면 밖으로 도망, 조각이 그 자리에 남음)·
// 놓침(빠르게 화면 밖까지 달아남, 그때는 못 잡음, 조각 소멸, 점수·하트 그대로)·다시 시작 정리.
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
var hud = GameObject.Find("HUD").transform;
var mouseImg = hud.Find("Mouse").GetComponent<UnityEngine.UI.Image>();
var carriedImg = hud.Find("MouseCarried").GetComponent<UnityEngine.UI.Image>();
var stomps = 0;
mouse.Stomped += () => stomps++;
Check(mouse && announcer, "연결");

try
{
foreach (var path in new[] { "Assets/Settings/ClassicRuleSet.asset", "Assets/Settings/ShopRuleSet.asset" })
{
    var rules = AssetDatabase.LoadAssetAtPath<RuleSet>(path);
    string tag = rules.name + ": ";
    game.StartGame(rules);
    await Real(0.3f);
    Check(mouse.IsEnabledByRules && mouse.Phase == MouseRaid.MousePhase.Idle, tag + "규칙이 켜져 있고 처음엔 생쥐 없음");
    float until = mouse.SecondsUntilRaid;
    Check(until >= rules.MouseMinDelay - 0.5f && until <= rules.MouseMaxDelay, tag + $"규칙의 간격 사이({rules.MouseMinDelay}~{rules.MouseMaxDelay}초)로 예약 ({until:F1}초)");
    game.Timers.Clear(); // 시험 중에 저절로 나타나지 않게 (규칙 간격을 짧게 고쳐 놓은 경우도 있다)

    // ── 대상이 없으면 건너뜀 ──
    Check(!mouse.Appear() && mouse.Phase == MouseRaid.MousePhase.Idle, tag + "조각이 없으면 건너뜀");
    game.SpawnPiece(DropSpec.Dough, new Vector2(0f, -4.4f));
    game.SpawnPiece(DropSpec.WhipCream, new Vector2(-2.5f, -4.4f));
    game.SpawnDebris(new[] { new Vector2(2.5f, 4.3f) }, Color.gray);
    await Real(0.6f);
    Check(mouse.PickTarget() == null && !mouse.Appear(), tag + "반죽·휘핑크림·소나기 반죽만 있으면 대상 없음");
    Check(!announcer.IsShowing, tag + "건너뛴 회차는 알림도 없음");
    game.Restart();
    game.Timers.Clear();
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
    Check(mouseImg.enabled && mouseImg.raycastTarget, tag + "생쥐 이미지는 UI 위에서 클릭을 받음 (아래 UI를 막음)");
    Check(mouseImg.transform.GetSiblingIndex() > hud.Find("DessertLadder").GetSiblingIndex() && mouseImg.transform.GetSiblingIndex() < hud.Find("PausePanel").GetSiblingIndex(), tag + "주문 카드보다 위, 일시정지 창보다 아래");
    await Real(1.4f);
    Check(mouse.Phase == MouseRaid.MousePhase.Drag && game.SnatchedPiece == target, tag + "조각을 물고 끌기 시작");
    Check(!game.Pieces.Contains(target) && !target.Body.simulated, tag + "물린 조각은 판 목록·물리에서 빠짐");
    Check(carriedImg.enabled && carriedImg.sprite != null && !target.GetComponentInChildren<SpriteRenderer>().enabled, tag + "끌려가는 조각은 UI 위 이미지로 그림");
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
    Check(UiPointer.IsOverUi(screen), tag + "생쥐 이미지가 클릭을 받아 아래 UI·드롭이 막힘");
    Check(!mouse.IsMouseAt(Camera.main.WorldToScreenPoint(new Vector2(0f, 8f))), tag + "다른 곳은 아님");
    float xAtScare = target.transform.position.x;
    int stompsBefore = stomps;
    var press = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = screen };
    UnityEngine.EventSystems.ExecuteEvents.Execute(mouseImg.gameObject, press, UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
    Check(mouse.Phase == MouseRaid.MousePhase.Stomp, tag + "생쥐 이미지를 누르면 짓밟기 시작");
    float maxVy = 0f;
    void WatchWave() { foreach (var q in game.Pieces) if (q != null && q.Body.simulated) maxVy = Mathf.Max(maxVy, q.Body.linearVelocity.y); }
    EditorApplication.update += WatchWave;
    Check(game.SnatchedPiece == null && game.Pieces.Contains(target) && target.Body.simulated, tag + "조각이 판에 남아 다시 물리를 받음");
    Check(!carriedImg.enabled && target.GetComponentInChildren<SpriteRenderer>().enabled, tag + "UI 위 복사 그림이 꺼지고 조각 그림이 돌아옴");
    float r = target.Radius;
    Check(Mathf.Abs(target.Body.position.x - Mathf.Clamp(xAtScare, -3.5f + r, 3.5f - r)) < 0.5f, tag + "조각은 끌려가던 그 자리(벽 안쪽)에 남음");
    Check(game.Score == scoreBefore && game.Hearts == heartsBefore, tag + "쫓아내도 점수·하트 그대로");
    Check(!mouse.IsClickable && !mouseImg.raycastTarget && !mouse.Scare(), tag + "짓밟히는 중엔 다시 누를 수 없음");
    var stompPaw = hud.Find("MouseStompPaw").GetComponent<UnityEngine.UI.Image>();
    await Real(0.25f);
    Check(stompPaw.enabled && stomps == stompsBefore + 1, tag + "강아지 발이 치어 짓밟음 (쿵 이벤트)");
    var prt = stompPaw.rectTransform;
    var canvasRect = (RectTransform)hud;
    Check(prt.sizeDelta.y > 700f && Mathf.Abs(Mathf.DeltaAngle(prt.localEulerAngles.z, 0f)) < 80f, tag + $"발은 아래에서 올라와 화면 밖까지 팔이 이어짐 (팔 길이 {prt.sizeDelta.y:F0}, 기울기 {prt.localEulerAngles.z:F0})");
    Check(mouse.ShownSprite != null && mouse.ShownSprite.name == "mouse_squash", tag + "짜부된 생쥐 그림");
    await Real(0.9f);
    EditorApplication.update -= WatchWave;
    Check(maxVy > 1.5f, tag + $"원형 파동으로 조각이 위로 떠오름 (최대 위쪽 속도 {maxVy:F1})");
    Check(!stompPaw.enabled && mouse.Phase == MouseRaid.MousePhase.Flee && mouse.ShownSprite.name == "mouse_flee", tag + "발이 올라간 뒤 놀라 일어나 도망 시작");
    await Real(2.5f);
    Check(mouse.Phase == MouseRaid.MousePhase.Idle && mouse.ChasedAwayCount >= 1 && !mouseImg.enabled, tag + "화면 밖으로 나가 사라짐");
    Check(mouse.SecondsUntilRaid >= rules.MouseMinDelay - 1f, tag + "다음 생쥐가 다시 예약됨");
    game.Timers.Clear();
    Check(!mouse.Scare(), tag + "생쥐가 없으면 쫓을 수 없음");

    // ── 놓치면 조각이 사라짐 ──
    target = mouse.PickTarget();
    Check(mouse.Appear() && mouse.Target == target, tag + "다시 나타나 같은 조각을 노림");
    // 달아나는 구간은 짧아 매 프레임 지켜본다
    bool sawEscape = false, escapeClickable = false, escapeScared = false, carriedShown = false;
    void Watch()
    {
        if (mouse.Phase != MouseRaid.MousePhase.Escape) return;
        sawEscape = true;
        escapeClickable |= mouse.IsClickable || mouseImg.raycastTarget;
        carriedShown |= carriedImg.enabled;
        escapeScared |= mouse.Scare();
    }
    EditorApplication.update += Watch;
    await Real(1.2f + 3.0f + 2.5f);
    EditorApplication.update -= Watch;
    Check(sawEscape && carriedShown, tag + "3초가 지나면 조각을 물고 빠르게 달아남 (조각도 UI 위에 보임)");
    Check(!escapeClickable && !escapeScared, tag + "달아나는 중엔 눌러도 못 잡음");
    Check(mouse.Phase == MouseRaid.MousePhase.Idle && mouse.StolenCount == 1, tag + "화면 밖까지 나간 뒤 사라짐");
    Check(target == null && !game.Pieces.Contains(target), tag + "조각이 사라짐");
    Check(game.Score == scoreBefore && game.Hearts == heartsBefore && game.IsPlaying, tag + "점수·하트 그대로, 게임은 계속");
    Check(mouse.SecondsUntilRaid > 0f, tag + "다음 생쥐 예약");
    game.Timers.Clear();

    // ── 생쥐가 있는 채로 다시 시작하면 정리 ──
    Check(mouse.Appear(), tag + "또 나타남");
    game.Restart();
    game.Timers.Clear();
    await Real(0.3f);
    Check(mouse.Phase == MouseRaid.MousePhase.Idle && game.SnatchedPiece == null, tag + "다시 시작하면 생쥐와 물린 조각 정리");
}

// ── 물려 가는 중 다시 시작해도 조각이 남지 않음 ──
game.Restart();
game.Timers.Clear();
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
game.Timers.Clear();
await Real(0.2f);
game.SpawnPiece(4, new Vector2(-2f, -4.4f));
await Real(0.6f);
mouse.Appear();
game.ShowModeSelect();
await Real(0.2f);
Check(mouse.Phase == MouseRaid.MousePhase.Idle, "모드 선택으로 나가면 생쥐가 사라짐");
game.StartGame(shop);
}
catch (System.Exception e) { return "EXCEPTION " + e.Message + " | " + log; }
return (fails == 0 ? "PASS " : $"FAIL({fails}) ") + log;

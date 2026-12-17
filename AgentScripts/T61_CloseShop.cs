// Play Mode (#61): 영업 모드 매장 문 닫기. 버튼은 onClick으로 누른다 (PauseView 연결까지 확인).
// 클래식에서는 버튼 숨김 → 영업 모드에서 버튼 보임 → 확인 창 열기·취소 → 재개하면 확인 창 닫힘
// → 마감하기 → GameOver·최고 점수 제출·신기록·시간 복구·문구 → 다시 하기로 ClosedByPlayer 초기화.
// 테스트가 끝나면 최고 점수를 원래 값으로 되돌린다.
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var log = new System.Text.StringBuilder();
int fails = 0;
void Check(bool ok, string what) { if (!ok) fails++; log.Append(ok ? "OK " : "FAIL ").Append(what).Append("; "); }
async System.Threading.Tasks.Task Real(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;

var game = Object.FindFirstObjectByType<GameManager>();
var flow = Object.FindFirstObjectByType<ScreenFlow>();
var view = Object.FindFirstObjectByType<PauseView>();
var hud = Object.FindFirstObjectByType<Hud>();
T Field<T>(string name) where T : class => typeof(PauseView).GetField(name, F).GetValue(view) as T;
var panel = Field<GameObject>("panel");
var resume = Field<Button>("resumeButton");
var closeShop = Field<Button>("closeShopButton");
var confirm = Field<GameObject>("closeShopConfirm");
var ok = Field<Button>("confirmCloseButton");
var cancel = Field<Button>("cancelCloseButton");
Check(closeShop && confirm && ok && cancel, "PauseView 연결");
var gameOverText = typeof(Hud).GetField("gameOverText", F).GetValue(hud) as TMP_Text;
string selfClosed = (string)typeof(Hud).GetField("selfClosedMessage", F).GetValue(hud);
string closed = (string)typeof(Hud).GetField("closedMessage", F).GetValue(hud);
var classic = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ClassicRuleSet.asset");
var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");
var scores = (ScoreKeeper)typeof(GameManager).GetProperty("Scores", F).GetValue(game);

int classicBest = BestScores.Get(classic), shopBest = BestScores.Get(shop);
int big = shopBest + 100000;

async System.Threading.Tasks.Task Start(RuleSet rules)
{
    if (game.State == GameManager.GameState.Title || game.State == GameManager.GameState.GameOver)
    { flow.ToModeSelect(); await Wait.Until(() => !flow.IsTransitioning, 10000); }
    else if (game.IsPaused) { flow.ToModeSelect(); await Wait.Until(() => !flow.IsTransitioning, 10000); }
    flow.StartMode(rules);
    await Wait.Until(() => !flow.IsTransitioning, 10000);
    game.SpawnPiece(3, new Vector2(0f, -3f));
}

try
{
    // ── 1. 클래식: 버튼 숨김, CloseShop 거부
    await Start(classic);
    flow.Pause();
    await Real(0.1f);
    Check(game.IsPaused && !closeShop.gameObject.activeInHierarchy, "클래식 일시정지 → 매장 문 닫기 버튼 숨김");
    Check(!flow.CloseShop() && game.IsPaused, "클래식에서는 CloseShop 안 됨");
    Check(BestScores.Get(classic) == classicBest, "클래식 최고 점수 그대로");

    // ── 2. 영업 모드: 플레이 중(일시정지 아님)에는 CloseShop 거부
    await Start(shop);
    Check(game.ReputationEnabled && game.IsPlaying, "영업 모드 시작");
    while (game.Score < big) scores.AddMergeScore(8);
    Check(!flow.CloseShop() && game.IsPlaying, "일시정지 아닐 때는 CloseShop 안 됨");

    // ── 3. 버튼 → 확인 창 → 취소
    flow.Pause();
    await Real(0.1f);
    Check(closeShop.gameObject.activeInHierarchy && !confirm.activeSelf, "영업 모드 일시정지 → 버튼 보임, 확인 창 닫힘");
    closeShop.onClick.Invoke();
    Check(confirm.activeInHierarchy, "버튼 → 확인 창 열림");
    cancel.onClick.Invoke();
    Check(!confirm.activeSelf && game.IsPaused && Time.timeScale == 0f, "계속 영업 → 확인 창만 닫힘, 일시정지 유지");

    // ── 4. 확인 창 연 채로 재개 → 다시 열면 확인 창 닫혀 있음
    closeShop.onClick.Invoke();
    resume.onClick.Invoke();
    await Real(0.1f);
    Check(game.IsPlaying && !confirm.activeSelf, "재개하면 확인 창도 닫힘");

    // ── 5. 마감하기
    flow.Pause();
    await Real(0.1f);
    int score = game.Score;
    closeShop.onClick.Invoke();
    ok.onClick.Invoke();
    await Real(0.1f);
    Check(game.State == GameManager.GameState.GameOver, "마감하기 → GameOver");
    Check(game.ClosedByPlayer, "ClosedByPlayer 켜짐");
    Check(Time.timeScale > 0f, "마감 뒤 시간 복구");
    Check(!panel.activeSelf && !confirm.activeSelf, "일시정지 패널·확인 창 닫힘");
    Check(game.IsNewRecord && BestScores.Get(shop) == score && game.BestScore == score, "최고 점수 제출·신기록");
    Check(gameOverText != null && gameOverText.text == selfClosed, $"폐점 문구 = 직접 마감 문구 ({gameOverText?.text})");
    Check(!flow.CloseShop(), "GameOver에서 CloseShop 다시 안 됨");

    // ── 6. 다시 하기 → 초기화, 시간 흐름
    flow.PlayAgain();
    await Wait.Until(() => !flow.IsTransitioning, 10000);
    Check(game.IsPlaying && !game.ClosedByPlayer && game.Score == 0, "다시 하기 → ClosedByPlayer 초기화");
    Check(Time.timeScale > 0f, "다시 하기 → 시간 흐름");
    float t0 = Time.time;
    await Real(0.3f);
    Check(Time.time > t0, "게임 시간이 실제로 흐름");

    // ── 7. 하트 소진 폐점은 기존 문구
    var rep = typeof(GameManager).GetMethod("LoseHeart", F);
    for (int i = 0; i < 20 && game.State != GameManager.GameState.GameOver; i++)
        rep.Invoke(game, new object[] { GameManager.HeartLossCause.OrderFailed });
    await Real(0.1f);
    Check(game.State == GameManager.GameState.GameOver && !game.ClosedByPlayer, "하트 소진 폐점 → ClosedByPlayer 꺼짐");
    Check(gameOverText != null && gameOverText.text == closed, $"하트 소진 폐점 문구 = 기존 문구 ({gameOverText?.text})");
}
finally
{
    PlayerPrefs.SetInt(BestScores.KeyOf(classic), classicBest);
    PlayerPrefs.SetInt(BestScores.KeyOf(shop), shopBest);
    PlayerPrefs.Save();
}
return $"fails={fails} | {log}";

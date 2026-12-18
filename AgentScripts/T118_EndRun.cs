// Play Mode (#118): 클래식 모드 "기록 저장하고 끝내기". 버튼은 onClick으로 누른다.
// 신기록이면 저장되고 게임오버(신기록), 최고 점수 이하면 저장 없이 게임오버. 영업 모드에서는 안 보임.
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
T Field<T>(string name) where T : class => typeof(PauseView).GetField(name, F).GetValue(view) as T;
var endRun = Field<Button>("endRunButton");
var label = Field<TMP_Text>("endRunLabel");
Check(endRun && label, "PauseView 연결");
var classic = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ClassicRuleSet.asset");
var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");
var scores = (ScoreKeeper)typeof(GameManager).GetProperty("Scores", F).GetValue(game);
int bestBefore = BestScores.Get(classic);

async System.Threading.Tasks.Task Start(RuleSet rules, int score)
{
    if (game.State == GameManager.GameState.Title) { flow.ToModeSelect(); await Wait.Until(() => !flow.IsTransitioning, 10000); }
    else if (game.State != GameManager.GameState.Ready) { flow.ToModeSelect(); await Wait.Until(() => !flow.IsTransitioning, 10000); }
    flow.StartMode(rules);
    await Wait.Until(() => !flow.IsTransitioning, 10000);
    while (game.Score < score) scores.AddMergeScore(8);
    flow.Pause();
    await Real(0.1f);
}

try
{
    PlayerPrefs.SetInt(BestScores.KeyOf(classic), 50); PlayerPrefs.Save();
    // 1. 신기록
    await Start(classic, 200);
    Check(endRun.gameObject.activeInHierarchy, "클래식 일시정지 → 끝내기 버튼 보임");
    Check(label.text == "기록 저장하고 끝내기", "신기록이면 저장 문구: " + label.text);
    endRun.onClick.Invoke();
    await Real(0.1f);
    Check(game.State == GameManager.GameState.GameOver && game.IsNewRecord, "끝내기 → 게임오버 + 신기록");
    Check(BestScores.Get(classic) == game.Score && game.Score >= 200, "신기록 점수가 저장됨");
    Check(Time.timeScale > 0f, "시간 정상화");

    // 2. 신기록 아님
    int best = BestScores.Get(classic);
    await Start(classic, 0);
    Check(game.Score < best, "새 판 점수 < 최고 점수");
    Check(label.text == "저장 없이 끝내기", "신기록 아니면 저장 없음 문구: " + label.text);
    endRun.onClick.Invoke();
    await Real(0.1f);
    Check(game.State == GameManager.GameState.GameOver && !game.IsNewRecord, "끝내기 → 게임오버, 신기록 아님");
    Check(BestScores.Get(classic) == best, "최고 점수 그대로");

    // 3. 영업 모드에서는 버튼 숨김
    await Start(shop, 0);
    Check(!endRun.gameObject.activeSelf, "영업 모드 → 끝내기 버튼 숨김");
    Check(!game.EndRun(), "영업 모드 EndRun 거부");
    flow.Resume();
}
finally
{
    PlayerPrefs.SetInt(BestScores.KeyOf(classic), bestBefore);
    PlayerPrefs.Save();
}
return $"fails={fails} | {log}";

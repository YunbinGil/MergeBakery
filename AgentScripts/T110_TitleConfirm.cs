// Play Mode (#110): 일시정지 패널 "타이틀로 돌아가기" 확인 창. 누르면 확인 창만 뜨고 판은 그대로,
// 계속 플레이는 창만 닫고, 돌아가기는 타이틀로 간다. 재개하면 확인 창도 닫힌다.
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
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
var title = Field<Button>("titleButton");
var confirm = Field<GameObject>("titleConfirm");
var ok = Field<Button>("confirmTitleButton");
var cancel = Field<Button>("cancelTitleButton");
var resume = Field<Button>("resumeButton");
Check(title && confirm && ok && cancel, "연결");
var classic = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ClassicRuleSet.asset");
try
{
    if (game.State == GameManager.GameState.Title) { flow.ToModeSelect(); await Wait.Until(() => !flow.IsTransitioning, 10000); }
    flow.StartMode(classic);
    await Wait.Until(() => !flow.IsTransitioning, 10000);
    game.SpawnPiece(3, new Vector2(0f, -3f));
    flow.Pause(); await Real(0.1f);
    Check(game.IsPaused && !confirm.activeSelf, "일시정지, 확인 창 닫힘");
    title.onClick.Invoke(); await Real(0.1f);
    Check(confirm.activeSelf && game.IsPaused, "타이틀 버튼 → 확인 창만 뜸, 판 그대로");
    cancel.onClick.Invoke(); await Real(0.1f);
    Check(!confirm.activeSelf && game.IsPaused && game.Pieces.Count > 0, "계속 플레이 → 창만 닫힘");
    title.onClick.Invoke(); resume.onClick.Invoke(); await Real(0.1f);
    Check(game.State == GameManager.GameState.Playing && !confirm.activeSelf, "재개하면 확인 창도 닫힘");
    flow.Pause(); await Real(0.1f);
    Check(!confirm.activeSelf, "다시 일시정지하면 확인 창 닫힌 채 시작");
    title.onClick.Invoke(); await Real(0.1f);
    ok.onClick.Invoke();
    await Wait.Until(() => !flow.IsTransitioning, 10000); await Real(0.1f);
    Check(game.State == GameManager.GameState.Title && !confirm.activeSelf, "돌아가기 → 타이틀, 확인 창 닫힘");
}
finally { Time.timeScale = 1f; }
return (fails == 0 ? "PASS " : $"FAIL({fails}) ") + log;

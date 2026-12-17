// Play Mode (#72): 모드 선택 뒤로 가기, 플레이 중 도움말 버튼·키 확인.
// - 모드 선택: 뒤로 가기 버튼·Esc로 타이틀, 룰지가 열려 있으면 Esc는 룰지만 닫는다, 도움말 키로 열고 닫는다
// - 플레이 중: 도움말 버튼은 일시정지 버튼 왼쪽에 보이고, 누르면 일시정지 + 룰지(클래식 1장, 영업 2장), 일시정지 패널은 숨김
//   닫으면(X·Esc·도움말 키) 이어서 플레이
// - 일시정지 중 도움말 키: 패널 대신 룰지, 닫으면 일시정지 패널로
// - 판매 중에는 열리지 않는다
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
EditorApplication.isPaused = false;
var game = Object.FindFirstObjectByType<GameManager>();
var flow = Object.FindFirstObjectByType<ScreenFlow>();
var view = Object.FindFirstObjectByType<RulebookView>();
var pauseView = Object.FindFirstObjectByType<PauseView>();
var modeView = Object.FindFirstObjectByType<ModeSelectView>();
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
async System.Threading.Tasks.Task Settle() { await Wait.Until(() => !flow.IsTransitioning, 60000); await Secs(0.1f); }
var fails = new List<string>();
void Check(bool ok, string what) { if (!ok) fails.Add(what); }
T Field<T>(Object o, string name) where T : Object => (T)new SerializedObject(o).FindProperty(name).objectReferenceValue;
void Call(Object o, string method) => o.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(o, new object[] { default(InputAction.CallbackContext) });
void Esc() => Call(flow, "OnPausePerformed");
void HelpKey() => Call(view, "OnHelpPerformed");

var back = Field<Button>(modeView, "backButton");
var help = Field<Button>(view, "playButton");
var pauseButton = Field<Button>(pauseView, "pauseButton");
var pausePanel = Field<GameObject>(pauseView, "panel");
var close = Field<Button>(view, "closeButton");
var helpAction = Field<InputActionReference>(view, "helpAction");
Check(helpAction != null && helpAction.action.bindings.Count >= 1, "도움말 키 바인딩 없음");
var classic = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ClassicRuleSet.asset");
var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");

// ── 모드 선택
await Settle();
if (game.State != GameManager.GameState.Ready) { if (game.HasStarted) game.ShowModeSelect(); else flow.ToModeSelect(); await Settle(); }
Check(game.State == GameManager.GameState.Ready, "모드 선택으로 못 감");
Check(back.gameObject.activeInHierarchy, "뒤로 가기 버튼 안 보임");
Check(!help.gameObject.activeInHierarchy, "모드 선택에서 도움말(플레이) 버튼이 보임");
back.onClick.Invoke(); await Settle();
Check(game.State == GameManager.GameState.Title, $"뒤로 가기 → {game.State}");
flow.ToModeSelect(); await Settle();

HelpKey();
Check(view.IsOpen && view.Page == 0, "모드 선택: 도움말 키로 안 열림");
HelpKey();
Check(!view.IsOpen, "모드 선택: 도움말 키로 안 닫힘");
HelpKey(); Esc(); await Settle();
Check(!view.IsOpen && game.State == GameManager.GameState.Ready, $"모드 선택: 룰지 열린 채 Esc → open={view.IsOpen} {game.State}");
Esc(); await Settle();
Check(game.State == GameManager.GameState.Title, $"모드 선택 Esc → {game.State}");
flow.ToModeSelect(); await Settle();

// ── 클래식 플레이
flow.StartMode(classic); await Settle();
Check(game.State == GameManager.GameState.Playing, "클래식 시작 안 됨");
Check(help.gameObject.activeInHierarchy && help.interactable, "플레이 중 도움말 버튼 안 보임/안 눌림");
var hr = (RectTransform)help.transform; var pr = (RectTransform)pauseButton.transform;
var hw = new Vector3[4]; var pw = new Vector3[4]; hr.GetWorldCorners(hw); pr.GetWorldCorners(pw);
Check(hw[2].x < pw[0].x, "도움말 버튼이 일시정지 버튼 왼쪽에 있지 않음");
float hy = (hw[0].y + hw[1].y) / 2f, py = (pw[0].y + pw[1].y) / 2f;
Check(Mathf.Abs(hy - py) < 1f, $"세로 가운데 어긋남 {hy} vs {py}");

help.onClick.Invoke(); await Secs(0.2f);
Check(game.State == GameManager.GameState.Paused && view.IsOpen && view.Page == 0, $"도움말 버튼 → {game.State} open={view.IsOpen} page={view.Page}");
Check(!pausePanel.activeSelf, "룰지가 열렸는데 일시정지 패널이 보임");
close.onClick.Invoke(); await Secs(0.2f);
Check(game.State == GameManager.GameState.Playing && !view.IsOpen && !pausePanel.activeSelf, $"X → {game.State} panel={pausePanel.activeSelf}");

HelpKey(); await Secs(0.1f);
Check(game.State == GameManager.GameState.Paused && view.IsOpen, "플레이 중 도움말 키로 안 열림");
Esc(); await Secs(0.2f);
Check(game.State == GameManager.GameState.Playing && !view.IsOpen, $"룰지 Esc → {game.State} open={view.IsOpen}");
HelpKey(); HelpKey(); await Secs(0.2f);
Check(game.State == GameManager.GameState.Playing && !view.IsOpen, "도움말 키 두 번 → 플레이로 안 돌아감");

// 일시정지 중
flow.Pause(); await Secs(0.2f);
Check(pausePanel.activeSelf && !help.gameObject.activeInHierarchy, "일시정지: 패널 안 보이거나 도움말 버튼이 보임");
HelpKey(); await Secs(0.1f);
Check(view.IsOpen && !pausePanel.activeSelf && game.State == GameManager.GameState.Paused, "일시정지 중 도움말 키");
Esc(); await Secs(0.2f);
Check(!view.IsOpen && pausePanel.activeSelf && game.State == GameManager.GameState.Paused, $"일시정지 룰지 Esc → open={view.IsOpen} panel={pausePanel.activeSelf} {game.State}");
flow.Resume(); await Secs(0.2f);

// 룰지 연 채 판을 떠나면 닫힌다
HelpKey(); await Secs(0.1f);
game.ShowModeSelect(); await Settle();
Check(!view.IsOpen && game.State == GameManager.GameState.Ready, $"판을 떠나도 룰지가 열림 {game.State}");

// ── 영업: 2장부터, 판매 중에는 안 열림
flow.StartMode(shop); await Settle();
help.onClick.Invoke(); await Secs(0.1f);
Check(view.IsOpen && view.Page == 1, $"영업 모드 도움말 → page={view.Page}");
HelpKey(); await Secs(0.2f);
Check(game.State == GameManager.GameState.Playing, "영업: 닫은 뒤 플레이 아님");
if (game.BeginSelling(0))
{
    HelpKey(); await Secs(0.1f);
    Check(!view.IsOpen && game.State == GameManager.GameState.Selling, "판매 중 도움말 키로 열림");
    Check(!help.interactable, "판매 중 도움말 버튼이 눌림");
    game.CancelSelling();
}
else fails.Add("판매 시작 못 함 (확인 생략)");

game.ShowModeSelect(); await Settle();
return fails.Count == 0 ? "PASS" : "FAIL\n" + string.Join("\n", fails);

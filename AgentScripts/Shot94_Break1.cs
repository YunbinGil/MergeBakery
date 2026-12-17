// Play Mode (#94): 룰지 5장(오븐 고장) 캡처 1/4. 클래식으로 시작해 쿠키·도넛 몇 개를 두고 오븐을 고장 낸 직후(알림 배너)에서 일시정지.
// 이어서 Shot94_Break2.cs(말풍선 DRAG + 빛나는 쿠키), Shot94_Break3.cs(온도 맞추기), Shot94_Break4.cs(반죽 소나기).
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
EditorApplication.isPaused = false;
var game = Object.FindFirstObjectByType<GameManager>();
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
var rules = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ClassicRuleSet.asset");
if (game.State == GameManager.GameState.Title) game.ShowModeSelect();
await Secs(0.2f);
game.StartGame(rules);
await Secs(0.4f);
const float Floor = -5f;
float R(int t) => game.Config.Get(t).radius;
game.SpawnPiece(3, new Vector2(-1.8f, Floor + R(3)));
game.SpawnPiece(3, new Vector2(1.6f, Floor + R(3)));
game.SpawnPiece(4, new Vector2(-0.2f, Floor + R(4)));
game.SpawnPiece(5, new Vector2(2.4f, Floor + R(5) + 1.2f));
await Secs(1.5f);
var oven = Object.FindFirstObjectByType<OvenBreakdown>();
bool ok = oven.Break();
await Secs(0.7f);
EditorApplication.isPaused = true;
return $"broken={oven.IsBroken} ok={ok}";

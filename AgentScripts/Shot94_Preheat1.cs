// Play Mode (#94): 룰지 7장(오븐 예열) 캡처 1/3. 클래식으로 시작해 쿠키~웨딩케이크를 두고, 예열에 넣을 수 있는 도넛~홀케이크가 빛날 때 일시정지.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
EditorApplication.isPaused = false;
var game = Object.FindFirstObjectByType<GameManager>();
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
const float Floor = -5f;
float R(int t) => game.Config.Get(t).radius;
var classic = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ClassicRuleSet.asset");
if (game.State == GameManager.GameState.Title) game.ShowModeSelect();
await Secs(0.2f);
game.StartGame(classic);
await Secs(0.4f);
game.SpawnPiece(3, new Vector2(-2.4f, Floor + R(3)));
game.SpawnPiece(4, new Vector2(-1.0f, Floor + R(4)));
game.SpawnPiece(5, new Vector2(0.5f, Floor + R(5)));
game.SpawnPiece(6, new Vector2(-1.6f, Floor + R(6) * 2f + 0.8f));
game.SpawnPiece(7, new Vector2(2.2f, Floor + R(7)));
await Secs(1.8f);
EditorApplication.isPaused = true;
return "ok";

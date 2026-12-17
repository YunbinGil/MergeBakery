// Play Mode (#94): 룰지 6장(생쥐 출몰) 캡처. 영업으로 시작해 가장 높은 단계(웨딩케이크)를 노리는 생쥐가 조각을 물고 끌고 갈 때 일시정지.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
EditorApplication.isPaused = false;
var game = Object.FindFirstObjectByType<GameManager>();
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
const float Floor = -5f;
float R(int t) => game.Config.Get(t).radius;
var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");
if (game.State == GameManager.GameState.Title) game.ShowModeSelect();
await Secs(0.2f);
game.StartGame(shop);
await Secs(0.4f);
game.SpawnPiece(3, new Vector2(-2.2f, Floor + R(3)));
game.SpawnPiece(5, new Vector2(-0.6f, Floor + R(5)));
game.SpawnPiece(8, new Vector2(1.5f, Floor + R(8)));
await Secs(1.2f);
var mouse = Object.FindFirstObjectByType<MouseRaid>();
bool ok = mouse.Appear();
await Wait.Until(() => mouse.Phase == MouseRaid.MousePhase.Drag, 5000);
await Secs(0.9f);
EditorApplication.isPaused = true;
return $"appear={ok} phase={mouse.Phase}";

// Play Mode (#64): 룰지 4장 "매장 문 닫기" 항목 캡처용. 영업 모드로 시작해 조각 몇 개를 두고 일시정지 패널을 연 뒤
// 에디터를 일시정지한다. 그다음 `unity command capture game_view --width 1920 --height 1080 --output-path <캡처 폴더>/close.png`.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
EditorApplication.isPaused = false;
var game = Object.FindFirstObjectByType<GameManager>();
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");
if (game.State == GameManager.GameState.Title) game.ShowModeSelect();
await Secs(0.2f);
game.StartGame(shop);
await Secs(0.4f);
const float Floor = -5f;
float R(int t) => game.Config.Get(t).radius;
game.SpawnPiece(5, new Vector2(1.2f, Floor + R(5)));
game.SpawnPiece(3, new Vector2(-2.2f, Floor + R(3)));
game.SpawnPiece(1, new Vector2(-0.6f, -1.5f));
await Secs(1.2f);
game.Pause();
await Secs(0.6f); // 패널 나타나기
EditorApplication.isPaused = true;
return $"state={game.State}";

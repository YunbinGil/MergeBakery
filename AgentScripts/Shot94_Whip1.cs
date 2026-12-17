// Play Mode (#94): 룰지 6장(휘핑 소나기) 캡처 1/2. 영업으로 시작해 판매 3건을 센 게이지(절반)에서 일시정지. 이어서 Shot94_Whip2.cs.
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
game.SpawnPiece(4, new Vector2(-1.5f, Floor + R(4)));
var whip = Object.FindFirstObjectByType<WhipShower>();
for (int i = 0; i < 3; i++) whip.CountSale();
await Secs(1.0f);
EditorApplication.isPaused = true;
return $"progress={whip.Progress} shown={whip.IsGaugeShown}";

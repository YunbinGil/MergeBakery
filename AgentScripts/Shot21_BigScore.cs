// Play Mode (#21): 클래식 판에 조각 몇 개를 두고 점수를 7자리로 올려, 점수 패널이 글자 길이에 맞춰 늘어나는지 본다.
using System.Reflection;
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var game = Object.FindFirstObjectByType<GameManager>();
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
var classic = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ClassicRuleSet.asset");
if (game.State == GameManager.GameState.Title) game.ShowModeSelect();
await Secs(0.2f);
if (game.State == GameManager.GameState.Ready) game.StartGame(classic);
await Secs(0.5f);
float floor = -5f;
game.SpawnPiece(7, new Vector2(-1.5f, floor + game.Config.Get(7).radius));
game.SpawnPiece(5, new Vector2(1.6f, floor + game.Config.Get(5).radius));
game.SpawnPiece(2, new Vector2(2.8f, 0f));
game.SpawnPiece(DropSpec.Dough, new Vector2(0.4f, 1f));
var scores = typeof(GameManager).GetProperty("Scores", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance).GetValue(game);
scores.GetType().GetMethod("Add", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance).Invoke(scores, new object[] { 1234567 });
await Secs(1.2f);
return $"score={game.Score}";

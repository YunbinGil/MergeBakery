// Play Mode (#27): 손맛 확인용 판. 클래식으로 바닥에 조각 몇 개를 놓고, 쿠키 둘을 머지시켜 그림이 가장 크게
// 튀어나온 순간에 에디터를 일시정지한다. 가이드선은 포인터 x를 따른다.
// 그다음 `unity command capture game_view --output-path ...`로 찍고 일시정지를 푼다.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var game = Object.FindFirstObjectByType<GameManager>();
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
var classic = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ClassicRuleSet.asset");
if (game.State == GameManager.GameState.Title) game.ShowModeSelect();
if (game.State == GameManager.GameState.Ready) { game.StartGame(classic); await Secs(0.4f); }
game.Restart();
await Secs(0.7f);
float R(int t) => game.Config.Get(t).radius;
game.SpawnPiece(5, new Vector2(-2.6f, -5f + R(5)));
game.SpawnPiece(1, new Vector2(2.9f, -5f + R(1)));
await Secs(0.8f);
Piece made = null;
System.Action<int, bool, Vector2> onMerged = (t, d, p) => { foreach (var piece in game.Pieces) if (piece.Tier == t && !piece.IsMerging) made = piece; };
game.Merged += onMerged;
game.SpawnPiece(3, new Vector2(0.9f - R(3) * 0.95f, -5f + R(3)));
game.SpawnPiece(3, new Vector2(0.9f + R(3) * 0.95f, -5f + R(3)));
await Wait.Until(() => made != null, 10000);
game.Merged -= onMerged;
await Wait.Until(() => made.Visual.localScale.x >= 1.12f, 2000);
EditorApplication.isPaused = true;
return $"paused, visual={made.Visual.localScale.x:0.00}";

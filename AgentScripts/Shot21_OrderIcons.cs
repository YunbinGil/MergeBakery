// Play Mode (#21): ShotUi_Shop.cs 다음에 실행. 판매 중인 카드의 첫 품목 조각을 판에 만들어 골라, 품목 그림에 체크 배지가 붙는지 본다.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var game = Object.FindFirstObjectByType<GameManager>();
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
game.CancelSelling();
int tier = game.Orders[0].TierAt(0);
var piece = game.SpawnPiece(tier, new Vector2(-2.3f, 0.5f));
await Secs(1.0f);
game.BeginSelling(0);
await Secs(0.1f);
bool picked = game.ToggleSelect(piece);
await Secs(0.3f);
return $"tier={tier} picked={picked}";

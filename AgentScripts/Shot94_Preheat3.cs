// Play Mode (#94): 룰지 7장 캡처 3/3. Preheat2 이어서 예열을 끝내 "BAKE" 바로 굽기 중(반죽도 두어)일 때 일시정지.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
EditorApplication.isPaused = false;
var game = Object.FindFirstObjectByType<GameManager>();
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
const float Floor = -5f;
float R(int t) => game.Config.Get(t).radius;
var pre = Object.FindFirstObjectByType<OvenPreheat>();
pre.Cancel();
game.SpawnPiece(DropSpec.Dough, new Vector2(0.9f, 1.0f));
bool ok = pre.Begin(7);
await Wait.Until(() => pre.IsInstantBaking, 8000);
await Secs(0.7f);
EditorApplication.isPaused = true;
return $"begin={ok} baking={pre.IsInstantBaking} remain={pre.InstantBakeRemaining}";

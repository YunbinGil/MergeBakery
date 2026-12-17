// Play Mode (#94): 룰지 5장 캡처 3/4. 온도 맞추기 화면(바늘·초록 구간)에서 일시정지. 바늘은 초록 구간 안에 둔다.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
EditorApplication.isPaused = false;
var game = Object.FindFirstObjectByType<GameManager>();
var temp = Object.FindFirstObjectByType<OvenTempGame>(FindObjectsInactive.Include);
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
bool began = game.BeginMinigame();
temp.Begin(game.Rules.NeedlePeriod, game.Rules.NeedleGreenRatio, ok => { });
await Wait.Until(() => { var g = temp.GreenRange; return temp.NeedleValue > g.x + 0.02f && temp.NeedleValue < g.y - 0.02f; }, 5000);
EditorApplication.isPaused = true;
return $"began={began} needle={temp.NeedleValue} green={temp.GreenRange}";

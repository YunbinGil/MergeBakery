// Play Mode (#94): 룰지 5장 캡처 4/4. 온도 맞추기를 접고 반죽 소나기를 쏟아 알림·반죽이 보일 때 일시정지.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
EditorApplication.isPaused = false;
var game = Object.FindFirstObjectByType<GameManager>();
var temp = Object.FindFirstObjectByType<OvenTempGame>(FindObjectsInactive.Include);
var oven = Object.FindFirstObjectByType<OvenBreakdown>();
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
temp.Cancel();
game.EndMinigame();
await Secs(0.3f);
bool ok = oven.Shower();
await Secs(1.1f);
EditorApplication.isPaused = true;
return $"shower={ok} state={game.State}";

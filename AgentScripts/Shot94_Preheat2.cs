// Play Mode (#94): 룰지 7장 캡처 2/3. Preheat1 이어서 도넛으로 예열을 켜고 풀무를 몇 번 눌러, 오븐 말풍선 "HEAT"·게이지·풀무가 보일 때 일시정지.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
EditorApplication.isPaused = false;
var game = Object.FindFirstObjectByType<GameManager>();
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
const float Floor = -5f;
float R(int t) => game.Config.Get(t).radius;
var pre = Object.FindFirstObjectByType<OvenPreheat>();
bool ok = pre.Begin(4);
await Secs(0.8f);
pre.Pump(); pre.Pump(); pre.Pump();
await Secs(0.5f);
EditorApplication.isPaused = true;
return $"begin={ok} heating={pre.IsPreheating} bellows={pre.IsBellowsShown} remain={pre.PreheatRemaining}";

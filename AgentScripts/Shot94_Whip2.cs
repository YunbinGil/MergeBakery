// Play Mode (#94): 룰지 6장(휘핑 소나기) 캡처 2/2. Whip1 이어서 판매 3건을 더 세 소나기를 시작하고, 휘핑크림이 떨어지는 중에 일시정지.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
EditorApplication.isPaused = false;
var game = Object.FindFirstObjectByType<GameManager>();
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
const float Floor = -5f;
float R(int t) => game.Config.Get(t).radius;
var whip = Object.FindFirstObjectByType<WhipShower>();
for (int i = 0; i < 3; i++) whip.CountSale();
await Secs(3.0f);
EditorApplication.isPaused = true;
return $"showering={whip.IsShowering}";

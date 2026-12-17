// Play Mode (#94): 룰지 5장 캡처 2/4. Shot94_Break1 이어서: 알림이 사라지고 오븐 말풍선 "DRAG"와 빛나는 쿠키가 보일 때 일시정지.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
EditorApplication.isPaused = false;
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
await Secs(2.5f);
EditorApplication.isPaused = true;
return "ok";

// Play Mode (#23): 파티클 확인용 판. 왼쪽에 도넛 머지(작은 단계), 오른쪽에 홀케이크 둘 → 웨딩케이크 완성을 동시에 일으키고,
// 터진 직후 에디터를 일시정지한다. 그다음 `unity command capture game_view --output-path ...`로 찍고 일시정지를 푼다.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var game = Object.FindFirstObjectByType<GameManager>();
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
const float delay = 0.12f;
game.Restart();
await Secs(0.3f);
float R(int t) => game.Config.Get(t).radius;
int merges = 0;
System.Action<int, bool, Vector2> onMerged = (t, d, p) => merges++;
game.Merged += onMerged;
game.SpawnPiece(3, new Vector2(-2.6f - R(3) * 0.95f, -5f + R(3)));
game.SpawnPiece(3, new Vector2(-2.6f + R(3) * 0.95f, -5f + R(3)));
game.SpawnPiece(7, new Vector2(1.2f - R(7) * 0.95f, -5f + R(7)));
game.SpawnPiece(7, new Vector2(1.2f + R(7) * 0.95f, -5f + R(7)));
await Wait.Until(() => merges >= 2, 10000);
game.Merged -= onMerged;
await Secs(delay);
EditorApplication.isPaused = true;
return $"paused after {delay}s, state={game.State}";

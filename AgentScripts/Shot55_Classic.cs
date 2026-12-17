// Play Mode (#55): 룰지 1장(클래식) 캡처용 판. 클래식으로 시작해 마카롱 두 개·쿠키(머지 설명), 굽는 중인 반죽(굽기 게이지),
// 경계선에 걸친 조각(판정 게이지)을 놓고, 게이지가 반쯤 찼을 때 에디터를 일시정지한다.
// 그다음 `unity command capture game_view --width 1920 --height 1080 --output-path ...`로 찍고 에디터 일시정지를 푼다.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var game = Object.FindFirstObjectByType<GameManager>();
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
var classic = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ClassicRuleSet.asset");
if (game.State == GameManager.GameState.Title) game.ShowModeSelect();
await Secs(0.2f);
game.StartGame(classic);
await Secs(0.4f);
const float Floor = -5f;
float R(int t) => game.Config.Get(t).radius;
// 바닥에 띄엄띄엄: 마카롱, 마카롱, 쿠키 (서로 닿지 않게)
game.SpawnPiece(2, new Vector2(-2.9f, Floor + R(2)));
game.SpawnPiece(2, new Vector2(-1.75f, Floor + R(2)));
game.SpawnPiece(3, new Vector2(-0.35f, Floor + R(3)));
// 반죽 (오른쪽 바닥)
game.SpawnPiece(DropSpec.Dough, new Vector2(2.4f, Floor + 0.6f));
// 경계선에 걸친 머핀: 떨어지지 않게 고정
var pinned = game.SpawnPiece(5, new Vector2(1.0f, 3.1f));
var body = pinned.GetComponent<Rigidbody2D>();
body.bodyType = RigidbodyType2D.Kinematic;
body.linearVelocity = Vector2.zero;
await Secs(2.2f); // 유예 1초 + 판정 약 1.2초
EditorApplication.isPaused = true;
return $"state={game.State} deadline={game.DeadLineStatus} progress={game.DeadLineProgress:0.00}";

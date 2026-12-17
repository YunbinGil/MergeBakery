// Play Mode (#55): 룰지 영업 모드 장 캡처용 판. 영업으로 시작해 도넛 두 개를 머지(매출), 경계선에 고정한 조각으로 하트 하나를 잃게 하고,
// 바닥에 웨딩케이크(배달 버튼 켜짐: 매출 + 하트 1)와 휘핑크림을 둔 뒤 에디터를 일시정지한다. 그다음 game_view를 찍는다.
// 이어서 Shot55_Selling.cs로 판매 화면을 찍는다.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
EditorApplication.isPaused = false;
var game = Object.FindFirstObjectByType<GameManager>();
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");
if (game.State == GameManager.GameState.Title) game.ShowModeSelect();
await Secs(0.2f);
game.StartGame(shop);
await Secs(0.4f);
const float Floor = -5f;
float R(int t) => game.Config.Get(t).radius;
// 도넛 두 개 머지 → 머핀 (매출)
game.SpawnPiece(4, new Vector2(2.0f, Floor + R(4)));
game.SpawnPiece(4, new Vector2(2.0f, Floor + R(4) * 3f + 0.1f));
// 경계선에 걸친 쿠키를 고정 → 유예 1초 + 판정 2초 뒤 하트 -1 (그 조각만 사라짐)
var pinned = game.SpawnPiece(3, new Vector2(-1.0f, 3.1f));
var body = pinned.GetComponent<Rigidbody2D>();
body.bodyType = RigidbodyType2D.Kinematic;
body.linearVelocity = Vector2.zero;
await Secs(1.0f);
game.SpawnPiece(8, new Vector2(-2.2f, Floor + R(8)));
game.SpawnPiece(DropSpec.WhipCream, new Vector2(0.2f, Floor + R(2)));
await Wait.Until(() => game.Hearts < game.MaxHearts, 10000);
await Secs(1.2f); // 하트 피드백이 끝나게
EditorApplication.isPaused = true;
return $"hearts={game.Hearts}/{game.MaxHearts} score={game.Score} canDeliver={game.CanDeliver} gives={game.DeliveryGivesHeart}";

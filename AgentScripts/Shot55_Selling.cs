// Play Mode (#55): Shot55_Shop.cs 다음에 실행. 맨 위 주문 카드가 원하는 품목을 판에 만들고, 그 카드로 판매를 시작해
// 품목을 모두 고른다 (체크 표시·판매 버튼 켜짐·조각 밝기). 그다음 에디터를 일시정지하고 game_view를 찍는다.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
EditorApplication.isPaused = false;
var game = Object.FindFirstObjectByType<GameManager>();
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
var order = game.Orders[0];
var xs = new[] { 2.0f, -2.2f, 0.9f };
var made = new System.Collections.Generic.List<Piece>();
for (int i = 0; i < order.ItemCount; i++)
    made.Add(game.SpawnPiece(order.TierAt(i), new Vector2(xs[i], 1.0f)));
await Secs(1.6f);
game.BeginSelling(0);
await Secs(0.1f);
int picked = 0;
foreach (var p in made) if (p != null && game.ToggleSelect(p)) picked++;
await Secs(0.4f);
EditorApplication.isPaused = true;
return $"items={order.ItemCount} picked={picked} canSell={game.CanSell}";

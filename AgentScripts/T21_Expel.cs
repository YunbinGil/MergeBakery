using UnityEngine;
var game = Object.FindFirstObjectByType<GameManager>();
var log = new System.Text.StringBuilder();
async System.Threading.Tasks.Task Secs(float s) { await System.Threading.Tasks.Task.Delay((int)(s * 1000)); }
var rng = new System.Random(2);
int bad = 0, N = 10;
for (int t = 0; t < N; t++)
{
    game.Restart(); await Secs(0.2f);
    // 바닥을 덮는 조각들 위에, 작은 조각 몇 개를 끼워 두고 그 자리에 큰 조각을 바로 만든다 (연쇄 머지 끝의 상황)
    int bigTier = 6 + t % 3;
    for (int i = 0; i < 40; i++) { game.SpawnPiece(rng.Next(3, 6) == 4 ? 4 : (i % 2 == 0 ? 3 : 5), new Vector2((float)(rng.NextDouble() * 6 - 3), -3f + (float)rng.NextDouble() * 5)); await Secs(0.08f); }
    await Secs(2f);
    var smalls = new System.Collections.Generic.List<Piece>();
    for (int i = 0; i < 3; i++) smalls.Add(game.SpawnPiece(rng.Next(0, 2), new Vector2(0.3f * i - 0.3f, -2.5f)));
    await Secs(0.1f);
    var big = game.SpawnPiece(bigTier, new Vector2(0f, -2.5f)); // 작은 조각들 한가운데에 큰 조각이 생긴다
    await Secs(4f);
    int inside = 0; string info = "";
    foreach (var s in smalls) if (s != null && big != null && big.ContainsPoint(s.Body.position)) { inside++; info += $" [{s.Tier}@({s.Body.position.x:F1},{s.Body.position.y:F1})]"; }
    if (inside > 0) bad++;
    log.Append($"t{t} bigTier={bigTier} pieces={game.Pieces.Count} insideAfter4s={inside}{info}\n");
}
log.Append($"bad={bad}/{N}");
return log.ToString();

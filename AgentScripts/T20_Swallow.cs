using UnityEngine;
var game = Object.FindFirstObjectByType<GameManager>();
var log = new System.Text.StringBuilder();
async System.Threading.Tasks.Task Secs(float s) { await System.Threading.Tasks.Task.Delay((int)(s * 1000)); }
var rng = new System.Random(9);
int trialsWith = 0, total = 0, chainMerges = 0, N = 8;
for (int t = 0; t < N; t++)
{
    game.Restart(); await Secs(0.2f);
    int merges = 0; System.Action<int, bool, Vector2> onM = (a, b, c) => merges++; game.Merged += onM;
    // 판을 작은 조각으로 꽉 채운다
    for (int i = 0; i < 70 && game.IsPlaying; i++) { game.SpawnPiece(rng.Next(0, 3), new Vector2((float)(rng.NextDouble() * 6 - 3), 0f + (float)rng.NextDouble() * 4)); await Secs(0.07f); }
    await Secs(1.5f);
    // 큰 조각 연쇄: 4,4 → 5, 5와 5 → 6 ... 이웃에 큰 조각을 미리 깔아 둔다
    float x0 = (float)(rng.NextDouble() * 2 - 1);
    foreach (int tier in new[] { 7, 6, 5, 4, 4 }) { game.SpawnPiece(tier, new Vector2(x0 + (float)(rng.NextDouble() - 0.5) * 1.5f, 4.0f)); await Secs(0.5f); }
    await Secs(6f);
    int swallowed = 0; string info = "";
    foreach (var a in game.Pieces) foreach (var b in game.Pieces)
    {
        if (a == b || b.Radius >= a.Radius) continue;
        if (a.ContainsPoint(b.Body.position)) { swallowed++; info += $" [{b.Kind}{b.Tier} in {a.Tier} @({b.Body.position.x:F1},{b.Body.position.y:F1})]"; }
    }
    game.Merged -= onM; chainMerges += merges;
    total += swallowed; if (swallowed > 0) trialsWith++;
    log.Append($"t{t} pieces={game.Pieces.Count} merges={merges} state={game.State} swallowed={swallowed}{info}\n");
}
log.Append($"withSwallow={trialsWith}/{N} total={total}");
return log.ToString();

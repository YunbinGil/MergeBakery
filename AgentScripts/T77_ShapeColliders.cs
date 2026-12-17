// Play Mode (#77): 머핀·파이·케이크·웨딩케이크·반죽은 스프라이트 모양 PolygonCollider2D, 나머지는 원 콜라이더.
// 1) 조각 종류마다 맞는 콜라이더, 콜라이더 높이 ≈ 그림 높이, TopY = 콜라이더 위쪽 끝
// 2) 머지로 단계가 바뀔 때 (도넛 → 머핀: 원 → 모양, 머핀 → 파이: 모양 → 다른 모양)
// 3) 반죽이 구워질 때 (반죽 모양 → 구워진 단계의 콜라이더)
// 4) 판매 클릭 (OverlapPoint): 가운데는 잡히고, 원이었으면 잡혔을 반죽 위 빈 곳은 안 잡힌다
// 5) 여러 조각을 쌓아 가라앉힌 뒤 떨림(속도)과 끼임(겹침)이 없는지 + 스크린샷
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
var game = Object.FindFirstObjectByType<GameManager>();
var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");
var log = new System.Text.StringBuilder();
int fails = 0;
void Check(bool ok, string what) { if (!ok) fails++; log.Append(ok ? "OK " : "FAIL ").Append(what).Append("; "); }
async System.Threading.Tasks.Task Secs(float s) { float t = Time.time + s; await Wait.Until(() => Time.time >= t, 60000); }
async System.Threading.Tasks.Task Real(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }

if (game.State == GameManager.GameState.Title) game.ShowModeSelect();
await Real(0.2f);
game.StartGame(shop);
await Real(0.6f);
if (game.Pieces.Count > 0) { game.Restart(); await Real(0.3f); }
var config = game.Config;
var floor = GameObject.Find("Floor").GetComponent<Collider2D>().bounds.max.y;

bool Expect(Piece p) => config.UsesShapeCollider(p.Kind switch
{
    PieceKind.Dough => DropSpec.Dough,
    PieceKind.WhipCream => DropSpec.WhipCream,
    _ => DropSpec.Normal(p.Tier),
});
bool ColliderOk(Piece p)
{
    var circle = p.GetComponent<CircleCollider2D>();
    return Expect(p) ? p.UsesShapeCollider && !circle.enabled : circle.enabled && !p.UsesShapeCollider;
}
// 모양 콜라이더의 높이가 그림의 불투명 높이와 1도트 안쪽으로 맞는지 (회전 0일 때)
string HeightInfo(Piece p)
{
    Physics2D.SyncTransforms();
    var col = p.UsesShapeCollider ? (Collider2D)p.GetComponent<PolygonCollider2D>() : p.GetComponent<CircleCollider2D>();
    return $"colH={col.bounds.size.y:F3} colW={col.bounds.size.x:F3} 2R={2 * p.Radius:F3}";
}

// 1) 종류별 콜라이더 (물리를 끈 채 판 밖에 두고 끝에 Restart가 치운다)
{
    var specs = Enumerable.Range(0, config.TierCount).Select(DropSpec.Normal).Append(DropSpec.WhipCream).Append(DropSpec.Dough).ToArray();
    var bad = new List<string>();
    foreach (var spec in specs)
    {
        var p = game.SpawnPiece(spec, new Vector2(0f, 30f));
        p.Body.simulated = false;
        Physics2D.SyncTransforms();
        if (!ColliderOk(p)) bad.Add(spec + " collider");
        if (p.UsesShapeCollider)
        {
            var poly = p.GetComponent<PolygonCollider2D>();
            float top = poly.bounds.max.y;
            if (Mathf.Abs(p.TopY - top) > 0.02f) bad.Add($"{spec} TopY {p.TopY:F3} vs {top:F3}");
            log.Append($"{spec}: shape {HeightInfo(p)} topGap={(p.Body.position.y + p.Radius) - p.TopY:F3}; ");
        }
        else if (!Mathf.Approximately(p.TopY, p.Body.position.y + p.Radius)) bad.Add(spec + " circle TopY");
    }
    int shapeKinds = specs.Count(s => config.UsesShapeCollider(s));
    Check(shapeKinds == 5, $"5 shape kinds (muffin, pie, cake, wedding cake, dough): {shapeKinds}");
    Check(bad.Count == 0, $"colliders per kind {string.Join(",", bad)}");
    game.Restart();
    await Real(0.3f);
}

// 2) 머지로 단계가 바뀔 때
async System.Threading.Tasks.Task<Piece> MergeTwo(int tier)
{
    float r = config.RadiusOf(DropSpec.Normal(tier));
    // 모양 콜라이더는 가장자리가 그림 폭보다 조금 안쪽일 수 있어 살짝 겹치게 놓는다
    var a = game.SpawnPiece(tier, new Vector2(-0.9f * r, floor + r + 0.05f));
    var b = game.SpawnPiece(tier, new Vector2(0.9f * r, floor + r + 0.05f));
    await Wait.Until(() => game.Pieces.Any(p => p.Kind == PieceKind.Normal && p.Tier == tier + 1), 5000);
    return game.Pieces.FirstOrDefault(p => p.Kind == PieceKind.Normal && p.Tier == tier + 1);
}
foreach (int tier in new[] { 4, 5, 6 })
{
    var merged = await MergeTwo(tier);
    Check(merged != null && ColliderOk(merged) && merged.UsesShapeCollider, $"merge {tier}+{tier} -> {tier + 1} uses its shape");
    if (merged != null)
    {
        var path = merged.GetComponent<PolygonCollider2D>().GetPath(0);
        var expected = Piece.ShapeOf(merged.GetComponentInChildren<SpriteRenderer>().sprite)[0];
        Check(path.Length == expected.Length && path.Zip(expected, (x, y) => (x - y).sqrMagnitude < 1e-6f).All(v => v),
            $"tier {tier + 1} polygon is its own sprite shape");
    }
    game.Restart();
    await Real(0.3f);
}

// 3) 반죽이 구워질 때 (굽기 시간을 줄여 기다린다). 구워진 단계에 맞게 바뀌고, 부푼 뒤에도 TopY가 맞는다.
{
    var bakedTiers = new List<int>();
    for (int i = 0; i < 4; i++)
    {
        var dough = game.SpawnPiece(DropSpec.Dough, new Vector2(-1.5f + i, floor + 0.6f));
        Check(dough.UsesShapeCollider, $"dough {i} starts with dough shape");
        dough.StartBaking(0.2f);
    }
    await Wait.Until(() => game.Pieces.All(p => p.Kind != PieceKind.Dough), 8000);
    await Secs(1.0f);
    Physics2D.SyncTransforms();
    foreach (var p in game.Pieces)
    {
        bakedTiers.Add(p.Tier);
        if (!ColliderOk(p)) Check(false, $"baked tier {p.Tier} collider");
        if (p.UsesShapeCollider && Mathf.Abs(p.TopY - p.GetComponent<PolygonCollider2D>().bounds.max.y) > 0.02f)
            Check(false, $"baked tier {p.Tier} TopY");
    }
    Check(game.Pieces.Count > 0, $"dough baked into tiers [{string.Join(",", bakedTiers)}]");
    game.Restart();
    await Real(0.3f);
}

// 4) 판매 클릭: OverlapPoint가 모양 콜라이더를 잡는다
{
    var dough = game.SpawnPiece(DropSpec.Dough, new Vector2(0f, 30f));
    dough.Body.simulated = true;
    dough.Body.bodyType = RigidbodyType2D.Kinematic;
    Physics2D.SyncTransforms();
    var c = dough.Body.position;
    var centerHit = Physics2D.OverlapPoint(c);
    var aboveHit = Physics2D.OverlapPoint(c + Vector2.up * dough.Radius * 0.95f);
    Check(centerHit != null && centerHit.GetComponent<Piece>() == dough, "click at dough center selects it");
    Check(aboveHit == null, "click in old circle gap above dough misses");
    game.Restart();
    await Real(0.3f);
}

// 5) 쌓기: 모양 조각과 작은 조각을 섞어 떨어뜨리고 가라앉힌 뒤 떨림·겹침 확인
{
    var rng = new System.Random(77);
    var drops = new[] { 7, 6, 5, 1, 6, 5, 2, 7, 0, 5, 6, 3 };
    float x0 = -1.6f;
    for (int i = 0; i < drops.Length; i++)
    {
        var spec = i % 4 == 3 ? DropSpec.Dough : DropSpec.Normal(drops[i]);
        var p = game.SpawnPiece(spec, new Vector2(x0 + (i % 4) * 1.05f + (float)rng.NextDouble() * 0.1f, floor + 1.2f + (i / 4) * 2.2f));
        if (p.Kind == PieceKind.Dough) p.StartBaking(999f); // 반죽 모양 그대로 쌓이게
        await Secs(0.15f);
    }
    await Secs(4f);
    var settled = game.Pieces.ToList();
    var speeds = new List<float>();
    for (int f = 0; f < 30; f++) // 0.5초 동안 최대 속도
    {
        await Secs(1f / 60f);
        speeds.Add(settled.Where(p => p != null).Max(p => p.Body.linearVelocity.magnitude));
    }
    float maxSpin = settled.Where(p => p != null).Max(p => Mathf.Abs(p.Body.angularVelocity));
    float worst = 0f;
    var cols = settled.Where(p => p != null).Select(p => p.UsesShapeCollider ? (Collider2D)p.GetComponent<PolygonCollider2D>() : p.GetComponent<CircleCollider2D>()).ToList();
    for (int i = 0; i < cols.Count; i++)
        for (int j = i + 1; j < cols.Count; j++)
        {
            var d = Physics2D.Distance(cols[i], cols[j]);
            if (d.isValid && d.distance < worst) worst = d.distance;
        }
    int asleep = settled.Count(p => p != null && p.Body.IsSleeping());
    log.Append($"pile n={settled.Count(p => p != null)} asleep={asleep} maxSpeed={speeds.Max():F4} maxSpin={maxSpin:F2} worstOverlap={worst:F4} state={game.State}; ");
    Check(speeds.Max() < 0.05f, "pile settles (no jitter)");
    Check(maxSpin < 5f, "pile not spinning");
    Check(worst > -0.05f, "no pieces stuck inside each other");
    ScreenCapture.CaptureScreenshot("Temp/t77_pile.png");
    await Real(0.4f);
}

game.Restart();
return $"fails={fails} | {log}";

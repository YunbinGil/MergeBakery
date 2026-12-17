// Play Mode (#48): 웨딩케이크만 스프라이트 실루엣 콜라이더를 쓴다.
// 0~7단계·반죽·휘핑크림은 원 콜라이더, 7단계 둘 머지 → 웨딩케이크는 PolygonCollider2D(원 꺼짐),
// 꼭짓점 수, TopY(경계선 판정용 위쪽 끝)가 콜라이더 bounds와 맞는지, 위에 떨어진 조각이 원 모양 빈 공간에 걸치지 않는지,
// 배달 연출(버튼 → 앞발 → CompleteDelivery)이 끝까지 되는지 확인한다.
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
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
Check(game.Pieces.Count == 0, "board starts empty");

int top = game.Config.MaxTier;
var floor = GameObject.Find("Floor").GetComponent<Collider2D>().bounds.max.y;
bool IsCircleOnly(Piece p) => p.GetComponent<CircleCollider2D>().enabled && !p.UsesShapeCollider;


// 2) 7단계 둘이 머지하면 웨딩케이크가 되고 원 → 실루엣 콜라이더
Piece cake;
{
    float r7 = game.Config.RadiusOf(DropSpec.Normal(top - 1));
    var a = game.SpawnPiece(top - 1, new Vector2(-r7, floor + r7 + 0.05f));
    var b = game.SpawnPiece(top - 1, new Vector2(r7, floor + r7 + 0.05f));
    Check(IsCircleOnly(a) && IsCircleOnly(b), "tier 7 uses circle");
    await Wait.Until(() => game.Pieces.Any(p => p.Kind == PieceKind.Normal && p.Tier == top), 5000);
    cake = game.Pieces.First(p => p.Kind == PieceKind.Normal && p.Tier == top);
    var shape = cake.GetComponent<PolygonCollider2D>();
    Check(cake.UsesShapeCollider && !cake.GetComponent<CircleCollider2D>().enabled, "merged cake: polygon on, circle off");
    int total = 0;
    var perPath = new System.Collections.Generic.List<int>();
    for (int i = 0; i < shape.pathCount; i++) { perPath.Add(shape.GetPath(i).Length); total += perPath[^1]; }
    var sprite = cake.GetComponentInChildren<SpriteRenderer>().sprite;
    var raw = new System.Collections.Generic.List<Vector2>();
    int rawTotal = 0;
    for (int i = 0; i < sprite.GetPhysicsShapeCount(); i++) { sprite.GetPhysicsShape(i, raw); rawTotal += raw.Count; }
    log.Append($"cake paths={shape.pathCount} verts={string.Join("+", perPath)} (raw {rawTotal}); ");
    Check(total >= 4 && total <= 40, $"vertex count reasonable ({total})");
    Check(shape.sharedMaterial == cake.GetComponent<CircleCollider2D>().sharedMaterial, "same physics material");

    await Secs(1.5f); // 가라앉기
    Physics2D.SyncTransforms();
    float boundsTop = shape.bounds.max.y;
    float spriteTop = cake.GetComponentInChildren<SpriteRenderer>().bounds.max.y;
    log.Append($"cake y={cake.Body.position.y:F3} rot={cake.Body.rotation:F1} TopY={cake.TopY:F3} boundsTop={boundsTop:F3} spriteTop={spriteTop:F3} circleTop={cake.Body.position.y + cake.Radius:F3} floorGap={shape.bounds.min.y - floor:F3}; ");
    Check(Mathf.Abs(cake.TopY - boundsTop) < 0.02f, "TopY matches collider bounds top");
    Check(cake.TopY <= spriteTop + 0.02f, "TopY within sprite rect");
    Check(Mathf.Abs(shape.bounds.min.y - floor) < 0.05f, "cake bottom rests on floor (no circle gap)");
}

// 3) 윗층 옆 빈 공간: 위에서 아래로 쏜 레이가 원 표면이 아니라 실제 층(그림)에서 케이크에 닿는다.
//    어깨(dx=0.55R)는 가운데층 윗면(스프라이트 y +6.5px ≈ 0.24R) 근처, 원이면 0.83R에서 걸렸을 곳.
{
    float cx = cake.Body.position.x, cy = cake.Body.position.y, R = cake.Radius;
    var cakeCollider = cake.GetComponent<PolygonCollider2D>();
    foreach (float k in new[] { 0.3f, 0.55f, 0.75f })
    {
        float dx = R * k;
        float circleSurface = cy + Mathf.Sqrt(R * R - dx * dx);
        var hits = Physics2D.RaycastAll(new Vector2(cx + dx, cy + 3f * R), Vector2.down, 6f * R);
        var hit = hits.FirstOrDefault(h => h.collider == cakeCollider);
        float hitY = hit.collider != null ? hit.point.y : float.NaN;
        log.Append($"ray dx={k:F2}R hit={(hitY - cy) / R:F2}R circle={(circleSurface - cy) / R:F2}R; ");
        Check(hit.collider != null && hitY < circleSurface - 0.1f * R, $"ray at {k:F2}R hits cake below circle surface");
    }

    // 눈으로 보는 용도: 어깨 위에 작은 조각 하나를 떨어뜨린다 (굴러 떨어질 수도 있어 판정하지 않음)
    var small = game.SpawnPiece(0, new Vector2(cx + R * 0.55f, cake.TopY + 0.5f));
    await Secs(0.8f);
    if (small != null) log.Append($"small rests at dx={(small.Body.position.x - cx) / R:F2}R y={(small.Body.position.y - cy) / R:F2}R; ");
}

// 4) 스크린샷 (콜라이더 확인용)
await Secs(0.5f);
var shot = (System.Func<string>)(() => "Temp/t18_cake.png");
ScreenCapture.CaptureScreenshot(shot());
await Real(0.3f);

// 5) 배달 연출: 버튼 → 앞발로 끌려감 → CompleteDelivery. 판 위 다른 조각에 영향 없이 끝난다.
{
    var view = Object.FindFirstObjectByType<DeliveryButtonView>();
    var button = (Button)new SerializedObject(view).FindProperty("button").objectReferenceValue;
    bool done = false;
    game.Delivered += (_, _) => done = true;
    var others = game.Pieces.Where(p => p != cake).ToArray();
    Check(button.interactable, "delivery button enabled");
    button.onClick.Invoke();
    Check(!game.Pieces.Contains(cake) && !cake.Body.simulated, "BeginDelivery: off board, physics off");
    await Wait.Until(() => done, 10000);
    await Secs(0.1f);
    Check(done && cake == null, "delivery completes, cake destroyed");
    Check(others.All(p => p != null && game.Pieces.Contains(p)), "other pieces untouched");
}

// 6) 웨딩케이크 외 조각은 원 콜라이더 그대로 (물리를 끈 채 판 밖에 두고, 끝에 Restart가 치운다)
{
    var specs = Enumerable.Range(0, top).Select(DropSpec.Normal).Append(DropSpec.WhipCream).Append(DropSpec.Dough).ToArray();
    var bad = new System.Collections.Generic.List<string>();
    foreach (var spec in specs)
    {
        var p = game.SpawnPiece(spec, new Vector2(0f, 20f));
        p.Body.simulated = false;
        if (!IsCircleOnly(p) || !Mathf.Approximately(p.TopY, p.Body.position.y + p.Radius)) bad.Add(spec.ToString());
    }
    Check(bad.Count == 0, $"non-cake pieces keep circle ({specs.Length} kinds) {string.Join(",", bad)}");
}

game.Restart();
return $"fails={fails} | {log}";

// Play Mode (#27): 손맛 확인.
// - 머지로 생긴 조각의 그림(Visual)만 커졌다 1로 돌아오고, 루트 스케일(충돌체 크기)은 그대로인지
// - minTier 아래 머지는 카메라를 흔들지 않고, 높은 단계일수록 세게 흔드는지. 흔드는 동안에도 카메라 위치는 기준 그대로인지
// - 가이드선 아래 끝이 현재 조각이 떨어져 닿을 자리(조각 아래쪽 끝)와 맞는지, 쿨다운 중엔 숨는지
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var game = Object.FindFirstObjectByType<GameManager>();
var dropper = Object.FindFirstObjectByType<Dropper>();
var shake = Object.FindFirstObjectByType<CameraShake>();
var guide = Object.FindFirstObjectByType<DropGuide>();
if (game == null || dropper == null || shake == null || guide == null) return "GameManager·Dropper·CameraShake·DropGuide 없음";
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
async System.Threading.Tasks.Task Frame() { int f = Time.frameCount; await Wait.Until(() => Time.frameCount > f, 5000); }
var log = new List<string>();
bool ok = true;
void Check(bool pass, string what) { ok &= pass; log.Add((pass ? "PASS " : "FAIL ") + what); }

var classic = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ClassicRuleSet.asset");
if (game.State == GameManager.GameState.Title) game.ShowModeSelect();
await Secs(0.2f);
game.StartGame(classic);
await Secs(0.4f);
float R(int t) => game.Config.Get(t).radius;
Vector3 camBase = Camera.main.transform.position;

// 같은 단계 둘을 바닥에 붙여 머지시키고, 생긴 조각과 그 동안의 흔들림을 기록한다.
async System.Threading.Tasks.Task<(Piece piece, float maxVisual, float rootBefore, float rootAfter, float maxShake, bool camMoved)> Merge(int tier)
{
    game.Restart();
    await Secs(0.15f);
    Piece made = null;
    System.Action<int, bool, Vector2> onMerged = (t, d, p) =>
    {
        foreach (var piece in game.Pieces) if (piece.Tier == t && !piece.IsMerging) made = piece;
    };
    game.Merged += onMerged;
    float y = -5f + R(tier);
    game.SpawnPiece(tier, new Vector2(-R(tier) * 0.95f, y));
    game.SpawnPiece(tier, new Vector2(R(tier) * 0.95f, y));
    await Wait.Until(() => made != null, 10000);
    game.Merged -= onMerged;
    float rootBefore = made.transform.localScale.x;
    float maxVisual = 0f, maxShake = 0f;
    bool camMoved = false;
    float end = Time.realtimeSinceStartup + 0.5f;
    while (Time.realtimeSinceStartup < end)
    {
        maxVisual = Mathf.Max(maxVisual, made.Visual.localScale.x);
        maxShake = Mathf.Max(maxShake, shake.Offset.magnitude);
        camMoved |= (Camera.main.transform.position - camBase).sqrMagnitude > 1e-8f;
        await Frame();
    }
    return (made, maxVisual, rootBefore, made.transform.localScale.x, maxShake, camMoved);
}

var low = await Merge(2);     // → 쿠키 (3)
Check(low.maxVisual > 1.05f && Mathf.Approximately(low.piece.Visual.localScale.x, 1f),
    $"머지 반응: 그림이 커졌다 돌아옴 (최대 {low.maxVisual:0.00} → {low.piece.Visual.localScale.x:0.00})");
Check(Mathf.Approximately(low.rootBefore, low.rootAfter), $"머지 반응 중 루트 스케일(충돌체) 그대로 ({low.rootBefore:0.000} → {low.rootAfter:0.000})");
Check(low.maxShake == 0f, $"작은 머지(쿠키)는 흔들지 않음 (최대 {low.maxShake:0.000})");

var pie = await Merge(5);     // → 파이 (6)
var whole = await Merge(6);   // → 홀케이크 (7)
var wedding = await Merge(7); // → 웨딩케이크 (8)
Check(pie.maxShake > 0f && pie.maxShake <= whole.maxShake && whole.maxShake < wedding.maxShake,
    $"큰 머지일수록 세게 흔듦 (파이 {pie.maxShake:0.000}, 홀케이크 {whole.maxShake:0.000}, 웨딩케이크 {wedding.maxShake:0.000})");
Check(!pie.camMoved && !whole.camMoved && !wedding.camMoved, "흔드는 동안 카메라 Transform은 기준 위치 (그릴 때만 옮김)");
await Secs(0.4f);
Check(!shake.IsShaking && shake.Offset == Vector2.zero, "흔들림이 끝나면 오프셋 0");

// 가이드선: 빈 판, 바닥에 쿠키 하나를 두고 그 위를 겨눈다.
game.Restart();
await Secs(0.7f);  // 쿨다운이 끝나게
var floorPiece = game.SpawnPiece(3, new Vector2(0f, -5f + R(3)));
await Secs(0.6f);
float x = floorPiece.Body.position.x;
// 조준 입력 대신 미리보기 자리를 직접 맞추고 같은 프레임의 가이드 계산을 본다.
float expected = 0f, bottom = 0f;
bool visible = false;
await Wait.Until(() => dropper.IsPreviewVisible, 5000);
// Dropper.Update가 포인터로 미리보기를 옮기므로, 실제 미리보기 x에서 기대값을 계산한다.
await Frame();
{
    Vector2 origin = dropper.PreviewPosition;
    float r = dropper.CurrentRadius;
    var filter = new ContactFilter2D();
    filter.NoFilter();
    filter.useTriggers = false;
    var hits = new RaycastHit2D[8];
    int n = Physics2D.CircleCast(origin, r, Vector2.down, filter, hits, 20f);
    float best = 20f;
    for (int i = 0; i < n; i++) if (!hits[i].collider.isTrigger) best = Mathf.Min(best, hits[i].distance);
    expected = origin.y - best - r;
    bottom = guide.BottomY;
    visible = guide.IsVisible;
}
float period = 4f / 22.5f;
Check(visible && bottom >= expected - 0.01f && bottom - expected <= period + 0.01f,
    $"가이드선 아래 끝이 닿을 자리와 맞음 (선 {bottom:0.000}, 닿는 자리 {expected:0.000}, 점선 한 주기 {period:0.000} 안)");

dropper.DropAt(dropper.PreviewPosition.x);
await Frame();
await Frame();
Check(!guide.IsVisible, "드롭 직후(쿨다운 중) 가이드선 숨김");

game.Restart();
return (ok ? "ALL PASS\n" : "SOME FAIL\n") + string.Join("\n", log);

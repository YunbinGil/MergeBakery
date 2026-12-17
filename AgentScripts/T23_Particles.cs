// Play Mode (#23): 머지 파티클이 결과 단계가 높을수록 크게 터지는지, 웨딩케이크 완성·반죽 굽기 완료 파티클이 나오는지,
// 다시 시작하면 남은 파티클이 지워지는지 확인한다. 영업 모드(오븐 굽기 켜짐)로 판을 연다.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var game = Object.FindFirstObjectByType<GameManager>();
var fx = Object.FindFirstObjectByType<ParticleFx>();
if (game == null || fx == null) return "GameManager·ParticleFx 없음";
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
var log = new List<string>();
bool ok = true;
void Check(bool pass, string what) { ok &= pass; log.Add((pass ? "PASS " : "FAIL ") + what); }
ParticleSystem Sys(string name) => fx.transform.Find(name).GetComponent<ParticleSystem>();
int Count(string name) => Sys(name).particleCount;
void Clear() => game.Restart(); // 판을 비우고 Restarted로 파티클도 지운다

var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");
if (game.State == GameManager.GameState.Title) game.ShowModeSelect();
await Secs(0.2f);
game.StartGame(shop);
await Secs(0.4f);
float R(int t) => game.Config.Get(t).radius;

// 같은 단계 두 개를 바닥에 붙여 놓고 머지 직후 파티클 수를 센다.
async System.Threading.Tasks.Task<int> MergeCount(int tier, string system)
{
    Clear();
    await Secs(0.1f);
    int merged = -1;
    System.Action<int, bool, Vector2> onMerged = (t, d, p) => merged = t;
    game.Merged += onMerged;
    float y = -5f + R(tier);
    game.SpawnPiece(tier, new Vector2(-R(tier) * 0.95f, y));
    game.SpawnPiece(tier, new Vector2(R(tier) * 0.95f, y));
    await Wait.Until(() => merged >= 0, 10000);
    game.Merged -= onMerged;
    await Secs(0.05f);
    return Count(system);
}

int low = await MergeCount(0, "Merge");      // → 초코칩
int mid = await MergeCount(3, "Merge");      // → 도넛
int high = await MergeCount(6, "Merge");     // → 홀케이크
Check(low > 0 && low < mid && mid < high, $"머지 파티클이 단계를 따라 커짐 (초코칩 {low}, 도넛 {mid}, 홀케이크 {high})");

int wedding = await MergeCount(7, "Wedding");
Check(wedding > high, $"웨딩케이크 완성 파티클 {wedding}개 (홀케이크 머지 {high}개보다 큼)");
await Secs(0.7f);
Check(Count("WeddingSparkle") > 0, $"웨딩케이크 반짝이가 뒤따라 나옴 ({Count("WeddingSparkle")}개)");

// 굽기 완료: 반죽 하나를 놓고 구워질 때까지 기다린다.
Clear();
await Secs(0.1f);
int baked = -1;
System.Action<int, Vector2> onBaked = (t, p) => baked = t;
game.DoughBaked += onBaked;
game.SpawnPiece(DropSpec.Dough, new Vector2(0f, -4.3f));
await Wait.Until(() => baked >= 0, 15000);
game.DoughBaked -= onBaked;
await Secs(0.05f);
Check(Count("BakeCrumbs") > 0 && Count("BakeSteam") > 0,
    $"굽기 완료 파티클 (단계 {baked}: 부스러기 {Count("BakeCrumbs")}, 김 {Count("BakeSteam")})");

// 다시 시작하면 지워진다.
await MergeCount(6, "Merge");
game.Restart();
await Secs(0.05f);
int left = Count("Merge") + Count("Wedding") + Count("WeddingSparkle") + Count("BakeCrumbs") + Count("BakeSteam");
Check(left == 0, $"다시 시작하면 파티클이 지워짐 (남은 {left}개)");

return (ok ? "ALL PASS\n" : "SOME FAIL\n") + string.Join("\n", log);

using UnityEngine;
using System.Collections.Generic;
var game = Object.FindFirstObjectByType<GameManager>();
var dropper = Object.FindFirstObjectByType<Dropper>();
var mouse = Object.FindFirstObjectByType<MouseRaid>();
var log = new System.Text.StringBuilder();
async System.Threading.Tasks.Task Secs(float s) { await System.Threading.Tasks.Task.Delay((int)(s * 1000)); }
var events = new List<string>();
void Ev(string s) { events.Add($"{Time.time:F1} {s}"); if (events.Count > 40) events.RemoveAt(0); }
System.Action<int, bool, Vector2> onMerged = (t, d, p) => Ev($"merge->{t} at ({p.x:F1},{p.y:F1})");
System.Action<int> onWhip = t => Ev($"whip->{t}");
System.Action<int, Vector2> onBake = (t, p) => Ev($"bake->{t} at ({p.x:F1},{p.y:F1})");
game.Merged += onMerged; game.WhipCreamChanged += onWhip; game.DoughBaked += onBake;
game.Restart();
await Secs(0.3f);
var rng = new System.Random(3);
var seen = new Dictionary<string, float>();
int anomalies = 0;
for (int n = 0; n < 220 && game.IsPlaying && anomalies < 3; n++)
{
    dropper.DropAt((float)(rng.NextDouble() * 6.4 - 3.2));
    if (n % 40 == 39 && mouse != null) Ev("(mouse step)");
    for (int k = 0; k < 3 && anomalies < 3; k++)
    {
        await Secs(0.2f);
        var list = game.Pieces;
        var now = new HashSet<string>();
        for (int i = 0; i < list.Count; i++)
        {
            var a = list[i];
            var pa = a.Body.position;
            if (Mathf.Abs(pa.x) > 3.55f || pa.y < -5.05f) { anomalies++; log.Append($"OUT tier{a.Tier}/{a.Kind} at ({pa.x:F2},{pa.y:F2}) ev=[{string.Join(" | ", events.GetRange(Mathf.Max(0, events.Count - 6), Mathf.Min(6, events.Count)))}]\n"); }
            foreach (var c1 in a.GetComponents<Collider2D>()) { if (!c1.enabled) continue;
                for (int j = i + 1; j < list.Count; j++)
                {
                    if ((list[j].Body.position - pa).sqrMagnitude > 9f) continue;
                    foreach (var c2 in list[j].GetComponents<Collider2D>()) { if (!c2.enabled) continue;
                        var d = c1.Distance(c2);
                        if (d.isOverlapped && -d.distance > 0.15f)
                        {
                            string key = a.GetInstanceID() + "_" + list[j].GetInstanceID();
                            now.Add(key);
                            if (!seen.ContainsKey(key)) seen[key] = Time.time;
                            else if (Time.time - seen[key] > 2f)
                            {
                                anomalies++; seen.Remove(key);
                                var o = list[j];
                                log.Append($"STUCK {a.Kind}{a.Tier} r={a.Radius:F2} shape={a.UsesShapeCollider} at ({pa.x:F1},{pa.y:F1}) vs {o.Kind}{o.Tier} r={o.Radius:F2} at ({o.Body.position.x:F1},{o.Body.position.y:F1}) depth={-d.distance:F2} aSleep={a.Body.IsSleeping()} oSleep={o.Body.IsSleeping()} merging={a.IsMerging}/{o.IsMerging} ev=[{string.Join(" | ", events.GetRange(Mathf.Max(0, events.Count - 8), Mathf.Min(8, events.Count)))}]\n");
                            }
                        }
                    }
                }
            }
        }
        foreach (var kk in new List<string>(seen.Keys)) if (!now.Contains(kk)) seen.Remove(kk);
    }
}
game.Merged -= onMerged; game.WhipCreamChanged -= onWhip; game.DoughBaked -= onBake;
log.Append($"done pieces={game.Pieces.Count} state={game.State} anomalies={anomalies}");
return log.ToString();

// Play Mode (#103): 조각을 집는 동안 오븐 둘레 발광이 켜지고, 놓기(안/밖)·취소로 꺼지는지. 고장 수리·예열 시작 두 경우.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var log = new System.Text.StringBuilder();
int fails = 0;
void Check(bool ok, string what) { if (!ok) fails++; log.Append(ok ? "OK " : "FAIL ").Append(what).Append("; "); }
async System.Threading.Tasks.Task Real(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }

var game = Object.FindFirstObjectByType<GameManager>();
var ctrl = Object.FindFirstObjectByType<PieceDragController>();
var oven = Object.FindFirstObjectByType<OvenView>(FindObjectsInactive.Include);
var ob = Object.FindFirstObjectByType<OvenBreakdown>(FindObjectsInactive.Include);
var glow = (SpriteRenderer)new SerializedObject(oven).FindProperty("dropGlow").objectReferenceValue;
var bodySr = (SpriteRenderer)new SerializedObject(oven).FindProperty("body").objectReferenceValue;
var frames = new SerializedObject(oven).FindProperty("doorOpenFrames");
Check(ctrl && oven && ob && glow && bodySr && frames.arraySize == 2, "연결");
Sprite closed = bodySr.sprite;
Sprite open2 = (Sprite)frames.GetArrayElementAtIndex(1).objectReferenceValue;

var rules = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ClassicRuleSet.asset");
game.StartGame(rules);
await Real(0.3f);
Check(!glow.enabled, "평소: 발광 꺼짐");
ob.Break();
var c = game.SpawnPiece(game.Rules.RepairTier, new Vector2(1.5f, -4.4f));
await Real(0.3f);
Check(!glow.enabled, "고장 중에도 집기 전에는 꺼짐");

// 집기 → 켜짐, 깜빡임(알파가 변함) → 오븐 밖에 놓기 → 꺼짐
Check(ctrl.Grab(c, c.Body.position), "쿠키 집기");
// 앞발이 뻗는 0.14초 동안은 컨트롤러가 호버를 덮어쓰지 않으니 그 사이에 문 열림을 본다 (단계 시간을 줄여 둔다)
var oso = new SerializedObject(oven);
oso.FindProperty("doorStepSeconds").floatValue = 0.01f;
oso.ApplyModifiedPropertiesWithoutUndo();
oven.SetHover(true);
await Real(0.09f);
Check(bodySr.sprite == open2, "오븐 위에 올리면 문 활짝 열림");
oven.SetHover(false);
await Real(0.4f);
Check(bodySr.sprite == closed, "벗어나면 문 닫힘");
oso.FindProperty("doorStepSeconds").floatValue = 0.06f;
oso.ApplyModifiedPropertiesWithoutUndo();
float a0 = glow.color.a;
Check(glow.enabled && glow.color.r > 0.9f && glow.color.g < 0.5f, "집는 동안 빨간 발광 켜짐");
float amin = a0, amax = a0;
for (int i = 0; i < 12; i++) { await Real(0.1f); amin = Mathf.Min(amin, glow.color.a); amax = Mathf.Max(amax, glow.color.a); }
Check(amax - amin > 0.05f, "깜빡임");
Check(bodySr.sprite == closed, "오븐 밖에서는 문 닫힘");
Check(ctrl.Release(false), "오븐 밖에 놓기");
await Real(0.6f);
Check(!glow.enabled, "되돌린 뒤 꺼짐");
Check(bodySr.sprite == closed, "되돌린 뒤 문 닫힘");

// 다시 집기 → Esc 취소와 같은 경로(Release false) / 오븐 안에 놓기
Check(ctrl.Grab(c, c.Body.position), "다시 집기");
await Real(0.2f);
Check(glow.enabled, "다시 켜짐");
Check(ctrl.Release(true), "오븐에 놓기");
Check(glow.enabled, "넣는 연출 중에는 아직 켜짐");
await Real(0.6f);
Check(!glow.enabled, "다 넣으면 꺼짐");

// 집지 않고 호버만 하면(조각 없음) 문은 안 열린다
oven.SetHover(true);
await Real(0.4f);
Check(bodySr.sprite == closed, "조각 없이 호버만: 문 닫힘");
oven.SetHover(false);
game.StartGame(rules);
await Real(0.3f);
Check(!glow.enabled && bodySr.sprite == closed, "새 판: 꺼짐·문 닫힘");
return (fails == 0 ? "PASS " : $"FAIL({fails}) ") + log;

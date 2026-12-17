// Play Mode (#72): 도움말 버튼 힌트창 확인. 커서를 버튼 위에 두고(InputState로 마우스 위치) 포인터 진입을 보내
// 힌트창이 커서 근처·캔버스 안에 뜨는지, 누르거나 벗어나면 사라지는지 본다. 마지막에 힌트창을 띄운 채로 둔다 (game_view 캡처용).
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var game = Object.FindFirstObjectByType<GameManager>();
var flow = Object.FindFirstObjectByType<ScreenFlow>();
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
var fails = new List<string>();
void Check(bool ok, string what) { if (!ok) fails.Add(what); }
var canvas = GameObject.Find("HUD").transform as RectTransform;
var help = canvas.Find("HelpButton");
var hh = help.GetComponent<HoverHint>();
var hint = (RectTransform)canvas.Find("HoverHint");
var ev = new PointerEventData(EventSystem.current);

await Wait.Until(() => !flow.IsTransitioning, 60000);
if (game.State != GameManager.GameState.Playing)
{
    if (game.State == GameManager.GameState.Title) { flow.ToModeSelect(); await Wait.Until(() => !flow.IsTransitioning && game.State == GameManager.GameState.Ready, 60000); }
    if (game.State != GameManager.GameState.Ready) { game.ShowModeSelect(); }
    flow.StartMode(AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ClassicRuleSet.asset"));
    await Wait.Until(() => !flow.IsTransitioning, 60000); await Secs(0.3f);
}
// 커서를 도움말 버튼 가운데로
var c = new Vector3[4]; ((RectTransform)help).GetWorldCorners(c);
var screen = (Vector2)((c[0] + c[2]) / 2f);
InputState.Change(Mouse.current.position, screen);
await Secs(0.05f);
hh.OnPointerEnter(ev); await Secs(0.1f);
Check(hint.gameObject.activeSelf, "진입해도 힌트창 안 뜸");
var hc = new Vector3[4]; hint.GetWorldCorners(hc);
Check(hc[0].x >= 0 && hc[2].x <= Screen.width && hc[0].y >= 0 && hc[2].y <= Screen.height, $"힌트창이 화면 밖 {hc[0]}~{hc[2]} / {Screen.width}x{Screen.height}");
// 실제 마우스가 움직이면 InputState로 둔 위치를 덮어쓰므로, 지금 커서 위치가 화면 안일 때만 거리를 본다.
var cur = Mouse.current.position.ReadValue();
if (cur.x >= 0 && cur.x <= Screen.width && cur.y >= 0 && cur.y <= Screen.height)
{
    Check(Vector2.Distance(cur, (hc[0] + hc[2]) / 2f) < 400f * canvas.lossyScale.x + hint.rect.width * canvas.lossyScale.x, "힌트창이 커서에서 멂");
    Check(!(cur.x > hc[0].x && cur.x < hc[2].x && cur.y > hc[0].y && cur.y < hc[2].y), "힌트창이 커서를 덮음");
}
hh.OnPointerDown(ev); await Secs(0.05f);
Check(!hint.gameObject.activeSelf, "눌러도 힌트창이 남음");
hh.OnPointerEnter(ev); hh.OnPointerExit(ev); await Secs(0.05f);
Check(!hint.gameObject.activeSelf, "벗어나도 힌트창이 남음");
hh.OnPointerEnter(ev); await Secs(0.1f);
string where = $"{hc[0]}~{hc[2]} text={hint.GetComponentInChildren<TMPro.TMP_Text>().text}";
return (fails.Count == 0 ? "PASS " : "FAIL\n" + string.Join("\n", fails) + "\n") + where;

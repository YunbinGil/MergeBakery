// Play Mode (#26): 화면 비율 확인용. Temp/shot26.txt의 "너비 높이 단계"대로 Game 뷰 해상도를 바꾸고 화면을 준비한다.
// 단계: play(영업 모드 판매 중), pause, gameover, modeselect, rulebook, title, reset(1920×1080으로 되돌림).
// 준비한 뒤 `unity command capture game_view --width W --height H`로 찍는다.
using UnityEditor;
using UnityEngine;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var args = System.IO.File.ReadAllText("Temp/shot26.txt").Trim().Split(' ');
uint w = uint.Parse(args[0]), h = uint.Parse(args[1]);
string step = args[2];
async System.Threading.Tasks.Task Real(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }

if (step == "reset") { PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "agent-1920x1080"); return "reset"; }
PlayModeWindow.SetCustomRenderingResolution(w, h, $"agent-{w}x{h}");
await Real(0.3f);

var game = Object.FindFirstObjectByType<GameManager>();
var flow = Object.FindFirstObjectByType<ScreenFlow>();
var rulebook = Object.FindFirstObjectByType<RulebookView>(FindObjectsInactive.Include);
var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");
async System.Threading.Tasks.Task Settle() { await Wait.Until(() => !flow.IsTransitioning, 10000); await Real(0.6f); }
async System.Threading.Tasks.Task ToModeSelect()
{
    if (rulebook.IsOpen) rulebook.Close();
    if (game.State == GameManager.GameState.Ready) return;
    if (game.IsPaused) game.Resume();
    if (game.State == GameManager.GameState.Title) flow.ToModeSelect(); else game.ShowModeSelect();
    await Settle();
}

switch (step)
{
    case "play":
    case "pause":
    case "gameover":
        await ToModeSelect();
        flow.StartMode(shop);
        await Settle();
        float floor = -4.7f;
        game.SpawnPiece(8, new Vector2(1.2f, floor + game.Config.Get(8).radius));
        game.SpawnPiece(3, new Vector2(-2.2f, floor + game.Config.Get(3).radius));
        game.SpawnPiece(DropSpec.Dough, new Vector2(-0.6f, floor + 0.6f));
        await Real(1.5f);
        if (step == "play") game.BeginSelling(0);
        if (step == "pause") flow.Pause();
        if (step == "gameover") { flow.Pause(); await Real(0.3f); flow.CloseShop(); }
        await Real(1.2f);
        break;
    case "modeselect":
        await ToModeSelect();
        break;
    case "rulebook":
        await ToModeSelect();
        rulebook.Open();
        await Real(0.5f);
        break;
    case "title":
        if (rulebook.IsOpen) rulebook.Close();
        if (game.IsPaused) game.Resume();
        if (game.State != GameManager.GameState.Title) { game.ShowTitle(); await Settle(); }
        break;
}
var cam = Camera.main;
return $"{step} {w}x{h} screen={Screen.width}x{Screen.height} ortho={cam.orthographicSize:0.00} bgScale={GameObject.Find("WorldBackground").transform.localScale.x:0.00} state={game.State}";

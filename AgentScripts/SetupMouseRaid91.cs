// Edit Mode (#91): 생쥐 출몰(위기 이벤트)을 씬에 연결한다. 다시 실행하면 지우고 다시 만든다 (같은 결과). Assets/Scenes/Game.unity를 저장한다.
// 먼저: python Tools/import_mouse_art.py
// 실행: unity command script eval --project-path . --file AgentScripts/SetupMouseRaid91.cs --result-only
// - ClassicRuleSet·ShopRuleSet의 mouseRaid 켜기 (간격 45~75초·끌기 3초·달려오기 1초는 RuleSet 기본값)
// - 생쥐 그림 5장(mouse_run_0~3, mouse_flee) 가져오기 설정 (PPU 22.5, Point, 가운데 피벗)
// - HUD/Mouse (Image, 주문 카드 등 UI보다 위, 일시정지·게임오버 창보다 아래, 평소 꺼 둠) + MouseRaid (월드 빈 오브젝트): game·알림·카메라·입력·그림 연결
// - Dropper.mouseRaid, PieceDrag.mouseRaid 연결 (생쥐를 누른 클릭은 드롭·집기로 쓰지 않음)
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";
AssetDatabase.Refresh();

const string scenePath = "Assets/Scenes/Game.unity";
var scene = EditorSceneManager.GetActiveScene();
if (scene.path != scenePath) scene = EditorSceneManager.OpenScene(scenePath);
var log = new System.Text.StringBuilder();

// ── 규칙 세트 ──
foreach (var name in new[] { "ClassicRuleSet", "ShopRuleSet" })
{
    var rules = AssetDatabase.LoadAssetAtPath<RuleSet>($"Assets/Settings/{name}.asset");
    if (rules == null) return $"{name} 없음";
    var rso = new SerializedObject(rules);
    rso.FindProperty("mouseRaid").boolValue = true;
    rso.ApplyModifiedPropertiesWithoutUndo();
    EditorUtility.SetDirty(rules);
}
log.Append("규칙 켬 ");

// ── 그림 ──
Sprite ImportSprite(string path)
{
    var ti = (TextureImporter)AssetImporter.GetAtPath(path);
    if (ti == null) return null;
    ti.textureType = TextureImporterType.Sprite;
    ti.spriteImportMode = SpriteImportMode.Single;
    ti.spritePixelsPerUnit = 22.5f;
    ti.filterMode = FilterMode.Point;
    ti.textureCompression = TextureImporterCompression.Uncompressed;
    ti.mipmapEnabled = false;
    ti.alphaIsTransparency = true;
    ti.wrapMode = TextureWrapMode.Clamp;
    var s = new TextureImporterSettings();
    ti.ReadTextureSettings(s);
    s.spriteMeshType = SpriteMeshType.FullRect;
    s.spriteAlignment = (int)SpriteAlignment.Center;
    ti.SetTextureSettings(s);
    ti.SaveAndReimport();
    return AssetDatabase.LoadAssetAtPath<Sprite>(path);
}
var runs = new Sprite[4];
for (int i = 0; i < runs.Length; i++) runs[i] = ImportSprite($"Assets/Sprites/Events/mouse_run_{i}.png");
var flee = ImportSprite("Assets/Sprites/Events/mouse_flee.png");
foreach (var r in runs) if (r == null) return "Assets/Sprites/Events의 생쥐 그림 없음 (python Tools/import_mouse_art.py)";
if (flee == null) return "mouse_flee.png 없음 (python Tools/import_mouse_art.py)";
log.Append("그림 ");

var game = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
var dropper = Object.FindFirstObjectByType<Dropper>(FindObjectsInactive.Include);
var drag = Object.FindFirstObjectByType<PieceDragController>(FindObjectsInactive.Include);
var announcer = Object.FindFirstObjectByType<EventAnnouncer>(FindObjectsInactive.Include);
if (game == null || dropper == null || drag == null || announcer == null) return "GameManager·Dropper·PieceDragController·EventAnnouncer 없음";

// ── 생쥐 + 이벤트 ──
var old = GameObject.Find("MouseRaid");
if (old != null) Object.DestroyImmediate(old);

var hud = GameObject.Find("HUD").transform;
var oldImage = hud.Find("Mouse");
if (oldImage != null) Object.DestroyImmediate(oldImage.gameObject);
var root = new GameObject("MouseRaid");
var mouseGo = new GameObject("Mouse", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
mouseGo.layer = hud.gameObject.layer;
mouseGo.transform.SetParent(hud, false);
var sr = mouseGo.GetComponent<UnityEngine.UI.Image>();
sr.sprite = runs[0];
sr.raycastTarget = false;
sr.enabled = false;
// 주문 카드·디저트 사다리 같은 UI보다 위, 일시정지·게임오버·모드 선택 창과 앞발·알림보다 아래
var ladder = hud.Find("DessertLadder");
mouseGo.transform.SetSiblingIndex(ladder != null ? ladder.GetSiblingIndex() + 1 : hud.childCount - 1);

var ev = root.AddComponent<MouseRaid>();
var dragSo = new SerializedObject(drag);
var eso = new SerializedObject(ev);
eso.FindProperty("game").objectReferenceValue = game;
eso.FindProperty("announcer").objectReferenceValue = announcer;
eso.FindProperty("worldCamera").objectReferenceValue = dragSo.FindProperty("worldCamera").objectReferenceValue;
eso.FindProperty("pointAction").objectReferenceValue = dragSo.FindProperty("pointAction").objectReferenceValue;
eso.FindProperty("clickAction").objectReferenceValue = dragSo.FindProperty("clickAction").objectReferenceValue;
eso.FindProperty("mouse").objectReferenceValue = sr;
var frames = eso.FindProperty("runFrames");
frames.arraySize = runs.Length;
for (int i = 0; i < runs.Length; i++) frames.GetArrayElementAtIndex(i).objectReferenceValue = runs[i];
eso.FindProperty("fleeSprite").objectReferenceValue = flee;
eso.ApplyModifiedPropertiesWithoutUndo();

var dso = new SerializedObject(dropper);
dso.FindProperty("mouseRaid").objectReferenceValue = ev;
dso.ApplyModifiedPropertiesWithoutUndo();
dragSo.FindProperty("mouseRaid").objectReferenceValue = ev;
dragSo.ApplyModifiedPropertiesWithoutUndo();
log.Append("이벤트 연결");

EditorUtility.SetDirty(dropper);
EditorUtility.SetDirty(drag);
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
AssetDatabase.SaveAssets();
return log.ToString();

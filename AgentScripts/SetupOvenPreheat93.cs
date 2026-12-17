// Edit Mode (#93): 오븐 예열(액티브 스킬)을 씬에 연결한다. 다시 실행하면 지우고 다시 만든다 (같은 결과). Assets/Scenes/Game.unity를 저장한다.
// 실행: unity command script eval --project-path . --file AgentScripts/SetupOvenPreheat93.cs --result-only
// - ClassicRuleSet·ShopRuleSet의 ovenPreheat 켜기, 반죽 굽기 시간 20초 (나머지 수치는 RuleSet 기본값)
// - 풀무 그림(bellows.png) 가져오기 설정(PPU 22.5, Point) → Oven/Bellows (예열 중에만 켜짐, 오븐 오른쪽)
// - Oven/Visual/CooldownOverlay: 쿨다운 동안 오븐을 덮는 푸른 막 (12시부터 시계 방향으로 걷힘)
// - Oven/Visual/StatusLabel(남은 예열·바로 굽기·쿨다운 글자)·StatusGauge(게이지 + 풀무 한계 눈금) (오븐 아래) → OvenView
// - OvenPreheat (월드 빈 오브젝트): game·oven·카메라·입력·풀무 연결, Dropper.preheat 연결
using TMPro;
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
    rso.FindProperty("ovenPreheat").boolValue = true;
    rso.FindProperty("bakeTime").floatValue = 20f;   // 예열(12초~)이 의미 있으려면 반죽 굽기가 훨씬 길어야 한다 (기본 4초 → 20초)
    rso.ApplyModifiedPropertiesWithoutUndo();
    EditorUtility.SetDirty(rules);
}
log.Append("규칙 켬 ");

// ── 풀무 그림 가져오기 ──
const string bellowsPath = "Assets/Sprites/Events/bellows.png";
AssetDatabase.ImportAsset(bellowsPath, ImportAssetOptions.ForceUpdate);
var importer = (TextureImporter)AssetImporter.GetAtPath(bellowsPath);
importer.textureType = TextureImporterType.Sprite;
importer.spriteImportMode = SpriteImportMode.Single;
importer.spritePixelsPerUnit = 22.5f;
importer.filterMode = FilterMode.Point;
importer.textureCompression = TextureImporterCompression.Uncompressed;
importer.mipmapEnabled = false;
importer.SaveAndReimport();
var bellowsSprite = AssetDatabase.LoadAssetAtPath<Sprite>(bellowsPath);
if (bellowsSprite == null) return "풀무 스프라이트를 못 읽음";

var game = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
var dropper = Object.FindFirstObjectByType<Dropper>(FindObjectsInactive.Include);
var oven = Object.FindFirstObjectByType<OvenView>(FindObjectsInactive.Include);
var drag = Object.FindFirstObjectByType<PieceDragController>(FindObjectsInactive.Include);
if (game == null || dropper == null || oven == null || drag == null) return "연결할 오브젝트 없음";
var ovenSo = new SerializedObject(oven);
var visual = ((GameObject)ovenSo.FindProperty("visual").objectReferenceValue).transform;
var bubbleLabel = (TMP_Text)ovenSo.FindProperty("bubbleLabel").objectReferenceValue;
var dragSo = new SerializedObject(drag);

// ── 풀무 ──
var oldBellows = oven.transform.Find("Bellows");
if (oldBellows != null) Object.DestroyImmediate(oldBellows.gameObject);
var bellowsGo = new GameObject("Bellows");
bellowsGo.transform.SetParent(oven.transform, false);
bellowsGo.transform.localPosition = new Vector3(2.3f, -0.4f, 0f);    // 오븐 오른쪽, 노즐이 오븐을 향한다
bellowsGo.transform.localScale = new Vector3(1f, 1f, 1f);             // 도트 크기는 조각·오븐과 같게
var bellowsSr = bellowsGo.AddComponent<SpriteRenderer>();
bellowsSr.sprite = bellowsSprite;
bellowsSr.sortingOrder = 3;
bellowsGo.SetActive(false);
log.Append("풀무 ");

// ── 상태 글자 ──
var oldLabel = visual.Find("StatusLabel");
if (oldLabel != null) Object.DestroyImmediate(oldLabel.gameObject);
var labelGo = new GameObject("StatusLabel");
labelGo.layer = bubbleLabel.gameObject.layer;
labelGo.transform.SetParent(visual, false);
labelGo.transform.localPosition = new Vector3(0f, -2.15f, 0f);
var status = labelGo.AddComponent<TextMeshPro>();
status.font = bubbleLabel.font;
status.fontSize = 4f;                 // 오븐 말풍선의 그림+글자와 같은 크기
status.fontStyle = FontStyles.Bold;
status.alignment = TextAlignmentOptions.Center;
status.color = new Color32(0x3B, 0x30, 0x30, 0xFF);
status.textWrappingMode = TextWrappingModes.NoWrap;
status.rectTransform.sizeDelta = new Vector2(3f, 0.6f);
status.GetComponent<MeshRenderer>().sortingOrder = 13;
status.text = "";
labelGo.SetActive(false);
ovenSo.FindProperty("statusLabel").objectReferenceValue = status;

// ── 상태 게이지 (틀 + 채움 + 풀무 한계 표시) ──
var oldGauge = visual.Find("StatusGauge");
if (oldGauge != null) Object.DestroyImmediate(oldGauge.gameObject);
var frameSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/ui_gauge_frame.png");
var fillSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/ui_gauge_fill.png");
var gaugeGo = new GameObject("StatusGauge");
gaugeGo.transform.SetParent(visual, false);
gaugeGo.transform.localPosition = new Vector3(0f, -1.75f, 0f);
var frameSr = gaugeGo.AddComponent<SpriteRenderer>();
frameSr.sprite = frameSprite;
frameSr.drawMode = SpriteDrawMode.Sliced;
frameSr.size = new Vector2(2.4f, 0.36f);
frameSr.sortingOrder = 12;
var fillGo = new GameObject("Fill");
fillGo.transform.SetParent(gaugeGo.transform, false);
var fillSr = fillGo.AddComponent<SpriteRenderer>();
fillSr.sprite = fillSprite;
fillSr.sortingOrder = 13;
var markGo = new GameObject("Mark");
markGo.transform.SetParent(gaugeGo.transform, false);
var markSr = markGo.AddComponent<SpriteRenderer>();
markSr.sprite = fillSprite;
markSr.color = new Color32(0x3B, 0x30, 0x30, 0xFF);
markSr.sortingOrder = 14;
float fu = fillSprite.bounds.size.x;
markGo.transform.localScale = new Vector3(0.06f / fu, 0.4f / fu, 1f);   // 틀보다 살짝 튀어나온 가는 세로 눈금
gaugeGo.SetActive(false);
ovenSo.FindProperty("gaugeRoot").objectReferenceValue = gaugeGo;
ovenSo.FindProperty("gaugeFill").objectReferenceValue = fillSr;
ovenSo.FindProperty("gaugeMark").objectReferenceValue = markSr;
ovenSo.FindProperty("gaugeInnerSize").vector2Value = new Vector2(2.3f, 0.26f);
ovenSo.ApplyModifiedPropertiesWithoutUndo();
log.Append("상태 글자 ");

// ── 쿨다운 덮개 (메쉬는 OvenView가 매 프레임 만든다) ──
var oldOverlay = visual.Find("CooldownOverlay");
if (oldOverlay != null) Object.DestroyImmediate(oldOverlay.gameObject);
var overlayGo = new GameObject("CooldownOverlay");
overlayGo.layer = visual.gameObject.layer;
overlayGo.transform.SetParent(visual, false);
overlayGo.transform.localPosition = Vector3.zero;
var overlayFilter = overlayGo.AddComponent<MeshFilter>();
var overlayRenderer = overlayGo.AddComponent<MeshRenderer>();
var bodyRenderer = (SpriteRenderer)ovenSo.FindProperty("body").objectReferenceValue;
overlayRenderer.sharedMaterial = bodyRenderer.sharedMaterial;   // 스프라이트 Unlit: 정점 색을 그대로 그린다
overlayRenderer.sortingOrder = 4;
overlayRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
overlayRenderer.receiveShadows = false;
overlayGo.SetActive(false);
ovenSo.FindProperty("cooldownOverlay").objectReferenceValue = overlayFilter;
ovenSo.ApplyModifiedPropertiesWithoutUndo();
log.Append("쿨다운 덮개 ");

// ── 오븐 예열 ──
var oldEvent = GameObject.Find("OvenPreheat");
if (oldEvent != null) Object.DestroyImmediate(oldEvent);
var eventGo = new GameObject("OvenPreheat");
var ev = eventGo.AddComponent<OvenPreheat>();
var eso = new SerializedObject(ev);
eso.FindProperty("game").objectReferenceValue = game;
eso.FindProperty("oven").objectReferenceValue = oven;
eso.FindProperty("worldCamera").objectReferenceValue = dragSo.FindProperty("worldCamera").objectReferenceValue;
eso.FindProperty("pointAction").objectReferenceValue = dragSo.FindProperty("pointAction").objectReferenceValue;
eso.FindProperty("clickAction").objectReferenceValue = dragSo.FindProperty("clickAction").objectReferenceValue;
eso.FindProperty("bellows").objectReferenceValue = bellowsSr;
eso.FindProperty("bellowsMargin").floatValue = 0.5f;
eso.ApplyModifiedPropertiesWithoutUndo();

var dso = new SerializedObject(dropper);
dso.FindProperty("preheat").objectReferenceValue = ev;
dso.ApplyModifiedPropertiesWithoutUndo();
log.Append("이벤트 연결");

EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
AssetDatabase.SaveAssets();
return log.ToString();

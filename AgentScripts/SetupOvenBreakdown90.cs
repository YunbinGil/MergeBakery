// Edit Mode (#90): 오븐 고장 이벤트를 씬에 연결한다. 다시 실행하면 지우고 다시 만든다 (같은 결과). Assets/Scenes/Game.unity를 저장한다.
// - ClassicRuleSet·ShopRuleSet의 ovenBreakdown 켜기 (수치는 RuleSet 기본값)
// - 말풍선 바탕 그림(64×34)을 다시 가져오고 말풍선 위치를 맞춘다
// - HUD: OvenTemp (OvenTempGame) / Panel, Title, Track(+Green, Needle), Result — 온도 맞추기 화면
// - OvenBreakdown (월드 빈 오브젝트): game·oven·announcer·tempGame 연결, 소나기 줄은 Dropper 드롭 범위를 따른다
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";
AssetDatabase.Refresh();

const string scenePath = "Assets/Scenes/Game.unity";
var scene = EditorSceneManager.GetActiveScene();
if (scene.path != scenePath) scene = EditorSceneManager.OpenScene(scenePath);

var log = new System.Text.StringBuilder();
var ink = new Color32(0x3B, 0x30, 0x30, 0xFF);
var mint = new Color32(0x6E, 0x9C, 0x8F, 0xFF);

// ── 규칙 세트 ──
foreach (var name in new[] { "ClassicRuleSet", "ShopRuleSet" })
{
    var rules = AssetDatabase.LoadAssetAtPath<RuleSet>($"Assets/Settings/{name}.asset");
    if (rules == null) return $"{name} 없음";
    var rso = new SerializedObject(rules);
    rso.FindProperty("ovenBreakdown").boolValue = true;
    rso.ApplyModifiedPropertiesWithoutUndo();
    EditorUtility.SetDirty(rules);
}
log.Append("규칙 켬 ");

var game = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
var dropper = Object.FindFirstObjectByType<Dropper>(FindObjectsInactive.Include);
var oven = Object.FindFirstObjectByType<OvenView>(FindObjectsInactive.Include);
var announcer = Object.FindFirstObjectByType<EventAnnouncer>(FindObjectsInactive.Include);
var drag = Object.FindFirstObjectByType<PieceDragController>(FindObjectsInactive.Include);
var canvas = GameObject.Find("HUD").transform;
if (game == null || dropper == null || oven == null || announcer == null || drag == null) return "연결할 오브젝트 없음";
var dragSo = new SerializedObject(drag);
var clickRef = dragSo.FindProperty("clickAction").objectReferenceValue;

// ── 말풍선 ──
var bubblePath = "Assets/Sprites/Events/oven_bubble.png";
AssetDatabase.ImportAsset(bubblePath, ImportAssetOptions.ForceUpdate);
var bubbleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(bubblePath);
var ovenSo = new SerializedObject(oven);
var bubble = ((GameObject)ovenSo.FindProperty("bubble").objectReferenceValue).transform;
bubble.GetComponent<SpriteRenderer>().sprite = bubbleSprite;
// 말풍선이 넓어진 만큼(+20도트) 오른쪽으로 옮겨 꼬리 끝이 그대로 오븐 위에 오게 한다.
bubble.localPosition = new Vector3(10f / 22.5f, 2.8f, 0f);
var label = (TMP_Text)ovenSo.FindProperty("bubbleLabel").objectReferenceValue;
label.rectTransform.sizeDelta = new Vector2(1.3f, 1f);
EditorUtility.SetDirty(bubble.gameObject);
EditorUtility.SetDirty(label);
log.Append("말풍선 ");

// ── HUD: 온도 맞추기 ──
var old = canvas.Find("OvenTemp");
if (old != null) Object.DestroyImmediate(old.gameObject);
Sprite S(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/UI/{n}.png");
var font = ((TMP_Text)announcer.GetComponentInChildren<TMP_Text>(true)).font;

RectTransform Rect(string name, Transform parent)
{
    var go = new GameObject(name, typeof(RectTransform));
    go.layer = canvas.gameObject.layer;
    var rt = (RectTransform)go.transform;
    rt.SetParent(parent, false);
    return rt;
}
Image AddImage(RectTransform rt, Sprite sprite, Color color, bool sliced)
{
    var img = rt.gameObject.AddComponent<Image>();
    img.sprite = sprite;
    img.color = color;
    if (sliced) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; }
    img.raycastTarget = false;
    return img;
}
TextMeshProUGUI AddText(RectTransform rt, int size, Color color)
{
    var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
    t.font = font;
    t.fontSize = size;                       // Ramche는 12px 격자 → 12의 배수
    t.fontStyle = FontStyles.Bold;
    t.alignment = TextAlignmentOptions.Center;
    t.color = color;
    t.raycastTarget = false;
    t.textWrappingMode = TextWrappingModes.NoWrap;
    return t;
}

var root = Rect("OvenTemp", canvas);
root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
root.sizeDelta = new Vector2(960f, 264f);
root.anchoredPosition = new Vector2(0f, -140f);
AddImage(root, S("ui_panel"), Color.white, true);

var title = Rect("Title", root);
title.anchorMin = title.anchorMax = new Vector2(0.5f, 1f);
title.pivot = new Vector2(0.5f, 1f);
title.sizeDelta = new Vector2(880f, 72f);
title.anchoredPosition = new Vector2(0f, -24f);
var titleText = AddText(title, 48, ink);
titleText.text = "온도 맞추기";

var track = Rect("Track", root);
track.anchorMin = track.anchorMax = new Vector2(0.5f, 0.5f);
track.sizeDelta = new Vector2(800f, 48f);
track.anchoredPosition = new Vector2(0f, -8f);
AddImage(track, S("ui_gauge_frame"), Color.white, true);

var green = Rect("Green", track);
green.anchorMin = new Vector2(0.4f, 0f);
green.anchorMax = new Vector2(0.6f, 1f);
green.offsetMin = new Vector2(0f, 4f);
green.offsetMax = new Vector2(0f, -4f);
AddImage(green, null, mint, false);

var needle = Rect("Needle", track);
needle.anchorMin = new Vector2(0f, 0f);
needle.anchorMax = new Vector2(0f, 1f);
needle.offsetMin = new Vector2(-4f, -12f);
needle.offsetMax = new Vector2(4f, 12f);
AddImage(needle, null, ink, false);

var result = Rect("Result", root);
result.anchorMin = result.anchorMax = new Vector2(0.5f, 0f);
result.pivot = new Vector2(0.5f, 0f);
result.sizeDelta = new Vector2(880f, 72f);
result.anchoredPosition = new Vector2(0f, 24f);
var resultText = AddText(result, 48, ink);
resultText.text = "";
result.gameObject.SetActive(false);

// 가장 위 전환 덮개 아래, 중앙 알림 글씨 아래에 그린다.
var banner = announcer.transform;
root.SetSiblingIndex(banner.GetSiblingIndex());

var tempGame = root.gameObject.AddComponent<OvenTempGame>();
var tso = new SerializedObject(tempGame);
tso.FindProperty("game").objectReferenceValue = game;
tso.FindProperty("clickAction").objectReferenceValue = clickRef;
tso.FindProperty("root").objectReferenceValue = root.gameObject;
tso.FindProperty("track").objectReferenceValue = track;
tso.FindProperty("greenZone").objectReferenceValue = green;
tso.FindProperty("needle").objectReferenceValue = needle;
tso.FindProperty("title").objectReferenceValue = titleText;
tso.FindProperty("result").objectReferenceValue = resultText;
tso.ApplyModifiedPropertiesWithoutUndo();
log.Append("온도 맞추기 화면 ");

// ── 오븐 고장 이벤트 ──
var oldEvent = GameObject.Find("OvenBreakdown");
if (oldEvent != null) Object.DestroyImmediate(oldEvent);
var eventGo = new GameObject("OvenBreakdown");
var ev = eventGo.AddComponent<OvenBreakdown>();
var dso = new SerializedObject(dropper);
var eso = new SerializedObject(ev);
eso.FindProperty("game").objectReferenceValue = game;
eso.FindProperty("oven").objectReferenceValue = oven;
eso.FindProperty("announcer").objectReferenceValue = announcer;
eso.FindProperty("tempGame").objectReferenceValue = tempGame;
eso.FindProperty("minX").floatValue = dso.FindProperty("minX").floatValue;
eso.FindProperty("maxX").floatValue = dso.FindProperty("maxX").floatValue;
eso.FindProperty("spawnY").floatValue = dso.FindProperty("dropY").floatValue;
eso.ApplyModifiedPropertiesWithoutUndo();
log.Append("이벤트 연결");

EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
AssetDatabase.SaveAssets();
return log.ToString();

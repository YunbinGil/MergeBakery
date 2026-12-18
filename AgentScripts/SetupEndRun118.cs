// Edit Mode (#118): 일시정지 패널에 클래식 모드용 "기록 저장하고 끝내기" 버튼(EndRunButton)을 만들고 PauseView에 연결한 뒤 씬을 저장한다.
// 영업 모드의 매장 문 닫기 버튼과 같은 자리(창 오른쪽 바깥, 아래 끝 맞춤)에 둔다. 두 버튼은 모드가 달라 동시에 보이지 않는다.
// 글자는 PauseView가 상태에 맞춰 바꾼다 (신기록이면 "기록 저장하고 끝내기", 아니면 "저장 없이 끝내기"). 너비는 더 긴 쪽에 맞춘다.
// 다시 실행하면 이 스크립트가 만든 것을 지우고 새로 만든다.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";

Color Hex(string h, float a = 1f) { ColorUtility.TryParseHtmlString(h, out var c); c.a = a; return c; }
var TEXT = Hex("#3B3030"); var DANGER = Hex("#C8553D");

Sprite S(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/UI/{name}.png");
var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Ramche SDF.asset");
var canvas = GameObject.Find("HUD").transform;
var panel = canvas.Find("PausePanel");
var pauseView = canvas.GetComponent<PauseView>();
if (panel == null || pauseView == null) return "PausePanel 또는 PauseView 없음";
float Up4(float v) => Mathf.Ceil(v / 4f) * 4f;
var C = new Vector2(0.5f, 0.5f);
var TOP = new Vector2(0.5f, 1f);

Vector2 Pref(TMP_Text t)
{
    var probe = new GameObject("_Measure", typeof(RectTransform), typeof(TextMeshProUGUI));
    probe.transform.SetParent(canvas, false);
    var m = probe.GetComponent<TextMeshProUGUI>();
    m.font = font; m.fontSize = t.fontSize; m.richText = true; m.textWrappingMode = TextWrappingModes.NoWrap;
    var v = m.GetPreferredValues(t.text, 9999f, 9999f);
    Object.DestroyImmediate(probe);
    return v;
}
void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
{
    rt.anchorMin = rt.anchorMax = anchor;
    rt.pivot = pivot;
    rt.anchoredPosition = pos;
    rt.sizeDelta = size;
}
void Sliced(Image img, Sprite sprite, Color color)
{
    img.sprite = sprite; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; img.fillCenter = true; img.color = color;
}

// ── 다시 실행할 때: 이 스크립트가 만든 것 지우기
foreach (var name in new[] { "EndRunButton" })
{
    var old = panel.Find(name);
    if (old != null) Object.DestroyImmediate(old.gameObject);
}

var window = (RectTransform)panel.Find("Window");
var resume = (RectTransform)panel.Find("ResumeButton");   // 주 버튼 원본
var titleBtn = (RectTransform)panel.Find("TitleButton");  // 보조 버튼 원본
var pauseText = panel.Find("PauseText").GetComponent<TMP_Text>();
TMP_Text Label(RectTransform b) => b.Find("Label").GetComponent<TMP_Text>();
RectTransform Clone(RectTransform source, Transform parent, string name, string text, Color color)
{
    var rt = (RectTransform)Object.Instantiate(source.gameObject, parent, false).transform;
    rt.name = name;
    rt.GetComponent<Button>().onClick = new Button.ButtonClickedEvent();
    var label = Label(rt);
    label.text = text;
    label.color = color;
    return rt;
}
Vector2 ButtonSize(params RectTransform[] bs)
{
    float w = 0f, h = 0f;
    foreach (var b in bs)
    {
        var p = Pref(Label(b));
        w = Mathf.Max(w, Up4(p.x + 64f * 2f));
        h = Mathf.Max(h, Up4(p.y + 16f * 2f + 16f));
    }
    return new Vector2(w, h);
}

// ── 끝내기 버튼 (CloseShopButton 자리, 보조 버튼 + 기본 글자색)
var endRun = Clone(titleBtn, panel, "EndRunButton", "기록 저장하고 끝내기", TEXT);
var longLabel = Label(endRun);
var sizeLong = Pref(longLabel);
longLabel.text = "저장 없이 끝내기";
var sizeShort = Pref(longLabel);
longLabel.text = "기록 저장하고 끝내기";
float w = Up4(Mathf.Max(sizeLong.x, sizeShort.x) + 64f * 2f), h = Up4(sizeLong.y + 16f * 2f + 16f);
float windowRight = window.anchoredPosition.x + window.sizeDelta.x * (1f - window.pivot.x);
float windowBottom = window.anchoredPosition.y - window.sizeDelta.y * window.pivot.y;
Place(endRun, C, Vector2.zero, new Vector2(windowRight + 32f, windowBottom), new Vector2(w, h));

var so = new SerializedObject(pauseView);
so.FindProperty("endRunButton").objectReferenceValue = endRun.GetComponent<Button>();
so.FindProperty("endRunLabel").objectReferenceValue = Label(endRun);
so.ApplyModifiedPropertiesWithoutUndo();

var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
return $"endRun {w}x{h} at ({windowRight + 32f}, {windowBottom})";

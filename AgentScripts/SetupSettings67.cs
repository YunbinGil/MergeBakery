// Edit Mode (#67): 타이틀 화면에 설정 버튼과 설정 창을 만들고 씬을 저장한다.
// - 설정 버튼: 타이틀 오른쪽 위, 일시정지 버튼(보조 버튼)을 복제해 "설정"
// - 설정 창(Title/SettingsPanel): 어두운 덮개 + ui_window 창. 제목 "설정" → 효과음·배경음악 슬라이더(일시정지 메뉴 줄 복제)
//   → 화면 줄 [화면][창모드][전체화면] (보조 버튼, 고른 쪽 오른쪽 위 모서리에 ui_check 배지) → 닫기(주 버튼)
// - HUD에 SettingsView를 붙여 연결하고, TitleView.settings에 연결
// 다시 실행하면 이 스크립트가 만든 것을 지우고 새로 만든다.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";

Color Hex(string h, float a = 1f) { ColorUtility.TryParseHtmlString(h, out var c); c.a = a; return c; }
var TEXT = Hex("#3B3030");
Sprite S(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/UI/{name}.png");
var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Ramche SDF.asset");
var hud = GameObject.Find("HUD").transform;
var title = hud.Find("Title");
var pause = hud.Find("PausePanel");
var titleView = hud.GetComponent<TitleView>();
if (title == null || pause == null || titleView == null) return "Title, PausePanel 또는 TitleView 없음";
float Up4(float v) => Mathf.Ceil(v / 4f) * 4f;
var C = new Vector2(0.5f, 0.5f);
var TOP = new Vector2(0.5f, 1f);

Vector2 Pref(TMP_Text t, string sample = null)
{
    var probe = new GameObject("_Measure", typeof(RectTransform), typeof(TextMeshProUGUI));
    probe.transform.SetParent(hud, false);
    var m = probe.GetComponent<TextMeshProUGUI>();
    m.font = font; m.fontSize = t.fontSize; m.fontStyle = t.fontStyle; m.richText = true; m.textWrappingMode = TextWrappingModes.NoWrap;
    var v = m.GetPreferredValues(sample ?? t.text, 9999f, 9999f);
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
RectTransform Clone(Transform src, Transform parent, string name)
{
    var rt = (RectTransform)Object.Instantiate(src.gameObject, parent, false).transform;
    rt.name = name;
    rt.gameObject.SetActive(true);
    var btn = rt.GetComponent<Button>();
    if (btn != null) btn.onClick = new Button.ButtonClickedEvent();
    return rt;
}
TMP_Text Label(Transform b) => b.Find("Label").GetComponent<TMP_Text>();

// ── 다시 실행할 때: 이 스크립트가 만든 것 지우기
foreach (var name in new[] { "SettingsButton", "SettingsPanel" })
{
    var old = title.Find(name);
    if (old != null) Object.DestroyImmediate(old.gameObject);
}
var oldView = hud.GetComponent<SettingsView>();
if (oldView != null) Object.DestroyImmediate(oldView);

// ── 설정 버튼 (타이틀 오른쪽 위)
var openButton = Clone(hud.Find("PauseButton"), title, "SettingsButton");
var openLabel = Label(openButton);
openLabel.text = "설정";
var openPref = Pref(openLabel);
Place(openButton, Vector2.one, Vector2.one, new Vector2(-24f, -24f),
    new Vector2(Up4(openPref.x + 48f * 2f), ((RectTransform)hud.Find("PauseButton")).sizeDelta.y));

// ── 덮개 + 창 (일시정지 패널과 같은 덮개 색·창 그림)
var panel = new GameObject("SettingsPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup), typeof(FadeInPanel));
panel.layer = title.gameObject.layer;
var panelRt = (RectTransform)panel.transform;
panelRt.SetParent(title, false);
panelRt.anchorMin = Vector2.zero; panelRt.anchorMax = Vector2.one; panelRt.offsetMin = panelRt.offsetMax = Vector2.zero;
var dim = panel.GetComponent<Image>();
dim.color = pause.GetComponent<Image>().color;
dim.raycastTarget = true;

var window = Clone(pause.Find("Window"), panelRt, "Window");
var heading = Clone(pause.Find("PauseText"), panelRt, "Heading");
var headingText = heading.GetComponent<TMP_Text>();
headingText.text = "설정";

// 음량 줄은 일시정지 메뉴 줄을 복제
var sfxRow = Clone(pause.Find("SfxRow"), panelRt, "SfxRow");
var bgmRow = Clone(pause.Find("BgmRow"), panelRt, "BgmRow");
var rowLabelSize = Label(sfxRow).fontSize;
float labelW = ((RectTransform)Label(sfxRow).transform).sizeDelta.x;
float rowH = sfxRow.sizeDelta.y;
const float RowGap = 24f, LabelGap = 24f;

// 화면 줄: [화면][창모드][전체화면]
var displayRow = new GameObject("DisplayRow", typeof(RectTransform));
displayRow.layer = panel.layer;
var displayRowRt = (RectTransform)displayRow.transform;
displayRowRt.SetParent(panelRt, false);
var displayLabel = Object.Instantiate(Label(sfxRow).gameObject, displayRowRt, false).GetComponent<TMP_Text>();
displayLabel.name = "Label";
displayLabel.text = "화면";
labelW = Mathf.Max(labelW, Up4(Pref(displayLabel).x));

var secondarySrc = pause.Find("TitleButton");
const float CheckSize = 44f, PadX = 40f, OptionGap = 24f;
RectTransform Option(string name, string text, out GameObject check)
{
    var b = Clone(secondarySrc, displayRowRt, name);
    var l = Label(b);
    l.text = text;
    l.fontSize = rowLabelSize;
    var c = new GameObject("Check", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
    c.layer = panel.layer;
    var cr = (RectTransform)c.transform;
    cr.SetParent(b, false);
    var ci = c.GetComponent<Image>();
    ci.sprite = S("ui_check"); ci.raycastTarget = false;
    // 배지는 버튼 오른쪽 위 모서리에 걸친다 (모서리에서 도트 2개 안쪽이 배지 중심)
    Place(cr, Vector2.one, C, new Vector2(-8f, -8f), new Vector2(CheckSize, CheckSize));
    check = c;
    return b;
}
var windowed = Option("WindowedButton", "창모드", out var windowedCheck);
var fullScreen = Option("FullScreenButton", "전체화면", out var fullScreenCheck);
float optionW = 0f;
foreach (var b in new[] { windowed, fullScreen }) optionW = Mathf.Max(optionW, Up4(Pref(Label(b)).x + PadX * 2f));
float optionH = Up4(Pref(Label(windowed)).y + 16f * 2f + 16f);

// 줄 너비를 맞추고, 라벨 열을 같은 너비로
float displayW = labelW + LabelGap + optionW * 2f + OptionGap;
float sliderW = ((RectTransform)sfxRow.Find("Slider")).sizeDelta.x;
float rowW = Mathf.Max(labelW + LabelGap + sliderW, displayW);
foreach (var row in new[] { sfxRow, bgmRow })
{
    var lr = (RectTransform)row.Find("Label");
    lr.sizeDelta = new Vector2(labelW, 0f);
    var sr = (RectTransform)row.Find("Slider");
    sr.sizeDelta = new Vector2(rowW - labelW - LabelGap, sr.sizeDelta.y);
}
{
    var lr = displayLabel.rectTransform;
    lr.anchorMin = new Vector2(0f, 0f); lr.anchorMax = new Vector2(0f, 1f); lr.pivot = new Vector2(0f, 0.5f);
    lr.anchoredPosition = Vector2.zero; lr.sizeDelta = new Vector2(labelW, 0f);
    Place(windowed, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(labelW + LabelGap, 0f), new Vector2(optionW, optionH));
    Place(fullScreen, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(labelW + LabelGap + optionW + OptionGap, 0f), new Vector2(optionW, optionH));
}

// 닫기 (주 버튼)
var close = Clone(pause.Find("ResumeButton"), panelRt, "CloseButton");
Label(close).text = "닫기";
var closePref = Pref(Label(close));
float closeW = Up4(closePref.x + 64f * 2f), closeH = Up4(closePref.y + 16f * 2f + 16f);

// ── 배치: 제목 → 효과음 → 배경음악 → 화면 → 닫기. 창 크기는 내용에 맞춘다.
const float Pad = 64f, SectionGap = 40f;
var headingSize = Pref(headingText);
float contentW = Mathf.Max(headingSize.x, rowW, closeW);
float pw = Up4(contentW + 96f * 2f);
float ph = Up4(Pad + Up4(headingSize.y) + SectionGap + rowH * 2f + RowGap * 2f + optionH + SectionGap + closeH + Pad);
Place(window, C, C, Vector2.zero, new Vector2(pw, ph));
float y = ph / 2f - Pad;
Place(heading, C, TOP, new Vector2(0f, y), new Vector2(pw - 64f, Up4(headingSize.y)));
y -= Up4(headingSize.y) + SectionGap;
Place(sfxRow, C, TOP, new Vector2(0f, y), new Vector2(rowW, rowH));
y -= rowH + RowGap;
Place(bgmRow, C, TOP, new Vector2(0f, y), new Vector2(rowW, rowH));
y -= rowH + RowGap;
Place(displayRowRt, C, TOP, new Vector2(0f, y), new Vector2(rowW, optionH));
y -= optionH + SectionGap;
Place(close, C, TOP, new Vector2(0f, y), new Vector2(closeW, closeH));

int i = 0;
foreach (var t in new Transform[] { window, heading, sfxRow, bgmRow, displayRowRt, close })
    t.SetSiblingIndex(i++);
panelRt.SetAsLastSibling();
panel.SetActive(false);

// ── SettingsView 연결
var view = hud.gameObject.AddComponent<SettingsView>();
var so = new SerializedObject(view);
so.FindProperty("game").objectReferenceValue = Object.FindFirstObjectByType<GameManager>();
so.FindProperty("openButton").objectReferenceValue = openButton.GetComponent<Button>();
so.FindProperty("panel").objectReferenceValue = panel;
so.FindProperty("closeButton").objectReferenceValue = close.GetComponent<Button>();
so.FindProperty("sfxSlider").objectReferenceValue = sfxRow.Find("Slider").GetComponent<Slider>();
so.FindProperty("bgmSlider").objectReferenceValue = bgmRow.Find("Slider").GetComponent<Slider>();
so.FindProperty("windowedButton").objectReferenceValue = windowed.GetComponent<Button>();
so.FindProperty("fullScreenButton").objectReferenceValue = fullScreen.GetComponent<Button>();
so.FindProperty("windowedCheck").objectReferenceValue = windowedCheck;
so.FindProperty("fullScreenCheck").objectReferenceValue = fullScreenCheck;
so.FindProperty("closeAction").objectReferenceValue = new SerializedObject(hud.GetComponent<ScreenFlow>()).FindProperty("pauseAction").objectReferenceValue;
so.ApplyModifiedPropertiesWithoutUndo();

var tso = new SerializedObject(titleView);
tso.FindProperty("settings").objectReferenceValue = view;
tso.ApplyModifiedPropertiesWithoutUndo();

var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
return $"window {pw}x{ph}; row {rowW}; labelW {labelW}; option {optionW}x{optionH}; close {closeW}x{closeH}; open {openButton.sizeDelta}";

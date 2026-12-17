// Edit Mode (#83): 설정 창에 창모드 해상도 드롭다운 줄을 만들고 씬을 저장한다.
// - 화면 줄 아래에 [해상도][드롭다운] 줄: 보조 버튼 그림(ui_button_secondary) 드롭다운, 펼침 목록은 ui_panel,
//   화살표는 ui_icon_arrow_right를 아래로 돌려 쓴다. 글자는 Ramche 36 (12의 배수).
// - SettingsView.resolutionDropdown·resolutionArrow 연결, 설정 창 높이를 줄 하나만큼 늘림
// 다시 실행하면 이 스크립트가 만든 줄을 지우고 새로 만든다. SetupSettings67.cs를 먼저 실행한 씬이어야 한다.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";

Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
var TEXT = Hex("#3B3030");
Sprite S(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/UI/{name}.png");
var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Ramche SDF.asset");
var hud = GameObject.Find("HUD").transform;
var panelRt = hud.Find("Title/SettingsPanel") as RectTransform;
var view = hud.GetComponent<SettingsView>();
if (panelRt == null || view == null) return "SettingsPanel 또는 SettingsView 없음 (SetupSettings67.cs 먼저)";
float Up4(float v) => Mathf.Ceil(v / 4f) * 4f;
var C = new Vector2(0.5f, 0.5f);
var TOP = new Vector2(0.5f, 1f);
var LEFTMID = new Vector2(0f, 0.5f);
void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
{
    rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
}
void Stretch(RectTransform rt, Vector2 min, Vector2 max)
{
    rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = min; rt.offsetMax = max;
}
GameObject NewUi(string name, Transform parent, params System.Type[] comps)
{
    var types = new System.Type[comps.Length + 1];
    types[0] = typeof(RectTransform);
    comps.CopyTo(types, 1);
    var go = new GameObject(name, types);
    go.layer = panelRt.gameObject.layer;
    go.transform.SetParent(parent, false);
    return go;
}
Vector2 Pref(TMP_Text t, string sample)
{
    var probe = new GameObject("_Measure", typeof(RectTransform), typeof(TextMeshProUGUI));
    probe.transform.SetParent(hud, false);
    var m = probe.GetComponent<TextMeshProUGUI>();
    m.font = font; m.fontSize = t.fontSize; m.fontStyle = t.fontStyle; m.textWrappingMode = TextWrappingModes.NoWrap;
    var v = m.GetPreferredValues(sample, 9999f, 9999f);
    Object.DestroyImmediate(probe);
    return v;
}

// ── 다시 실행할 때: 이전 줄 지우기 (창 높이는 줄 하나 뺀 값으로 되돌림)
var window = (RectTransform)panelRt.Find("Window");
var displayRowRt = (RectTransform)panelRt.Find("DisplayRow");
var close = (RectTransform)panelRt.Find("CloseButton");
var bgmRow = (RectTransform)panelRt.Find("BgmRow");
var sfxRow = (RectTransform)panelRt.Find("SfxRow");
var heading = (RectTransform)panelRt.Find("Heading");
var oldRow = panelRt.Find("ResolutionRow");
float optionH = displayRowRt.sizeDelta.y;
const float RowGap = 24f, SectionGap = 40f, LabelGap = 24f;
if (oldRow != null)
{
    window.sizeDelta = new Vector2(window.sizeDelta.x, window.sizeDelta.y - optionH - RowGap);
    Object.DestroyImmediate(oldRow.gameObject);
}

// ── 줄: [해상도] [드롭다운]
var row = NewUi("ResolutionRow", panelRt);
var rowRt = (RectTransform)row.transform;
var displayLabel = displayRowRt.Find("Label").GetComponent<TMP_Text>();
var label = Object.Instantiate(displayLabel.gameObject, rowRt, false).GetComponent<TMP_Text>();
label.name = "Label";
label.text = "해상도";
float labelW = ((RectTransform)displayLabel.transform).sizeDelta.x;
if (Up4(Pref(label, "해상도").x) > labelW) return "라벨 열이 해상도 글자보다 좁음: 설정 창 라벨 너비를 늘려야 함";
((RectTransform)label.transform).sizeDelta = new Vector2(labelW, 0f);

// 드롭다운 본체: 화면 모드 보조 버튼을 복제해 Button 대신 TMP_Dropdown을 단다
var src = displayRowRt.Find("WindowedButton");
var ddGo = Object.Instantiate(src.gameObject, rowRt, false);
ddGo.name = "ResolutionDropdown";
var check = ddGo.transform.Find("Check");
if (check != null) Object.DestroyImmediate(check.gameObject);
var btn = ddGo.GetComponent<Button>();
var spriteState = btn.spriteState;
var transition = btn.transition;
Object.DestroyImmediate(btn);
var bodyImg = ddGo.GetComponent<Image>();
var dd = ddGo.AddComponent<TMP_Dropdown>();
dd.targetGraphic = bodyImg;
dd.transition = transition;
dd.spriteState = spriteState;
var navigation = dd.navigation; navigation.mode = Navigation.Mode.None; dd.navigation = navigation;

const int FontSize = 36;
const string Longest = "2560x1080 (21:9)";
var caption = ddGo.transform.Find("Label").GetComponent<TMP_Text>();
caption.fontSize = FontSize;
caption.color = TEXT;
caption.alignment = TextAlignmentOptions.MidlineLeft;
caption.textWrappingMode = TextWrappingModes.NoWrap;
const float PadX = 32f;
var arrowSize = new Vector2(32f, 28f); // 8×7 도트, 도트 하나 = 4단위
var textPref = Pref(caption, Longest);
float ddW = Up4(PadX + textPref.x + PadX + arrowSize.x + PadX);
float ddH = Up4(Pref(caption, Longest).y + 16f * 2f + 16f);
dd.captionText = (TMP_Text)caption;
Stretch((RectTransform)caption.transform, new Vector2(PadX, 0f), new Vector2(-(PadX + arrowSize.x + PadX), 0f));

var arrow = NewUi("Arrow", ddGo.transform, typeof(CanvasRenderer), typeof(Image));
var arrowImg = arrow.GetComponent<Image>();
arrowImg.sprite = S("ui_icon_arrow_right"); arrowImg.color = TEXT; arrowImg.raycastTarget = false;
Place((RectTransform)arrow.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-PadX, 0f), arrowSize);
arrow.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);

// 펼침 목록: 드롭다운 아래, 한 번에 4칸까지 보이고 나머지는 휠로 넘긴다
float itemH = ddH;
const int VisibleItems = 4;
var template = NewUi("Template", ddGo.transform, typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect));
var templateRt = (RectTransform)template.transform;
Place(templateRt, new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(0f, itemH * VisibleItems + 16f));
templateRt.anchorMin = new Vector2(0f, 0f); templateRt.anchorMax = new Vector2(1f, 0f);
templateRt.sizeDelta = new Vector2(0f, itemH * VisibleItems + 16f);
var tImg = template.GetComponent<Image>();
tImg.sprite = S("ui_panel"); tImg.type = Image.Type.Sliced; tImg.color = Color.white;
var viewport = NewUi("Viewport", templateRt, typeof(RectMask2D));
Stretch((RectTransform)viewport.transform, new Vector2(8f, 8f), new Vector2(-8f, -8f));
var content = NewUi("Content", viewport.transform);
var contentRt = (RectTransform)content.transform;
contentRt.anchorMin = new Vector2(0f, 1f); contentRt.anchorMax = new Vector2(1f, 1f); contentRt.pivot = TOP;
contentRt.anchoredPosition = Vector2.zero; contentRt.sizeDelta = new Vector2(0f, itemH);
var item = NewUi("Item", contentRt, typeof(Toggle));
var itemRt = (RectTransform)item.transform;
itemRt.anchorMin = new Vector2(0f, 0.5f); itemRt.anchorMax = new Vector2(1f, 0.5f); itemRt.pivot = C;
itemRt.anchoredPosition = Vector2.zero; itemRt.sizeDelta = new Vector2(0f, itemH);
var itemBg = NewUi("Item Background", itemRt, typeof(CanvasRenderer), typeof(Image));
Stretch((RectTransform)itemBg.transform, Vector2.zero, Vector2.zero);
var itemBgImg = itemBg.GetComponent<Image>();
itemBgImg.color = Color.white;
var itemCheck = NewUi("Item Checkmark", itemRt, typeof(CanvasRenderer), typeof(Image));
var checkImg = itemCheck.GetComponent<Image>();
checkImg.sprite = S("ui_check"); checkImg.raycastTarget = false;
Place((RectTransform)itemCheck.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-PadX, 0f), new Vector2(44f, 44f));
var itemLabel = NewUi("Item Label", itemRt, typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
itemLabel.font = font; itemLabel.fontSize = FontSize; itemLabel.color = TEXT;
itemLabel.alignment = TextAlignmentOptions.MidlineLeft; itemLabel.textWrappingMode = TextWrappingModes.NoWrap;
itemLabel.raycastTarget = false;
Stretch((RectTransform)itemLabel.transform, new Vector2(PadX, 0f), new Vector2(-(PadX + 44f + PadX), 0f));

var toggle = item.GetComponent<Toggle>();
toggle.targetGraphic = itemBgImg;
toggle.graphic = checkImg;
toggle.isOn = true;
toggle.transition = Selectable.Transition.ColorTint;
var tc = toggle.colors;
tc.normalColor = new Color(1f, 1f, 1f, 0f);
tc.highlightedColor = Hex("#EDE6DA");
tc.selectedColor = Hex("#EDE6DA");
tc.pressedColor = Hex("#D9CDB9");
tc.fadeDuration = 0f;
toggle.colors = tc;
var tn = toggle.navigation; tn.mode = Navigation.Mode.None; toggle.navigation = tn;

var scroll = template.GetComponent<ScrollRect>();
scroll.viewport = (RectTransform)viewport.transform;
scroll.content = contentRt;
scroll.horizontal = false; scroll.vertical = true;
scroll.movementType = ScrollRect.MovementType.Clamped;
scroll.scrollSensitivity = itemH;
dd.template = templateRt;
dd.itemText = itemLabel;
template.SetActive(false);

// 기본 항목 (실행 중 SettingsView가 모니터에 맞춰 다시 채운다)
dd.options.Clear();
dd.options.Add(new TMP_Dropdown.OptionData("1920x1080 (16:9)"));
dd.value = 0;
dd.RefreshShownValue();

// ── 배치: 라벨 | 드롭다운
float rowW = Mathf.Max(window.sizeDelta.x - 96f * 2f, labelW + LabelGap + ddW);
var oldRowW = ((RectTransform)sfxRow).sizeDelta.x;
rowW = Mathf.Max(oldRowW, labelW + LabelGap + ddW);
if (rowW > oldRowW + 0.5f) return $"줄 너비 {rowW}가 기존 {oldRowW}보다 넓음: 설정 창 너비를 늘려야 함";
Place(rowRt, C, TOP, Vector2.zero, new Vector2(oldRowW, ddH));
var lr = (RectTransform)label.transform;
lr.anchorMin = new Vector2(0f, 0f); lr.anchorMax = new Vector2(0f, 1f); lr.pivot = LEFTMID;
lr.anchoredPosition = Vector2.zero; lr.sizeDelta = new Vector2(labelW, 0f);
var ddRt = (RectTransform)ddGo.transform;
Place(ddRt, LEFTMID, LEFTMID, new Vector2(labelW + LabelGap, 0f), new Vector2(Mathf.Max(ddW, oldRowW - labelW - LabelGap), ddH));

// 창 높이를 줄 하나만큼 늘리고, 화면 줄 아래로 밀어 다시 놓는다
float ph = window.sizeDelta.y + ddH + RowGap;
window.sizeDelta = new Vector2(window.sizeDelta.x, ph);
float rowH = sfxRow.sizeDelta.y;
float closeH = close.sizeDelta.y;
float headingH = heading.sizeDelta.y;
const float Pad = 64f;
float y = ph / 2f - Pad;
Place(heading, C, TOP, new Vector2(0f, y), heading.sizeDelta);
y -= headingH + SectionGap;
Place(sfxRow, C, TOP, new Vector2(0f, y), sfxRow.sizeDelta); y -= rowH + RowGap;
Place(bgmRow, C, TOP, new Vector2(0f, y), bgmRow.sizeDelta); y -= rowH + RowGap;
Place(displayRowRt, C, TOP, new Vector2(0f, y), displayRowRt.sizeDelta); y -= displayRowRt.sizeDelta.y + RowGap;
Place(rowRt, C, TOP, new Vector2(0f, y), rowRt.sizeDelta); y -= ddH + SectionGap;
Place(close, C, TOP, new Vector2(0f, y), close.sizeDelta);
int i = 0;
foreach (var t in new Transform[] { window, heading, sfxRow, bgmRow, displayRowRt, rowRt, close }) t.SetSiblingIndex(i++);
panelRt.SetAsLastSibling();

// ── SettingsView 연결
var so = new SerializedObject(view);
so.FindProperty("resolutionDropdown").objectReferenceValue = dd;
so.FindProperty("resolutionArrow").objectReferenceValue = arrowImg;
so.ApplyModifiedPropertiesWithoutUndo();

var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
return $"window {window.sizeDelta}; row {rowRt.sizeDelta}; dropdown {ddRt.sizeDelta}; item {itemH}; list {templateRt.sizeDelta}; close y {close.anchoredPosition.y}";

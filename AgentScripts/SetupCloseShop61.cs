// Edit Mode (#61): 일시정지 패널에 매장 문 닫기 버튼과 확인 창을 만들고 PauseView에 연결한 뒤 씬을 저장한다.
// - CloseShopButton: 일시정지 창 오른쪽 바깥(아래 끝 맞춤)에 둔다 (영업 모드에서만 켜지므로 클래식 모드에서 창 안에 빈자리가 생기지 않게, 일반 메뉴와 떨어뜨려 실수로 누르지 않게).
//   보조 버튼 + 위험색(#C8553D) 글자.
// - CloseShopConfirm: 패널 전체를 덮는 반투명 막 + 가운데 작은 창(ui_window). 문구, 계속 영업(주 버튼), 마감하기(보조 버튼, 위험색 글자).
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
foreach (var name in new[] { "CloseShopButton", "CloseShopConfirm" })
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

// ── 매장 문 닫기 버튼: 창 오른쪽 바깥, 창 아래 끝에 맞춘다 (창이 화면 높이를 거의 다 써서 아래에는 자리가 없다)
var closeShop = Clone(titleBtn, panel, "CloseShopButton", "매장 문 닫기", DANGER);
var closeSize = ButtonSize(closeShop);
float windowRight = window.anchoredPosition.x + window.sizeDelta.x * (1f - window.pivot.x);
float windowBottom = window.anchoredPosition.y - window.sizeDelta.y * window.pivot.y;
Place(closeShop, C, Vector2.zero, new Vector2(windowRight + 32f, windowBottom), closeSize);

// ── 확인 창
var confirm = new GameObject("CloseShopConfirm", typeof(RectTransform), typeof(Image));
confirm.layer = panel.gameObject.layer;
var confirmRt = (RectTransform)confirm.transform;
confirmRt.SetParent(panel, false);
confirmRt.anchorMin = Vector2.zero; confirmRt.anchorMax = Vector2.one; confirmRt.offsetMin = confirmRt.offsetMax = Vector2.zero;
var dim = confirm.GetComponent<Image>();
dim.color = Hex("#3B3030", 0.5f); // 뒤 메뉴를 가리고 누르지 못하게 막는다
dim.raycastTarget = true;

var cw = (RectTransform)Object.Instantiate(window.gameObject, confirmRt, false).transform;
cw.name = "Window";
for (int c = cw.childCount - 1; c >= 0; c--) Object.DestroyImmediate(cw.GetChild(c).gameObject);

var msg = (RectTransform)Object.Instantiate(pauseText.gameObject, confirmRt, false).transform;
msg.name = "Message";
var msgText = msg.GetComponent<TMP_Text>();
msgText.text = "지금 매출로\n영업을 마칠까요?";
msgText.fontSize = 48;
msgText.color = TEXT;
msgText.alignment = TextAlignmentOptions.Center;

var cancel = Clone(resume, confirmRt, "CancelButton", "계속 영업", Color.white);
var ok = Clone(titleBtn, confirmRt, "ConfirmButton", "마감하기", DANGER);
var bs = ButtonSize(cancel, ok);

const float Pad = 64f, Gap = 40f, ButtonGap = 24f;
var msgSize = Pref(msgText);
float cwW = Up4(Mathf.Max(msgSize.x, bs.x * 2f + ButtonGap) + 96f * 2f);
float cwH = Up4(Pad + Up4(msgSize.y) + Gap + bs.y + Pad);
Place(cw, C, C, Vector2.zero, new Vector2(cwW, cwH));
float y = cwH / 2f - Pad;
Place(msg, C, TOP, new Vector2(0f, y), new Vector2(cwW - 64f, Up4(msgSize.y)));
y -= Up4(msgSize.y) + Gap;
Place(cancel, C, TOP, new Vector2(-(bs.x + ButtonGap) / 2f, y), bs);
Place(ok, C, TOP, new Vector2((bs.x + ButtonGap) / 2f, y), bs);
confirm.SetActive(false);
confirmRt.SetAsLastSibling(); // 메뉴 위에 그린다

// ── PauseView 연결
var so = new SerializedObject(pauseView);
so.FindProperty("closeShopButton").objectReferenceValue = closeShop.GetComponent<Button>();
so.FindProperty("closeShopConfirm").objectReferenceValue = confirm;
so.FindProperty("confirmCloseButton").objectReferenceValue = ok.GetComponent<Button>();
so.FindProperty("cancelCloseButton").objectReferenceValue = cancel.GetComponent<Button>();
so.ApplyModifiedPropertiesWithoutUndo();

var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
return $"closeShop {closeSize} at ({windowRight + 32f}, {windowBottom}); confirm window {cwW}x{cwH}; buttons {bs}";

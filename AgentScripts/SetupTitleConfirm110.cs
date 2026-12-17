// Edit Mode (#110): 일시정지 패널의 "타이틀로 돌아가기"에 확인 창을 만들고 PauseView에 연결한 뒤 씬을 저장한다.
// 매장 문 닫기 확인 창(CloseShopConfirm)을 복제해 문구·버튼만 바꾼다: 계속 플레이(주 버튼) · 돌아가기(보조 버튼, 위험색 글자).
// 다시 실행하면 이 스크립트가 만든 TitleConfirm을 지우고 새로 만든다. SetupCloseShop61이 먼저 실행돼 있어야 한다.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";

var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Ramche SDF.asset");
var canvas = GameObject.Find("HUD").transform;
var panel = canvas.Find("PausePanel");
var pauseView = canvas.GetComponent<PauseView>();
if (panel == null || pauseView == null) return "PausePanel 또는 PauseView 없음";
var source = panel.Find("CloseShopConfirm");
if (source == null) return "CloseShopConfirm 없음 (SetupCloseShop61 먼저)";
float Up4(float v) => Mathf.Ceil(v / 4f) * 4f;
var C = new Vector2(0.5f, 0.5f);
var TOP = new Vector2(0.5f, 1f);

Vector2 Pref(TMP_Text t, string text)
{
    var probe = new GameObject("_Measure", typeof(RectTransform), typeof(TextMeshProUGUI));
    probe.transform.SetParent(canvas, false);
    var m = probe.GetComponent<TextMeshProUGUI>();
    m.font = font; m.fontSize = t.fontSize; m.richText = true; m.textWrappingMode = TextWrappingModes.NoWrap;
    var v = m.GetPreferredValues(text, 9999f, 9999f);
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

var old = panel.Find("TitleConfirm");
if (old != null) Object.DestroyImmediate(old.gameObject);

var confirm = Object.Instantiate(source.gameObject, panel, false);
confirm.name = "TitleConfirm";
var confirmRt = (RectTransform)confirm.transform;
var cw = (RectTransform)confirmRt.Find("Window");
var msg = (RectTransform)confirmRt.Find("Message");
var cancel = (RectTransform)confirmRt.Find("CancelButton");
var ok = (RectTransform)confirmRt.Find("ConfirmButton");

const string Message = "메인메뉴로 돌아가면\n현재 플레이하던 판은 사라집니다.\n그래도 돌아가시겠습니까?";
var msgText = msg.GetComponent<TMP_Text>();
msgText.text = Message;
TMP_Text Label(RectTransform b) => b.Find("Label").GetComponent<TMP_Text>();
Label(cancel).text = "계속 플레이";
Label(ok).text = "돌아가기";

Vector2 ButtonSize(params RectTransform[] bs)
{
    float w = 0f, h = 0f;
    foreach (var b in bs)
    {
        var p = Pref(Label(b), Label(b).text);
        w = Mathf.Max(w, Up4(p.x + 64f * 2f));
        h = Mathf.Max(h, Up4(p.y + 16f * 2f + 16f));
    }
    return new Vector2(w, h);
}
var bs = ButtonSize(cancel, ok);
const float Pad = 64f, Gap = 40f, ButtonGap = 24f;
var msgSize = Pref(msgText, Message);
float cwW = Up4(Mathf.Max(msgSize.x, bs.x * 2f + ButtonGap) + 96f * 2f);
float cwH = Up4(Pad + Up4(msgSize.y) + Gap + bs.y + Pad);
Place(cw, C, C, Vector2.zero, new Vector2(cwW, cwH));
float y = cwH / 2f - Pad;
Place(msg, C, TOP, new Vector2(0f, y), new Vector2(cwW - 64f, Up4(msgSize.y)));
y -= Up4(msgSize.y) + Gap;
Place(cancel, C, TOP, new Vector2(-(bs.x + ButtonGap) / 2f, y), bs);
Place(ok, C, TOP, new Vector2((bs.x + ButtonGap) / 2f, y), bs);
confirm.SetActive(false);
confirmRt.SetAsLastSibling();

var so = new SerializedObject(pauseView);
so.FindProperty("titleConfirm").objectReferenceValue = confirm;
so.FindProperty("confirmTitleButton").objectReferenceValue = ok.GetComponent<Button>();
so.FindProperty("cancelTitleButton").objectReferenceValue = cancel.GetComponent<Button>();
so.ApplyModifiedPropertiesWithoutUndo();

var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
return $"title confirm window {cwW}x{cwH}; buttons {bs}; message {msgSize}";

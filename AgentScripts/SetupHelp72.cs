// Edit Mode (#72): 모드 선택 뒤로 가기 버튼과 플레이 중 도움말 버튼을 만들고 씬을 저장한다. 다시 실행하면 지우고 새로 만든다.
// - 룰지 창(Rulebook)을 HUD/ModeSelect 아래에서 HUD 바로 아래로 옮긴다 (플레이·일시정지 화면 위에도 뜨도록, 전환 막 바로 아래)
// - HUD/HelpButton: 모드 선택 물음표 버튼(RulebookButton)을 복제해 일시정지 버튼 왼쪽에 둔다 (세로 가운데 맞춤, 16 간격)
// - HUD/ModeSelect/BackButton: 같은 원형 버튼에 왼쪽 화살표 아이콘, 왼쪽 위 (물음표 버튼과 대칭)
// - RulebookView(flow, playButton, helpAction=Gameplay/Help, shopFirstPage=1), ModeSelectView.backButton,
//   PauseView.rulebook, ScreenFlow.rulebook 연결
// - HUD/HoverHint: 도움말 버튼(플레이 중)·모드 선택 물음표 버튼에 마우스를 올리면 커서 근처에 뜨는 힌트창
//   (검정 70% 판 + 흰 TMP 36, 레이캐스트 안 받음). 두 버튼의 HoverHint가 함께 쓴다
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
if (EditorApplication.isPlaying) return "Edit Mode에서만 실행";

Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
var TEXT = Hex("#3B3030");
var canvas = GameObject.Find("HUD").transform;
var modeSelect = canvas.Find("ModeSelect");
var pauseButton = canvas.Find("PauseButton") as RectTransform;
var questionButton = modeSelect != null ? modeSelect.Find("RulebookButton") : null;
var overlay = canvas.Find("TransitionOverlay");
if (modeSelect == null || pauseButton == null || questionButton == null || overlay == null) return "HUD 구성 요소 없음";

var rulebook = canvas.GetComponent<RulebookView>();
var flow = canvas.GetComponent<ScreenFlow>();
var pauseView = canvas.GetComponent<PauseView>();
var modeView = canvas.GetComponent<ModeSelectView>();

// 이전에 만든 것 지우기
foreach (var old in new[] { canvas.Find("HelpButton"), modeSelect.Find("BackButton"), canvas.Find("HoverHint") })
    if (old != null) Object.DestroyImmediate(old.gameObject);
var oldHint = questionButton.GetComponent<HoverHint>();
if (oldHint != null) Object.DestroyImmediate(oldHint);

// ── 룰지 창을 HUD 바로 아래, 전환 막 바로 아래로
var window = modeSelect.Find("Rulebook") ?? canvas.Find("Rulebook");
if (window == null) return "Rulebook 창 없음";
window.SetParent(canvas, false);
window.SetSiblingIndex(overlay.GetSiblingIndex());

// ── 도움말 버튼: 물음표 버튼 복제, 일시정지 버튼 왼쪽
var help = (RectTransform)Object.Instantiate(questionButton.gameObject, canvas).transform;
help.name = "HelpButton";
help.SetSiblingIndex(pauseButton.GetSiblingIndex() + 1);
help.anchorMin = help.anchorMax = help.pivot = Vector2.one;
float pauseLeft = pauseButton.anchoredPosition.x - pauseButton.sizeDelta.x;            // 일시정지 버튼 왼쪽 끝
float pauseMidY = pauseButton.anchoredPosition.y - pauseButton.sizeDelta.y / 2f;       // 일시정지 버튼 세로 가운데
help.anchoredPosition = new Vector2(pauseLeft - 16f, pauseMidY + help.sizeDelta.y / 2f);
help.gameObject.SetActive(false);   // 판이 시작되면 RulebookView가 켠다

// ── 뒤로 가기 버튼: 같은 원형 버튼, 글자 대신 왼쪽 화살표
var back = (RectTransform)Object.Instantiate(questionButton.gameObject, modeSelect).transform;
back.name = "BackButton";
back.SetSiblingIndex(questionButton.GetSiblingIndex());
back.anchorMin = back.anchorMax = back.pivot = new Vector2(0f, 1f);
back.anchoredPosition = new Vector2(24f, -24f);
var label = back.Find("Label");
if (label != null) Object.DestroyImmediate(label.gameObject);
var arrow = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/ui_icon_arrow_left.png");
if (arrow == null) return "ui_icon_arrow_left 없음";
var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
icon.layer = back.gameObject.layer;
var irt = (RectTransform)icon.transform;
irt.SetParent(back, false);
irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
irt.anchoredPosition = new Vector2(0f, 4f);   // 버튼 앞면 가운데 (아래 턱 3도트 - 위 외곽선 1도트)
irt.sizeDelta = arrow.rect.size * 4f;
var img = icon.GetComponent<Image>();
img.sprite = arrow; img.color = TEXT; img.raycastTarget = false;

// ── 힌트창: 룰지 창 바로 아래 (플레이·모드 선택 화면 버튼들보다 위)
var font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Fonts/Ramche SDF.asset");
var plate = new GameObject("HoverHint", typeof(RectTransform), typeof(Image));
plate.layer = canvas.gameObject.layer;
var hintRt = (RectTransform)plate.transform;
hintRt.SetParent(canvas, false);
hintRt.SetSiblingIndex(window.GetSiblingIndex());
hintRt.anchorMin = hintRt.anchorMax = new Vector2(0.5f, 0.5f);
hintRt.pivot = new Vector2(0f, 1f);
hintRt.sizeDelta = new Vector2(400f, 68f);
var plateImg = plate.GetComponent<Image>();
plateImg.sprite = null; plateImg.type = Image.Type.Simple;
plateImg.color = new Color(0f, 0f, 0f, 0.7f); plateImg.raycastTarget = false;
var hintText = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
hintText.layer = plate.layer;
var htRt = (RectTransform)hintText.transform;
htRt.SetParent(hintRt, false);
htRt.anchorMin = Vector2.zero; htRt.anchorMax = Vector2.one; htRt.pivot = new Vector2(0.5f, 0.5f);
htRt.offsetMin = Vector2.zero; htRt.offsetMax = Vector2.zero;
var tmp = hintText.GetComponent<TextMeshProUGUI>();
tmp.font = font; tmp.fontSize = 36; tmp.color = Color.white; tmp.alignment = TextAlignmentOptions.Center;
tmp.textWrappingMode = TextWrappingModes.NoWrap; tmp.raycastTarget = false; tmp.text = "H키를 눌러 도움말 확인하기";
plate.SetActive(false);
foreach (var b in new[] { help.gameObject, questionButton.gameObject })
{
    var hh = b.GetComponent<HoverHint>() ?? b.AddComponent<HoverHint>();
    var hso = new SerializedObject(hh);
    hso.FindProperty("hint").objectReferenceValue = hintRt;
    hso.FindProperty("label").objectReferenceValue = tmp;
    hso.FindProperty("text").stringValue = "H키를 눌러 도움말 확인하기";
    hso.ApplyModifiedPropertiesWithoutUndo();
}

// ── 도움말 키 (Gameplay/Help)
const string ControlsPath = "Assets/Settings/MergeDropControls.inputactions";
AssetDatabase.ImportAsset(ControlsPath, ImportAssetOptions.ForceUpdate);
InputActionReference helpRef = null;
foreach (var a in AssetDatabase.LoadAllAssetsAtPath(ControlsPath))
    if (a is InputActionReference r && r.action != null && r.action.name == "Help") helpRef = r;
if (helpRef == null) return "Gameplay/Help 액션 참조 없음";

// ── 연결
void Set(Object target, string field, Object value)
{
    var so = new SerializedObject(target);
    var p = so.FindProperty(field);
    if (p == null) throw new System.Exception($"{target.GetType().Name}.{field} 없음");
    p.objectReferenceValue = value;
    so.ApplyModifiedPropertiesWithoutUndo();
}
Set(rulebook, "flow", flow);
Set(rulebook, "playButton", help.GetComponent<Button>());
Set(rulebook, "helpAction", helpRef);
var rso = new SerializedObject(rulebook);
rso.FindProperty("shopFirstPage").intValue = 1;
rso.ApplyModifiedPropertiesWithoutUndo();
Set(modeView, "backButton", back.GetComponent<Button>());
Set(pauseView, "rulebook", rulebook);
Set(flow, "rulebook", rulebook);

var scene = canvas.gameObject.scene;
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
return $"HoverHint → HUD[{hintRt.GetSiblingIndex()}], Rulebook → HUD[{window.GetSiblingIndex()}], HelpButton {help.anchoredPosition}, BackButton {back.anchoredPosition}, Help 키 {helpRef.name}";

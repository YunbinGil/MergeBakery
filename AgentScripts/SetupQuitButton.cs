// Edit Mode: 타이틀 화면에 "게임 종료" 버튼을 만들고 TitleView.quitButton에 연결한 뒤 씬을 저장한다.
// 시작 버튼을 복제해 같은 초록 버튼 모양으로 만들고, 화면 오른쪽 아래에 시작 버튼 아래로 쌓는다(둘 다 크게). 다시 실행하면 지우고 새로 만든다.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";
var canvas = GameObject.Find("HUD").transform;
var title = canvas.Find("Title");
var view = canvas.GetComponentInChildren<TitleView>(true);
var old = title.Find("QuitButton");
if (old != null) Object.DestroyImmediate(old.gameObject);
var start = (RectTransform)title.Find("StartButton");
var rt = (RectTransform)Object.Instantiate(start.gameObject, title, false).transform;
rt.name = "QuitButton";
var btn = rt.GetComponent<Button>();
btn.onClick = new Button.ButtonClickedEvent(); // 시작 버튼과 같은 초록 스프라이트·상태 스프라이트를 그대로 쓴다
var label = rt.Find("Label").GetComponent<TMP_Text>();
label.text = "게임 종료"; label.fontSize = 48;
// 시작·종료 버튼은 화면 오른쪽 아래에 오른쪽 끝을 맞춰 크게 쌓는다 (위 시작, 아래 종료). 힌트는 원래대로 가운데 아래.
const float Right = -80f, Bottom = 64f, Gap = 24f, Width = 400f;
rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f); rt.pivot = new Vector2(1f, 0f);
rt.sizeDelta = new Vector2(Width, 140f);
rt.anchoredPosition = new Vector2(Right, Bottom);
label.fontSize = 64;
start.anchorMin = start.anchorMax = new Vector2(1f, 0f); start.pivot = new Vector2(1f, 0f);
start.sizeDelta = new Vector2(Width, 190f);
start.anchoredPosition = new Vector2(Right, Bottom + 140f + Gap);
start.Find("Label").GetComponent<TMP_Text>().fontSize = 96;
var size = rt.sizeDelta;
// 힌트(판+글자)는 계속 진했다 흐려졌다 한다
foreach (var n in new[] { "HintPlate", "Hint" })
{
    var h = title.Find(n).gameObject;
    if (h.GetComponent<CanvasGroup>() == null) h.AddComponent<CanvasGroup>();
    if (h.GetComponent<AlphaPulse>() == null) h.AddComponent<AlphaPulse>();
}
var so = new SerializedObject(view);
so.FindProperty("quitButton").objectReferenceValue = btn;
so.ApplyModifiedProperties();
EditorSceneManager.MarkSceneDirty(title.gameObject.scene);
EditorSceneManager.SaveScene(title.gameObject.scene);
return $"quit at {rt.anchoredPosition} size {size}";

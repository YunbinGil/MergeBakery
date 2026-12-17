// Edit Mode: 타이틀 화면에 "게임 종료" 버튼을 만들고 TitleView.quitButton에 연결한 뒤 씬을 저장한다.
// 시작 버튼을 복제해 같은 초록 버튼 모양으로 만들고, 시작 버튼 아래·힌트 판 위에 오른쪽 끝을 맞춰 둔다(시작 버튼은 그만큼 올린다). 다시 실행하면 지우고 새로 만든다.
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
// 아래 기준(피벗·앵커 아래 가운데) 배치: 힌트 판 위에 종료 버튼, 그 위에 시작 버튼
var size = new Vector2(start.sizeDelta.x - 16f, 100f); // 시작 버튼보다 조금 좁게, 오른쪽 끝을 맞춘다
rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f); rt.pivot = new Vector2(1f, 0f);
rt.sizeDelta = size;
var plate = (RectTransform)title.Find("HintPlate");
float quitY = plate.anchoredPosition.y + plate.sizeDelta.y + 8f;
rt.anchoredPosition = new Vector2(start.anchoredPosition.x + start.sizeDelta.x / 2f, quitY);
start.anchoredPosition = new Vector2(0f, quitY + size.y + 16f);
var so = new SerializedObject(view);
so.FindProperty("quitButton").objectReferenceValue = btn;
so.ApplyModifiedProperties();
EditorSceneManager.MarkSceneDirty(title.gameObject.scene);
EditorSceneManager.SaveScene(title.gameObject.scene);
return $"quit at {rt.anchoredPosition} size {size}";

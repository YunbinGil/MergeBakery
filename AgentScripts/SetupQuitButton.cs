// Edit Mode: 타이틀 화면에 "게임 종료" 버튼을 만들고 TitleView.quitButton에 연결한 뒤 씬을 저장한다.
// 시작 버튼을 복제해 보조 버튼(ui_button_secondary) 모양으로 만들고, 힌트 글자 아래에 둔다. 다시 실행하면 지우고 새로 만든다.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";
Sprite S(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/UI/{n}.png");
var canvas = GameObject.Find("HUD").transform;
var title = canvas.Find("Title");
var view = canvas.GetComponentInChildren<TitleView>(true);
var old = title.Find("QuitButton");
if (old != null) Object.DestroyImmediate(old.gameObject);
var start = (RectTransform)title.Find("StartButton");
var hint = (RectTransform)title.Find("Hint");
var rt = (RectTransform)Object.Instantiate(start.gameObject, title, false).transform;
rt.name = "QuitButton";
var btn = rt.GetComponent<Button>();
btn.onClick = new Button.ButtonClickedEvent();
var img = rt.GetComponent<Image>();
img.sprite = S("ui_button_secondary"); img.type = Image.Type.Sliced; img.color = Color.white;
btn.spriteState = new SpriteState
{
    highlightedSprite = S("ui_button_secondary_highlighted"),
    pressedSprite = S("ui_button_secondary_pressed"),
    disabledSprite = S("ui_button_disabled"),
};
var label = rt.Find("Label").GetComponent<TMP_Text>();
label.text = "게임 종료"; label.fontSize = 48; label.color = new Color32(0x3B, 0x30, 0x30, 255);
var size = new Vector2(380f, 100f);
rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
rt.sizeDelta = size;
rt.anchoredPosition = new Vector2(0f, hint.anchoredPosition.y - hint.sizeDelta.y / 2f - 40f - size.y / 2f);
var so = new SerializedObject(view);
so.FindProperty("quitButton").objectReferenceValue = btn;
so.ApplyModifiedProperties();
EditorSceneManager.MarkSceneDirty(title.gameObject.scene);
EditorSceneManager.SaveScene(title.gameObject.scene);
return $"quit at {rt.anchoredPosition} size {size}";

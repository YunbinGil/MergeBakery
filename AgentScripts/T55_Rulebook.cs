// Play Mode (#55): 룰지 완료 조건 확인.
// - 모드 선택 화면 오른쪽 위 물음표 버튼 → 룰지가 1장부터 열린다, 열린 동안 뒤의 모드 버튼은 눌리지 않는다
// - 첫 장에서 이전, 마지막 장에서 다음 버튼은 누를 수 없다, 장 번호 "n / N"
// - 어느 장에서든 X로 바로 닫힌다, 다시 열면 1장
// - 1장은 클래식, 2장부터 영업 모드 설명이고 장마다 항목과 캡처 그림이 있다
// - 모드를 시작하면(Ready가 아니게 되면) 닫힌다
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
EditorApplication.isPaused = false;
var game = Object.FindFirstObjectByType<GameManager>();
var view = Object.FindFirstObjectByType<RulebookView>();
async System.Threading.Tasks.Task Secs(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }
var fails = new List<string>();
void Check(bool ok, string what) { if (!ok) fails.Add(what); }
var so = new SerializedObject(view);
var openButton = (Button)so.FindProperty("openButton").objectReferenceValue;
var closeButton = (Button)so.FindProperty("closeButton").objectReferenceValue;
var prevButton = (Button)so.FindProperty("prevButton").objectReferenceValue;
var nextButton = (Button)so.FindProperty("nextButton").objectReferenceValue;
var pageText = (TMP_Text)so.FindProperty("pageText").objectReferenceValue;
var titleText = (TMP_Text)so.FindProperty("titleText").objectReferenceValue;
var content = (RulebookContent)so.FindProperty("content").objectReferenceValue;

if (game.State != GameManager.GameState.Ready) { game.ShowModeSelect(); await Secs(0.3f); }
view.Close();
await Secs(0.1f);

// 물음표 버튼: 모드 선택 화면 오른쪽 위에 보인다
var orect = (RectTransform)openButton.transform;
Check(openButton.gameObject.activeInHierarchy, "물음표 버튼이 모드 선택 화면에 보이지 않음");
Check(orect.anchorMin == Vector2.one && orect.anchorMax == Vector2.one, "물음표 버튼이 오른쪽 위 기준이 아님");
Check(!view.IsOpen, "처음에 룰지가 열려 있음");

// 장 구성
Check(content.PageCount >= 2, $"장 수 {content.PageCount}");
Check(content.GetPage(0).title.Contains("클래식"), "1장이 클래식이 아님");
for (int p = 1; p < content.PageCount; p++) Check(content.GetPage(p).title.Contains("영업"), $"{p + 1}장이 영업이 아님");
for (int p = 0; p < content.PageCount; p++)
{
    var page = content.GetPage(p);
    int pictures = 0;
    foreach (var item in page.items) if (item.picture != null) pictures++;
    Check(page.items.Length > 0 && pictures > 0, $"{p + 1}장에 항목·캡처 그림 없음");
}

// 열기 → 1장
openButton.onClick.Invoke();
await Secs(0.1f);
Check(view.IsOpen, "물음표 버튼으로 열리지 않음");
Check(view.Page == 0, $"처음 장 {view.Page + 1}");
Check(pageText.text == $"1 / {content.PageCount}", $"장 번호 '{pageText.text}'");
Check(titleText.text == content.GetPage(0).title, $"제목 '{titleText.text}'");
Check(!prevButton.interactable, "첫 장에서 이전 버튼이 눌림");
Check(nextButton.interactable, "첫 장에서 다음 버튼이 안 눌림");

// 열린 동안 모드 버튼을 가린다: 모드 버튼 자리 클릭이 룰지에 먼저 닿는다
var modeSelect = GameObject.Find("HUD").transform.Find("ModeSelect");
var classicBtn = modeSelect.Find("ClassicRuleSetButton");
var rulebook = modeSelect.Find("Rulebook");
var hits = new List<RaycastResult>();
var cam = classicBtn.GetComponentInParent<Canvas>().worldCamera;
var screen = RectTransformUtility.WorldToScreenPoint(cam, classicBtn.position);
EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screen }, hits);
Check(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(rulebook),
    $"모드 버튼 자리 첫 클릭 대상: {(hits.Count > 0 ? hits[0].gameObject.name : "없음")}");

// 다음으로 끝까지
for (int i = 1; i < content.PageCount; i++) nextButton.onClick.Invoke();
await Secs(0.1f);
Check(view.Page == content.PageCount - 1, $"마지막 장 {view.Page + 1}");
Check(pageText.text == $"{content.PageCount} / {content.PageCount}", $"마지막 장 번호 '{pageText.text}'");
Check(!nextButton.interactable, "마지막 장에서 다음 버튼이 눌림");
Check(prevButton.interactable, "마지막 장에서 이전 버튼이 안 눌림");
nextButton.onClick.Invoke(); // 눌려도 넘어가지 않음
Check(view.Page == content.PageCount - 1, "마지막 장에서 더 넘어감");

// 가운데 장에서 X
prevButton.onClick.Invoke();
await Secs(0.1f);
Check(pageText.text == $"{content.PageCount - 1} / {content.PageCount}", $"이전 뒤 장 번호 '{pageText.text}'");
closeButton.onClick.Invoke();
await Secs(0.1f);
Check(!view.IsOpen, "X로 닫히지 않음");

// 다시 열면 1장
openButton.onClick.Invoke();
await Secs(0.1f);
Check(view.IsOpen && view.Page == 0, $"다시 열 때 장 {view.Page + 1}");

// 모드를 시작하면 닫힌다
var classic = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ClassicRuleSet.asset");
game.StartGame(classic);
await Secs(0.2f);
Check(!view.IsOpen, "모드 시작 뒤에도 열려 있음");
Check(!openButton.gameObject.activeInHierarchy, "플레이 중에 물음표 버튼이 보임");
game.ShowModeSelect();
await Secs(0.2f);
Check(!view.IsOpen, "모드 선택으로 돌아왔을 때 저절로 열림");
Check(openButton.gameObject.activeInHierarchy, "모드 선택으로 돌아왔을 때 물음표 버튼 없음");

return fails.Count == 0 ? $"PASS ({content.PageCount}장)" : "FAIL: " + string.Join(" / ", fails);

// Play Mode (#94): 룰지 인덱스 탭 확인.
// - 탭 4개(클래식·영업모드·오븐·쥐)가 보이고, 각 탭을 누르면 그 탭의 첫 장으로 간다
// - 지금 장이 속한 탭만 바깥으로 더 나와 있다 (다음·이전으로 넘어가도 따라 바뀐다)
// - 모든 장에서 항목이 항목 영역 안에 들어가고 (글줄 상자 여백 8단위까지는 눈에 안 띄어 허용), 탭 글자가 탭 몸통 안에 들어간다
// - 장이 속한 탭의 색으로 제목 리본·차양 그림과 제목 글자색이 바뀌고, 제목에 "위기 이벤트"·"액티브 스킬"이 없다
// - 영업 모드 플레이 중에 열면 영업모드 탭의 첫 장, 클래식은 클래식 탭
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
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
var content = (RulebookContent)so.FindProperty("content").objectReferenceValue;
var area = (RectTransform)so.FindProperty("itemArea").objectReferenceValue;
var tabArr = so.FindProperty("tabSlots");
var slotArr = so.FindProperty("slots");
var openButton = (Button)so.FindProperty("openButton").objectReferenceValue;
var nextButton = (Button)so.FindProperty("nextButton").objectReferenceValue;
for (int q = 0; q < content.PageCount; q++) { var tt2 = content.GetPage(q).title; Check(!tt2.Contains("위기 이벤트") && !tt2.Contains("액티브 스킬"), $"{q + 1}장 제목 '{tt2}'"); }
var offset = so.FindProperty("activeTabOffset").floatValue;

Check(content.TabCount == 4 && tabArr.arraySize == 4, $"탭 수 {content.TabCount}/{tabArr.arraySize}");
if (game.State != GameManager.GameState.Ready) { game.ShowModeSelect(); await Secs(0.3f); }
view.Close();
openButton.onClick.Invoke();
await Secs(0.2f);

RectTransform TabRect(int i) => (RectTransform)tabArr.GetArrayElementAtIndex(i).FindPropertyRelative("rect").objectReferenceValue;
Button TabButton(int i) => (Button)tabArr.GetArrayElementAtIndex(i).FindPropertyRelative("button").objectReferenceValue;
TMP_Text TabLabel(int i) => (TMP_Text)tabArr.GetArrayElementAtIndex(i).FindPropertyRelative("label").objectReferenceValue;

float restX = TabRect(0).anchoredPosition.x - (content.TabOfPage(0) == 0 ? offset : 0f);
void CheckActive(string when)
{
    int active = content.TabOfPage(view.Page);
    for (int i = 0; i < content.TabCount; i++)
    {
        float expect = restX + (i == active ? offset : 0f);
        Check(Mathf.Abs(TabRect(i).anchoredPosition.x - expect) < 0.01f, $"{when}: 탭{i + 1} 위치 {TabRect(i).anchoredPosition.x} (기대 {expect})");
        if (i == active)
        {
            var rb = (Image)so.FindProperty("ribbonImage").objectReferenceValue;
            var aw = (Image)so.FindProperty("awningImage").objectReferenceValue;
            var ts = tabArr.GetArrayElementAtIndex(i);
            Check(rb.sprite == ts.FindPropertyRelative("ribbonSprite").objectReferenceValue, $"{when}: 제목 리본이 탭{i + 1} 색이 아님");
            Check(aw.sprite == ts.FindPropertyRelative("awningSprite").objectReferenceValue, $"{when}: 차양이 탭{i + 1} 색이 아님");
            var tt = (TMP_Text)so.FindProperty("titleText").objectReferenceValue;
            Check(tt.color == TabLabel(i).color, $"{when}: 제목 글자색이 탭{i + 1} 글자색이 아님");
        }
        Check(TabLabel(i).text == content.GetTab(i).label, $"{when}: 탭{i + 1} 글자 '{TabLabel(i).text}'");
    }
}
CheckActive("열자마자");

// 탭을 누르면 첫 장으로
for (int i = 0; i < content.TabCount; i++)
{
    TabButton(i).onClick.Invoke();
    await Secs(0.05f);
    Check(view.Page == content.GetTab(i).firstPage, $"탭{i + 1} → {view.Page + 1}장 (기대 {content.GetTab(i).firstPage + 1})");
    CheckActive($"탭{i + 1} 누른 뒤");
}
// 다음으로 넘기면 탭이 따라 바뀐다
TabButton(0).onClick.Invoke();
for (int p = 1; p < content.PageCount; p++)
{
    nextButton.onClick.Invoke();
    await Secs(0.02f);
    CheckActive($"{p + 1}장");
}

// 모든 장: 항목이 영역 안, 탭 글자가 탭 안
for (int p = 0; p < content.PageCount; p++)
{
    view.Close(); openButton.onClick.Invoke();
    for (int k = 0; k < p; k++) nextButton.onClick.Invoke();
    await Secs(0.02f);
    var a = area.rect;
    int n = content.GetPage(p).items.Length;
    for (int i = 0; i < n; i++)
    {
        var r = (RectTransform)slotArr.GetArrayElementAtIndex(i).FindPropertyRelative("root").objectReferenceValue;
        var head = (TMP_Text)slotArr.GetArrayElementAtIndex(i).FindPropertyRelative("headline").objectReferenceValue;
        var body = (TMP_Text)slotArr.GetArrayElementAtIndex(i).FindPropertyRelative("body").objectReferenceValue;
        var frame = (RectTransform)slotArr.GetArrayElementAtIndex(i).FindPropertyRelative("frame").objectReferenceValue;
        float bottom = float.MaxValue;
        var corners = new Vector3[4];
        void Take(RectTransform rt) { rt.GetWorldCorners(corners); bottom = Mathf.Min(bottom, area.InverseTransformPoint(corners[0]).y); }
        Take(head.rectTransform);
        if (body.gameObject.activeSelf) Take(body.rectTransform);
        if (frame.gameObject.activeSelf) Take(frame);
        Check(bottom >= a.yMin - 8f, $"{p + 1}장 항목{i + 1}이 영역 아래로 {a.yMin - bottom:0}만큼 넘침");
    }
}
for (int i = 0; i < content.TabCount; i++)
{
    var l = TabLabel(i);
    float w = l.GetPreferredValues(content.GetTab(i).label).x, avail = l.rectTransform.rect.width;
    Check(w <= avail + 0.5f, $"탭{i + 1} 글자 너비 {w} > 몸통 {avail}");
}

// 플레이 중 열기: 클래식 → 클래식 탭, 영업 → 영업모드 탭
view.Close();
var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");
game.StartGame(shop);
await Secs(0.5f);
view.Open();
await Secs(0.2f);
Check(content.TabOfPage(view.Page) == 1, $"영업 중에 열면 영업모드 탭이어야 함 (장 {view.Page + 1})");
view.Close();
await Secs(0.2f);
return fails.Count == 0 ? "OK: 탭 확인 통과" : "FAIL:\n" + string.Join("\n", fails);

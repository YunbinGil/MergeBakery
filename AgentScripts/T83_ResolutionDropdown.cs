// Play Mode (#83): 설정 창 해상도 드롭다운.
// 목록에 세로 해상도가 없고 모니터를 넘는 항목이 없다, 고르면 PlayerPrefs에 저장되고 DisplayMode.WindowSize가 바뀐다,
// 전체화면일 때는 드롭다운이 꺼지고 전체화면 크기는 1920×1080, 펼친 목록이 화면 안에 들어온다.
// 테스트가 끝나면 화면 모드·해상도를 원래 값으로 되돌린다.
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
if (!EditorApplication.isPlaying) return "Play Mode에서만 실행";
var log = new System.Text.StringBuilder();
int fails = 0;
void Check(bool ok, string what) { if (!ok) fails++; log.Append(ok ? "OK " : "FAIL ").Append(what).Append("; "); }
async System.Threading.Tasks.Task Real(float s) { float t = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= t, 60000); }

var view = Object.FindFirstObjectByType<SettingsView>();
var dd = (TMP_Dropdown)typeof(SettingsView).GetField("resolutionDropdown", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(view);
var savedFull = PlayerPrefs.GetInt("display.fullscreen", 1);
var savedRes = PlayerPrefs.GetInt("display.resolution", -1);
view.Open();
await Real(0.2f);
Check(view.IsOpen, "설정 창 열림");
Check(dd != null, "드롭다운 연결");

var list = DisplayMode.AvailableResolutions();
Check(list.Count >= 1, $"목록 {list.Count}개");
Check(dd.options.Count == list.Count, "드롭다운 항목 수 = 사용 가능 해상도 수");
bool portrait = false, tooBig = false;
foreach (var r in list) { if (r.y > r.x) portrait = true; if (r.x > Display.main.systemWidth || r.y > Display.main.systemHeight) tooBig = true; }
Check(!portrait, "세로 해상도 없음");
Check(!tooBig, "모니터보다 큰 해상도 없음");
Check(DisplayMode.FullScreenSize == new Vector2Int(1920, 1080), "전체화면 1920×1080 고정");

// 창모드: 드롭다운 켜짐, 고르면 저장
DisplayMode.SetFullScreen(false);
view.Close(); view.Open();
await Real(0.1f);
Check(dd.interactable, "창모드에서 드롭다운 켜짐");
int pick = list.Count - 1;
dd.value = pick;
await Real(0.1f);
Check(DisplayMode.WindowSize == list[pick], $"고른 해상도 적용 {list[pick]}");
Check(PlayerPrefs.GetInt("display.resolution", -1) == System.Array.IndexOf(DisplayMode.Resolutions, list[pick]), "PlayerPrefs 저장");
view.Close(); view.Open();
await Real(0.1f);
Check(list[dd.value] == list[pick], "다시 열어도 선택 유지");

// 펼친 목록이 화면 안
dd.Show();
await Real(0.2f);
var listGo = GameObject.Find("Dropdown List");
Check(listGo != null, "목록 펼침");
if (listGo != null)
{
    var corners = new Vector3[4];
    ((RectTransform)listGo.transform).GetWorldCorners(corners);
    var canvas = dd.GetComponentInParent<Canvas>().rootCanvas;
    var cr = (RectTransform)canvas.transform;
    var cc = new Vector3[4]; cr.GetWorldCorners(cc);
    bool inside = true;
    foreach (var c in corners) if (c.x < cc[0].x - 0.01f || c.x > cc[2].x + 0.01f || c.y < cc[0].y - 0.01f || c.y > cc[2].y + 0.01f) inside = false;
    Check(inside, "펼친 목록이 캔버스 안");
}
dd.Hide();

// 전체화면: 드롭다운 꺼짐
DisplayMode.SetFullScreen(true);
view.Close(); view.Open();
await Real(0.1f);
Check(!dd.interactable, "전체화면에서 드롭다운 꺼짐");
DisplayMode.SetFullScreen(false);
view.Close(); view.Open();
await Real(0.1f);
Check(dd.interactable, "창모드로 돌아오면 다시 켜짐");
view.Close();

// 되돌리기
PlayerPrefs.SetInt("display.fullscreen", savedFull);
if (savedRes >= 0) PlayerPrefs.SetInt("display.resolution", savedRes); else PlayerPrefs.DeleteKey("display.resolution");
PlayerPrefs.Save();
return (fails == 0 ? "PASS " : $"FAIL({fails}) ") + log;

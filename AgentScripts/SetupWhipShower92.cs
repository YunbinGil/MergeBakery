// Edit Mode (#92): 휘핑 소나기(보상 이벤트, 영업 전용)를 씬에 연결한다. 다시 실행하면 지우고 다시 만든다 (같은 결과). Assets/Scenes/Game.unity를 저장한다.
// 실행: unity command script eval --project-path . --file AgentScripts/SetupWhipShower92.cs --result-only
// - ShopRuleSet의 whipShower 켜기 (클래식은 꺼 둠). 수치(6건·4개·5초)는 RuleSet 기본값
// - 게이지 그림 3장(ui_shower_back/fill/glow, 25×25 도트 원)을 Assets/Sprites/UI에 만든다
// - 주문 목록 리본 왼쪽 옆 HUD 게이지(Panel/WhipShowerGauge: Glow·Back·Fill 고리·Icon 휘핑크림) → WhipShower
// - WhipShower (월드 빈 오브젝트): game·announcer·게이지 연결
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";
AssetDatabase.Refresh();

const string scenePath = "Assets/Scenes/Game.unity";
var scene = EditorSceneManager.GetActiveScene();
if (scene.path != scenePath) scene = EditorSceneManager.OpenScene(scenePath);
var log = new System.Text.StringBuilder();

// ── 규칙 세트 ──
var classic = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ClassicRuleSet.asset");
var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");
if (classic == null || shop == null) return "규칙 세트 없음";
foreach (var (rules, on) in new[] { (classic, false), (shop, true) })
{
    var rso = new SerializedObject(rules);
    rso.FindProperty("whipShower").boolValue = on;
    rso.ApplyModifiedPropertiesWithoutUndo();
    EditorUtility.SetDirty(rules);
}
log.Append("규칙 ");

// ── 그림 (원 도트: 17×17) ──
Color32 dark = new Color32(0x3B, 0x30, 0x30, 0xFF), board = new Color32(0xE2, 0xD8, 0xC8, 0xFF);
Sprite MakeDisc(string file, System.Func<float, Color32> colorByRadius)
{
    string path = $"Assets/Sprites/UI/{file}.png";
    const int n = 25;
    var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
    for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float d = Mathf.Sqrt((x - 12f) * (x - 12f) + (y - 12f) * (y - 12f));
            tex.SetPixel(x, y, colorByRadius(d));
        }
    System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
    Object.DestroyImmediate(tex);
    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
    var imp = (TextureImporter)AssetImporter.GetAtPath(path);
    imp.textureType = TextureImporterType.Sprite;
    imp.spriteImportMode = SpriteImportMode.Single;
    imp.spritePixelsPerUnit = 25f;
    imp.filterMode = FilterMode.Point;
    imp.textureCompression = TextureImporterCompression.Uncompressed;
    imp.mipmapEnabled = false;
    imp.SaveAndReimport();
    return AssetDatabase.LoadAssetAtPath<Sprite>(path);
}
var clear = new Color32(0, 0, 0, 0);
var backSprite = MakeDisc("ui_shower_back", d => d <= 11.6f ? (d > 10.6f ? dark : board) : clear);
var fillSprite = MakeDisc("ui_shower_fill", d => d <= 10.6f && d > 7.6f ? new Color32(255, 255, 255, 255) : clear);
var glowSprite = MakeDisc("ui_shower_glow", d => d <= 12.6f ? new Color32(0xFF, 0xF3, 0xB0, 0xC0) : clear);
log.Append("그림 ");

// ── 게이지 ──
var view = Object.FindFirstObjectByType<OrderCardsView>(FindObjectsInactive.Include);
var panel = (RectTransform)new SerializedObject(view).FindProperty("panel").objectReferenceValue;
var ribbon = (RectTransform)panel.Find("OrderListRibbon");
if (ribbon == null) return "주문 목록 리본 없음";
var oldGauge = panel.Find("WhipShowerGauge");
if (oldGauge != null) Object.DestroyImmediate(oldGauge.gameObject);

RectTransform MakeImage(string name, Transform parent, Sprite sprite, float size)
{
    var go = new GameObject(name, typeof(RectTransform), typeof(Image));
    var r = (RectTransform)go.transform;
    r.SetParent(parent, false);
    r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
    r.anchoredPosition = Vector2.zero;
    r.sizeDelta = new Vector2(size, size);
    var img = go.GetComponent<Image>();
    img.sprite = sprite;
    img.raycastTarget = false;
    return r;
}
var gaugeRect = new GameObject("WhipShowerGauge", typeof(RectTransform), typeof(LayoutElement));
var gauge = (RectTransform)gaugeRect.transform;
gauge.SetParent(panel, false);
gaugeRect.GetComponent<LayoutElement>().ignoreLayout = true;
gauge.anchorMin = gauge.anchorMax = new Vector2(0.5f, 1f);
gauge.pivot = new Vector2(0.5f, 0.5f);
float size = 25f * 4f;                                   // 도트 하나 = 4단위
// 리본 왼쪽 옆 (오른쪽은 판 틀과 겹친다), 리본 띠 높이의 가운데
float x = -(ribbon.sizeDelta.x * 0.5f + 8f + size * 0.5f);
float y = ribbon.anchoredPosition.y - ribbon.sizeDelta.y * 0.45f;
gauge.anchoredPosition = new Vector2(x, y);
gauge.sizeDelta = new Vector2(size, size);
MakeImage("Glow", gauge, glowSprite, size).GetComponent<Image>().enabled = false;
MakeImage("Back", gauge, backSprite, size);
var fillRect = MakeImage("Fill", gauge, fillSprite, size);
var fill = fillRect.GetComponent<Image>();
fill.type = Image.Type.Filled;
fill.fillMethod = Image.FillMethod.Radial360;
fill.fillOrigin = (int)Image.Origin360.Top;
fill.fillClockwise = true;
fill.fillAmount = 0f;
fill.color = new Color(0.94f, 0.70f, 0.23f, 1f);
// 가운데 휘핑크림 그림 (조각 그림, 도트 하나 = 3단위, 안쪽 원 안에 들어감)
var whipSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/PiecesLowRes/whippedCream.png");
var icon = MakeImage("Icon", gauge, whipSprite, size);
icon.sizeDelta = whipSprite.rect.size * 3f;
icon.GetComponent<Image>().preserveAspect = true;
log.Append($"아이콘={icon.sizeDelta} ");
gaugeRect.SetActive(false);
log.Append("게이지 ");

// ── 이벤트 ──
var old = GameObject.Find("WhipShower");
if (old != null) Object.DestroyImmediate(old);
var game = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
var announcer = Object.FindFirstObjectByType<EventAnnouncer>(FindObjectsInactive.Include);
if (game == null || announcer == null) return "연결할 오브젝트 없음";
var go = new GameObject("WhipShower");
var ev = go.AddComponent<WhipShower>();
var eso = new SerializedObject(ev);
eso.FindProperty("game").objectReferenceValue = game;
eso.FindProperty("announcer").objectReferenceValue = announcer;
eso.FindProperty("gaugeRoot").objectReferenceValue = gaugeRect;
eso.FindProperty("gaugeFill").objectReferenceValue = fill;
eso.FindProperty("gaugeGlow").objectReferenceValue = gauge.Find("Glow").GetComponent<Image>();
eso.ApplyModifiedPropertiesWithoutUndo();
log.Append("이벤트 연결 ");

// 화면 안에 있는지 (캔버스 기준) 알려 준다
var canvas = panel.GetComponentInParent<Canvas>().rootCanvas;
var corners = new Vector3[4];
gauge.GetWorldCorners(corners);
var cr = (RectTransform)canvas.transform;
var cc = new Vector3[4];
cr.GetWorldCorners(cc);
bool inside = corners[0].x >= cc[0].x && corners[2].x <= cc[2].x && corners[0].y >= cc[0].y && corners[2].y <= cc[2].y;
log.Append($"화면 안={inside} gauge=({x},{y})");

EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
AssetDatabase.SaveAssets();
return log.ToString();

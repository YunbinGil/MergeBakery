// Edit Mode (#94): 룰지 창 오른쪽에 인덱스 탭(클래식·영업모드·오븐·쥐)을 만들어 RulebookView에 연결하고 씬을 저장한다. 다시 실행하면 지우고 새로 만든다.
// 먼저: python Tools/make_ui_sprites.py (ui_tab_*.png), SetupRulebookEvents94.cs (탭 이름·첫 장은 Rulebook.asset의 tabs).
// 탭은 창 오른쪽 위 기준으로 놓는다: 왼쪽 일부는 종이 가장자리 안쪽에 얹히고 나머지가 밖으로 나온다. 지금 장의 탭은 RulebookView가 더 내민다.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
if (EditorApplication.isPlaying) return "Edit Mode에서만 실행";

Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
var names = new[] { "ui_tab_classic", "ui_tab_shop", "ui_tab_oven", "ui_tab_mouse" };
// 글자색: 밝은 바탕(금색·판 벽색)엔 진한 글자, 어두운 바탕(민트·빨강)엔 흰 글자
var labelColors = new[] { Hex("#3B3030"), Color.white, Color.white, Hex("#3B3030") };
var sprites = new Sprite[names.Length];
var ribbons = new Sprite[names.Length];
var awnings = new Sprite[names.Length];
Sprite Import(string path, Vector4 border)
{
    AssetDatabase.ImportAsset(path);
    var ti = (TextureImporter)AssetImporter.GetAtPath(path);
    if (ti == null) return null;
    ti.textureType = TextureImporterType.Sprite;
    ti.spriteImportMode = SpriteImportMode.Single;
    ti.spritePixelsPerUnit = 25;
    ti.spriteBorder = border;
    ti.filterMode = FilterMode.Point;
    ti.textureCompression = TextureImporterCompression.Uncompressed;
    ti.mipmapEnabled = false;
    ti.alphaIsTransparency = true;
    ti.wrapMode = TextureWrapMode.Clamp;
    ti.SaveAndReimport();
    return AssetDatabase.LoadAssetAtPath<Sprite>(path);
}
for (int i = 0; i < names.Length; i++)
{
    string path = $"Assets/Sprites/UI/{names[i]}.png";
    AssetDatabase.ImportAsset(path);
    var ti = (TextureImporter)AssetImporter.GetAtPath(path);
    if (ti == null) return $"{path} 없음: python Tools/make_ui_sprites.py 먼저";
    ti.textureType = TextureImporterType.Sprite;
    ti.spriteImportMode = SpriteImportMode.Single;
    ti.spritePixelsPerUnit = 25;
    ti.filterMode = FilterMode.Point;
    ti.textureCompression = TextureImporterCompression.Uncompressed;
    ti.mipmapEnabled = false;
    ti.alphaIsTransparency = true;
    ti.wrapMode = TextureWrapMode.Clamp;
    ti.SaveAndReimport();
    sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
    string key = names[i].Substring("ui_tab_".Length);
    ribbons[i] = Import($"Assets/Sprites/UI/ui_ribbon_title_{key}.png", new Vector4(18, 0, 18, 0));
    awnings[i] = Import($"Assets/Sprites/UI/ui_awning_{key}.png", Vector4.zero);
    if (ribbons[i] == null || awnings[i] == null) return $"{key} 리본·차양 그림 없음: python Tools/make_ui_sprites.py 먼저";
}

var canvas = GameObject.Find("HUD").transform;
var view = canvas.GetComponent<RulebookView>();
var modeSelect = canvas.Find("ModeSelect");
var window = modeSelect != null ? modeSelect.Find("Rulebook/Window") : null;
window ??= canvas.Find("Rulebook/Window");
if (view == null || window == null) return "HUD의 RulebookView 또는 Rulebook/Window 없음";
var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Ramche SDF.asset");

var old = window.Find("Tabs");
if (old != null) Object.DestroyImmediate(old.gameObject);

var tabsRt = new GameObject("Tabs", typeof(RectTransform)).GetComponent<RectTransform>();
tabsRt.gameObject.layer = window.gameObject.layer;
tabsRt.SetParent(window, false);
tabsRt.anchorMin = Vector2.zero; tabsRt.anchorMax = Vector2.one; tabsRt.offsetMin = tabsRt.offsetMax = Vector2.zero;
// 항목·표시 층 위, 차양·제목 리본·X·아래 버튼 아래
tabsRt.SetSiblingIndex(window.Find("Marks").GetSiblingIndex() + 1);

const float Dot = 4f;
const float TabW = 44 * Dot, TabH = 14 * Dot;
const float Inside = 52f;          // 종이 안쪽으로 얹히는 길이
const float Top = 220f, Step = TabH + 24f;
var slots = new Button[names.Length];
var rects = new RectTransform[names.Length];
var labels = new TMP_Text[names.Length];
for (int i = 0; i < names.Length; i++)
{
    var go = new GameObject($"Tab{i + 1}", typeof(RectTransform), typeof(Image), typeof(Button));
    go.layer = tabsRt.gameObject.layer;
    var rt = go.GetComponent<RectTransform>();
    rt.SetParent(tabsRt, false);
    rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
    rt.pivot = new Vector2(0f, 1f);
    rt.sizeDelta = new Vector2(TabW, TabH);
    rt.anchoredPosition = new Vector2(-Inside, -(Top + i * Step));
    var img = go.GetComponent<Image>();
    img.sprite = sprites[i]; img.type = Image.Type.Simple; img.raycastTarget = true;
    var b = go.GetComponent<Button>();
    b.transition = Selectable.Transition.ColorTint;
    b.targetGraphic = img;
    b.colors = new ColorBlock
    {
        normalColor = Color.white, highlightedColor = new Color(1f, 1f, 1f, 1f) * 1.0f, pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f),
        selectedColor = Color.white, disabledColor = Color.white, colorMultiplier = 1f, fadeDuration = 0.05f,
    };
    b.navigation = new Navigation { mode = Navigation.Mode.None };

    var lbl = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
    lbl.layer = go.layer;
    var lrt = lbl.GetComponent<RectTransform>();
    lrt.SetParent(rt, false);
    // 글자는 V 홈(오른쪽 5도트)을 피한 몸통 가운데, 위 밝은 줄·아래 턱 때문에 2도트 위로
    lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
    lrt.offsetMin = new Vector2(Dot * 2f, Dot * 2f + Dot); lrt.offsetMax = new Vector2(-Dot * 7f, -Dot);
    var t = lbl.GetComponent<TextMeshProUGUI>();
    t.font = font; t.fontSize = 36; t.color = labelColors[i]; t.alignment = TextAlignmentOptions.Center;
    t.fontStyle = FontStyles.Bold; t.text = "탭"; t.textWrappingMode = TextWrappingModes.NoWrap;
    t.overflowMode = TextOverflowModes.Overflow; t.raycastTarget = false;
    slots[i] = b; rects[i] = rt; labels[i] = t;
}

var so = new SerializedObject(view);
var arr = so.FindProperty("tabSlots");
arr.arraySize = names.Length;
for (int i = 0; i < names.Length; i++)
{
    var e = arr.GetArrayElementAtIndex(i);
    e.FindPropertyRelative("button").objectReferenceValue = slots[i];
    e.FindPropertyRelative("rect").objectReferenceValue = rects[i];
    e.FindPropertyRelative("label").objectReferenceValue = labels[i];
    e.FindPropertyRelative("ribbonSprite").objectReferenceValue = ribbons[i];
    e.FindPropertyRelative("awningSprite").objectReferenceValue = awnings[i];
}
so.FindProperty("ribbonImage").objectReferenceValue = window.Find("TitleRibbon").GetComponent<Image>();
so.FindProperty("awningImage").objectReferenceValue = window.Find("Awning").GetComponent<Image>();
so.ApplyModifiedPropertiesWithoutUndo();

var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
EditorSceneManager.MarkSceneDirty(scene);
bool saved = EditorSceneManager.SaveScene(scene);
return $"tabs={names.Length} saved={saved}";

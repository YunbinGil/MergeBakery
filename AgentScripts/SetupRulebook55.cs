// Edit Mode (#55): 모드 선택 화면의 룰지(게임 설명서)를 만들고 씬을 저장한다. 다시 실행하면 지우고 새로 만든다.
// - 룰지 그림(Assets/Sprites/Rulebook/*.png) 임포트 설정: Point 필터, 무압축, Pixels Per Unit 100
// - 장·항목 문구와 그림 위 동그라미 자리 → Assets/Settings/Rulebook.asset (RulebookContent)
// - HUD/ModeSelect 오른쪽 위 원형 물음표 버튼(RulebookButton)과 룰지 창(Rulebook: 어두운 막, 차양, 제목 리본, X, 항목 4칸,
//   동그라미·화살표 층, 이전·다음 화살표, 장 번호)을 만들고 HUD 캔버스의 RulebookView에 연결한다.
// #72: 창은 SetupHelp72.cs가 HUD 바로 아래로 옮긴다. 이 스크립트를 다시 실행했다면 SetupHelp72.cs도 다시 실행한다.
// #64: 영업 모드 4장에 매장 문 닫기(영업 종료) 항목 추가 (캡처는 AgentScripts/Shot64_CloseShop.cs).
// 먼저: python Tools/make_ui_sprites.py → SetupUiSprites.cs, python Tools/make_rulebook_captures.py <캡처 폴더>.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
if (EditorApplication.isPlaying) return "Edit Mode에서만 실행";

Color Hex(string h, float a = 1f) { ColorUtility.TryParseHtmlString(h, out var c); c.a = a; return c; }
var TEXT = Hex("#3B3030"); var DANGER = Hex("#C8553D");
var log = new System.Text.StringBuilder();

// ── 룰지 그림 임포트 설정
// 화면 좌표 상자: Tools/make_rulebook_captures.py의 CROPS 표와 같아야 한다 (그림 위 동그라미 자리를 화면 좌표로 적기 위해).
var crops = new Dictionary<string, RectInt>
{
    ["rule_classic_drop"] = new RectInt(1140, 80, 420, 260),
    ["rule_classic_merge"] = new RectInt(652, 880, 340, 120),
    ["rule_classic_dough"] = new RectInt(1112, 888, 128, 112),
    ["rule_deadline"] = new RectInt(632, 172, 660, 168),
    ["rule_shop_score"] = new RectInt(20, 20, 288, 144),
    ["rule_shop_hearts"] = new RectInt(848, 8, 224, 76),
    ["rule_shop_card"] = new RectInt(160, 284, 420, 220),
    ["rule_shop_whip"] = new RectInt(928, 900, 100, 96),
    ["rule_shop_cake"] = new RectInt(660, 760, 200, 232),
    ["rule_shop_delivery"] = new RectInt(1600, 116, 300, 276),
    ["rule_selling_card"] = new RectInt(160, 284, 420, 220),
    ["rule_selling_board"] = new RectInt(648, 600, 624, 396),
    ["rule_shop_close"] = new RectInt(1320, 900, 440, 152),
};
var pics = new Dictionary<string, Sprite>();
foreach (var name in crops.Keys)
{
    string path = $"Assets/Sprites/Rulebook/{name}.png";
    AssetDatabase.ImportAsset(path);
    var ti = (TextureImporter)AssetImporter.GetAtPath(path);
    if (ti == null) return $"{path} 없음: python Tools/make_rulebook_captures.py 먼저";
    ti.textureType = TextureImporterType.Sprite;
    ti.spriteImportMode = SpriteImportMode.Single;
    ti.spritePixelsPerUnit = 100;
    ti.filterMode = FilterMode.Point;
    ti.textureCompression = TextureImporterCompression.Uncompressed;
    ti.mipmapEnabled = false;
    ti.alphaIsTransparency = true;
    ti.wrapMode = TextureWrapMode.Clamp;
    ti.SaveAndReimport();
    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
    var size = new Vector2Int(sprite.texture.width, sprite.texture.height);
    if (size != crops[name].size) return $"{name} 크기 {size} ≠ 상자 {crops[name].size}: 두 표를 맞출 것";
    pics[name] = sprite;
}

// 화면 좌표(왼쪽 위 기준 px) 상자 → 그림 안 비율 (왼쪽 아래 0)
Rect M(string pic, float x0, float y0, float x1, float y1)
{
    var c = crops[pic];
    return Rect.MinMaxRect((x0 - c.x) / c.width, 1f - (y1 - c.y) / c.height, (x1 - c.x) / c.width, 1f - (y0 - c.y) / c.height);
}
RulebookContent.Item Item(string headline, string body, string pic = null, float scale = 0f, bool left = false, bool arrow = true, params Rect[] marks)
    => new RulebookContent.Item
    {
        headline = headline, body = body, picture = pic != null ? pics[pic] : null, pictureScale = scale,
        pictureLeft = left, pictureMarks = marks, arrow = arrow && pic != null,
    };

// ── 장·항목 (docs/game-design.md, game-rules.md 기준. 수치보다 규칙 위주)
// 화살표는 동그라미 친 말이 글줄 끝(그림이 오른쪽)이나 처음(그림이 왼쪽)에 있을 때만 그어 글자 위를 가로지르지 않게 한다.
var pages = new[]
{
    new RulebookContent.Page
    {
        title = "클래식 모드",
        items = new[]
        {
            Item("조각을 원하는 자리에 떨어뜨린다.",
                "마우스를 좌우로 움직여 자리를 고르고 클릭하면 떨어진다.\n다음에 나올 조각은 미리 볼 수 있다. 오른쪽 위 <link>다음</link> 칸!\n작은 조각이 훨씬 자주 나온다.",
                "rule_classic_drop", 0.75f, false, true,
                M("rule_classic_drop", 1428, 172, 1516, 260), M("rule_classic_drop", 1196, 108, 1280, 196)),
            Item("같은 조각 둘이 닿으면 한 단계 위 조각이 된다.",
                "<link>마카롱</link> 두 개가 닿으면 쿠키가 되는 식으로 키워 간다.\n스프링클에서 웨딩케이크까지! 합칠 때마다 혈당이 오른다.",
                "rule_classic_merge", 0.75f, true, true,
                M("rule_classic_merge", 656, 900, 848, 996)),
            Item("반죽은 구워져야 무엇이 될지 정해진다.",
                "쿠키·도넛·머핀·파이 중 무엇이 될지는 구워 봐야 안다.\n굽기 전 반죽끼리 닿으면 바로 머핀! 남은 시간은 <link>동그라미</link>로.\n타이머는 드랍시점부터 흘러간다. 반죽은 한 번 나오면 한동안 다시 나오지 않는다.",
                "rule_classic_dough", 1f, false, true,
                M("rule_classic_dough", 1124, 896, 1228, 996)),
            Item("조각이 빨간 선 위에 오래 있으면 게임 끝!",
                "<link>게이지</link>가 다 차기 전에 조각이 선 아래로 내려가게 하자.\n선 위에 걸친 조각이 오래 있을수록 게이지가 찬다.",
                "rule_deadline", 0.5f, true, true,
                M("rule_deadline", 640, 228, 1284, 272)),
        },
    },
    new RulebookContent.Page
    {
        title = "영업 모드 · 가게 운영",
        items = new[]
        {
            Item("주문을 팔고 웨딩케이크를 배달해 매출을 올린다.",
                "머지해도 매출이 오르지만, 판매와 배달로 더 크게 오른다.\n지금까지 번 <link>매출</link>은 왼쪽 위에 쌓인다.",
                "rule_shop_score", 0.75f, false, false,
                M("rule_shop_score", 36, 36, 300, 104)),
            Item("가게 평판은 하트로 보인다.",
                "<link>하트</link> 세 개로 시작한다.\n하트를 모두 잃으면 가게 문을 닫고 영업이 끝난다.",
                "rule_shop_hearts", 1f, true, true,
                M("rule_shop_hearts", 860, 14, 1060, 78)),
            Item("주문 시간이 다 지나면 하트를 하나 잃는다.",
                "시간이 지난 주문은 사라지고 새 주문이 온다.\n다 지나기 전에 판매하자. 남은 시간은 카드 위 <link>시간 막대</link>.",
                "rule_shop_card", 0.75f, false, true,
                M("rule_shop_card", 176, 292, 564, 330)),
            Item("조각이 빨간 선 위에 오래 있어도 하트를 잃는다.",
                "<link>그 조각만</link> 사라지고 게임은 이어진다.\n하트를 잃은 직후에는 잠깐 선 판정을 쉰다.",
                "rule_deadline", 0.5f, true, true,
                M("rule_deadline", 984, 192, 1116, 332)),
        },
    },
    new RulebookContent.Page
    {
        title = "영업 모드 · 주문 판매",
        items = new[]
        {
            Item("주문 카드를 누르면 판매가 시작된다.",
                "판매하는 동안은 <link>시간이 멈추고</link> 조각을 떨어뜨릴 수 없다.",
                "rule_shop_card", 0.5f, false, false,
                M("rule_shop_card", 188, 332, 400, 424)),
            Item("판에서 팔 조각을 고른다.",
                "<link>밝게</link> 보이는 조각이 그 카드가 원하는 조각이다. 품목마다\n하나씩 누르면 카드에 체크가 붙고, 다시 누르면 풀린다.",
                "rule_selling_board", 0.5f, true, true,
                M("rule_selling_board", 680, 608, 852, 764), M("rule_selling_board", 1076, 736, 1204, 860)),
            Item("다 고르면 카드 안의 판매 버튼을 누른다.",
                "<link>판매</link>를 누르면 고른 조각이 손님에게 나가고 매출을 받는다.\n판매한 주문 자리에는 새 주문이 온다.",
                "rule_selling_card", 0.75f, true, true,
                M("rule_selling_card", 440, 424, 566, 492)),
            Item("그만두려면 같은 카드를 다시 누르거나 Esc를 누른다.",
                "고른 조각은 판에 그대로 남는다."),
        },
    },
    new RulebookContent.Page
    {
        title = "영업 모드 · 휘핑크림과 배달",
        items = new[]
        {
            Item("휘핑크림은 처음 닿은 조각과 같은 조각이 된다.",
                "<link>휘핑크림</link>은 처음 닿은 조각으로 바뀌어 바로 합쳐진다. 막힌 판을\n풀 때 쓰자. 벽·바닥이나 웨딩케이크에만 닿으면 그대로다.",
                "rule_shop_whip", 1f, true, true,
                M("rule_shop_whip", 932, 904, 1024, 992)),
            Item("웨딩케이크를 만들면 배달할 수 있다.",
                "판에 <link>웨딩케이크</link>가 생기면 오른쪽 위 배달 버튼이 켜진다.",
                "rule_shop_cake", 0.75f, false, false,
                M("rule_shop_cake", 664, 768, 856, 990)),
            Item("배달 버튼을 누르면 매출을 받는다.",
                "<link>하트</link>가 비어 있으면 하트도 하나 채워 준다.\n케이크를 남겨 두었다가 하트를 잃은 뒤에 배달해도 된다.",
                "rule_shop_delivery", 0.75f, true, true,
                M("rule_shop_delivery", 1748, 318, 1866, 354)),
            Item("영업은 언제든 끝낼 수 있다.",
                "일시정지하면 오른쪽 아래에 <link>매장 문 닫기</link>\n버튼이 보인다. 마감하면 지금 매출 그대로 최고 매출에 남는다.",
                "rule_shop_close", 0.75f, false, true,
                M("rule_shop_close", 1336, 916, 1744, 1036)),
        },
    },
};

const string ContentPath = "Assets/Settings/Rulebook.asset";
var content = AssetDatabase.LoadAssetAtPath<RulebookContent>(ContentPath);
if (content == null)
{
    content = ScriptableObject.CreateInstance<RulebookContent>();
    AssetDatabase.CreateAsset(content, ContentPath);
}
var cso = new SerializedObject(content);
var pagesProp = cso.FindProperty("pages");
pagesProp.arraySize = pages.Length;
for (int p = 0; p < pages.Length; p++)
{
    var pp = pagesProp.GetArrayElementAtIndex(p);
    pp.FindPropertyRelative("title").stringValue = pages[p].title;
    var items = pp.FindPropertyRelative("items");
    items.arraySize = pages[p].items.Length;
    for (int i = 0; i < pages[p].items.Length; i++)
    {
        var it = pages[p].items[i];
        var ip = items.GetArrayElementAtIndex(i);
        ip.FindPropertyRelative("headline").stringValue = it.headline;
        ip.FindPropertyRelative("body").stringValue = it.body;
        ip.FindPropertyRelative("picture").objectReferenceValue = it.picture;
        ip.FindPropertyRelative("pictureScale").floatValue = it.pictureScale;
        ip.FindPropertyRelative("pictureLeft").boolValue = it.pictureLeft;
        ip.FindPropertyRelative("arrow").boolValue = it.arrow;
        var mp = ip.FindPropertyRelative("pictureMarks");
        mp.arraySize = it.pictureMarks.Length;
        for (int m = 0; m < it.pictureMarks.Length; m++) mp.GetArrayElementAtIndex(m).rectValue = it.pictureMarks[m];
    }
}
cso.ApplyModifiedPropertiesWithoutUndo();
EditorUtility.SetDirty(content);
AssetDatabase.SaveAssetIfDirty(content);

// ── UI
Sprite S(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/UI/{name}.png");
foreach (var n in new[] { "ui_awning", "ui_ribbon_title", "ui_button_round", "ui_icon_close", "ui_icon_arrow_left" })
    if (S(n) == null) return $"{n} 없음: make_ui_sprites.py → SetupUiSprites.cs 먼저";
var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Ramche SDF.asset");
var canvas = GameObject.Find("HUD").transform;
var modeSelect = canvas.Find("ModeSelect");
var game = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
if (modeSelect == null || game == null) return "HUD/ModeSelect 또는 GameManager 없음";

foreach (var name in new[] { "RulebookButton", "Rulebook" })
{
    var old = modeSelect.Find(name) ?? canvas.Find(name);
    if (old != null) Object.DestroyImmediate(old.gameObject);
}
var oldView = canvas.GetComponent<RulebookView>();
if (oldView != null) Object.DestroyImmediate(oldView);

var C = new Vector2(0.5f, 0.5f);
RectTransform NewUi(string name, Transform parent, params System.Type[] comps)
{
    var go = new GameObject(name, comps);
    go.layer = parent.gameObject.layer;
    var rt = go.GetComponent<RectTransform>() ?? go.AddComponent<RectTransform>();
    rt.SetParent(parent, false);
    return rt;
}
void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
{
    rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
}
void Stretch(RectTransform rt, Vector2 min, Vector2 max)
{
    rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = C; rt.offsetMin = min; rt.offsetMax = max;
}
Image Img(RectTransform rt, Sprite sprite, Image.Type type, Color color, bool raycast = false)
{
    var img = rt.GetComponent<Image>() ?? rt.gameObject.AddComponent<Image>();
    img.sprite = sprite; img.type = type; img.pixelsPerUnitMultiplier = 1f; img.color = color; img.raycastTarget = raycast;
    return img;
}
TMP_Text Txt(string name, Transform parent, string text, int size, Color color, TextAlignmentOptions align, bool wrap = false)
{
    var rt = NewUi(name, parent, typeof(RectTransform), typeof(TextMeshProUGUI));
    var t = rt.GetComponent<TextMeshProUGUI>();
    t.font = font; t.fontSize = size; t.color = color; t.text = text; t.alignment = align; t.richText = true;
    t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
    t.overflowMode = TextOverflowModes.Overflow; t.raycastTarget = false;
    return t;
}
Button Btn(RectTransform rt, string kind)
{
    var img = Img(rt, S(kind), kind.Contains("round") ? Image.Type.Simple : Image.Type.Sliced, Color.white, true);
    var b = rt.gameObject.AddComponent<Button>();
    b.transition = Selectable.Transition.SpriteSwap;
    b.spriteState = new SpriteState
    {
        highlightedSprite = S(kind + "_highlighted"),
        pressedSprite = S(kind + "_pressed"),
        disabledSprite = kind.Contains("round") ? null : S("ui_button_disabled"),
    };
    b.targetGraphic = img;
    b.navigation = new Navigation { mode = Navigation.Mode.None };
    return b;
}
// 버튼 앞면 위 아이콘: 위 외곽선 1도트, 아래 외곽선+턱 3도트라 중심을 4단위 올린다. 도트 하나 = 4단위.
Image Icon(RectTransform button, string sprite)
{
    var rt = NewUi("Icon", button, typeof(RectTransform), typeof(Image));
    var s = S(sprite);
    Place(rt, C, C, new Vector2(0f, 4f), s.rect.size * 4f);
    return Img(rt, s, Image.Type.Simple, TEXT);
}

// ── 물음표 버튼: 모드 선택 화면 오른쪽 위 (일시정지 버튼과 같은 여백)
var openRt = NewUi("RulebookButton", modeSelect, typeof(RectTransform));
Place(openRt, Vector2.one, Vector2.one, new Vector2(-24f, -24f), new Vector2(22f, 22f) * 4f);
var openButton = Btn(openRt, "ui_button_round");
var q = Txt("Label", openRt, "?", 72, TEXT, TextAlignmentOptions.Center);
q.fontStyle = FontStyles.Bold;
Stretch(q.rectTransform, new Vector2(0f, 8f), new Vector2(0f, 0f));

// ── 룰지: 어두운 막 (뒤 모드 버튼을 막는다) + 창
var root = NewUi("Rulebook", modeSelect, typeof(RectTransform));
Stretch(root, Vector2.zero, Vector2.zero);
Img(root, null, Image.Type.Simple, new Color(0f, 0f, 0f, 0.55f), true);

const float WinW = 17 * 96f, WinH = 1040f;   // 차양 한 칸 = 24도트 × 4 = 96 → 창 너비는 그 배수
const float AwningH = 30 * 4f;
var win = NewUi("Window", root, typeof(RectTransform));
Place(win, C, C, Vector2.zero, new Vector2(WinW, WinH));
Img(win, S("ui_window"), Image.Type.Sliced, Color.white, true);

var awning = NewUi("Awning", win, typeof(RectTransform));
awning.anchorMin = new Vector2(0f, 1f); awning.anchorMax = Vector2.one; awning.pivot = new Vector2(0.5f, 1f);
awning.anchoredPosition = Vector2.zero; awning.sizeDelta = new Vector2(0f, AwningH);
Img(awning, S("ui_awning"), Image.Type.Tiled, Color.white);

// 제목 리본: 차양 물결에 걸쳐 가운데. 너비는 가장 긴 제목에 맞춘다.
var ribbon = NewUi("TitleRibbon", win, typeof(RectTransform));
var titleText = Txt("Label", ribbon, pages[0].title, 48, Color.white, TextAlignmentOptions.Center);
titleText.fontStyle = FontStyles.Bold;
float titleW = 0f;
foreach (var pg in pages) titleW = Mathf.Max(titleW, titleText.GetPreferredValues(pg.title, 9999f, 9999f).x);
float ribbonW = Mathf.Ceil((titleW + 2f * 18f * 4f + 32f) / 4f) * 4f;
Place(ribbon, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -(AwningH - 56f)), new Vector2(ribbonW, 22f * 4f));
Img(ribbon, S("ui_ribbon_title"), Image.Type.Sliced, Color.white);
// 글자는 띠(위 16도트) 안: 아래 꼬리 6도트 + 외곽선을 비운다.
Stretch(titleText.rectTransform, new Vector2(72f, 28f), new Vector2(-72f, -4f));

// X: 창 오른쪽 위, 차양 위
var closeRt = NewUi("CloseButton", win, typeof(RectTransform));
Place(closeRt, Vector2.one, Vector2.one, new Vector2(-24f, -20f), new Vector2(80f, 80f));
var closeButton = Btn(closeRt, "ui_button_secondary");
Icon(closeRt, "ui_icon_close");

// 아래: 이전 · 장 번호 · 다음
const float NavY = 24f, NavH = 72f;
var prevRt = NewUi("PrevButton", win, typeof(RectTransform));
Place(prevRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-200f, NavY), new Vector2(120f, NavH));
var prevButton = Btn(prevRt, "ui_button_secondary");
var prevIcon = Icon(prevRt, "ui_icon_arrow_left");
var nextRt = NewUi("NextButton", win, typeof(RectTransform));
Place(nextRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(200f, NavY), new Vector2(120f, NavH));
var nextButton = Btn(nextRt, "ui_button_secondary");
var nextIcon = Icon(nextRt, "ui_icon_arrow_right");
var pageText = Txt("PageNumber", win, "1 / 4", 48, TEXT, TextAlignmentOptions.Center);
Place(pageText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, NavY + 8f), new Vector2(240f, NavH - 8f));

// 항목 영역: 리본 아래 ~ 아래 버튼 위
const float PadX = 80f;
float areaTop = WinH / 2f - (AwningH - 56f) - 88f - 16f;
float areaBottom = -WinH / 2f + NavY + NavH + 16f;
var area = NewUi("Items", win, typeof(RectTransform));
Place(area, C, C, new Vector2(0f, (areaTop + areaBottom) / 2f), new Vector2(WinW - PadX * 2f, areaTop - areaBottom));

var slotsList = new List<(RectTransform root, TMP_Text head, TMP_Text body, RectTransform frame, Image pic)>();
for (int i = 0; i < 4; i++)
{
    var s = NewUi($"Item{i + 1}", area, typeof(RectTransform));
    Stretch(s, Vector2.zero, Vector2.zero);
    var head = Txt("Headline", s, "", 48, TEXT, TextAlignmentOptions.TopLeft, true);
    var body = Txt("Body", s, "", 36, TEXT, TextAlignmentOptions.TopLeft, true);
    var frame = NewUi("Frame", s, typeof(RectTransform));
    Img(frame, S("ui_panel"), Image.Type.Sliced, Color.white);
    var pic = NewUi("Picture", frame, typeof(RectTransform));
    Stretch(pic, new Vector2(12f, 12f), new Vector2(-12f, -12f));
    var picImg = Img(pic, null, Image.Type.Simple, Color.white);
    slotsList.Add((s, head, body, frame, picImg));
}

// 동그라미·화살표 층: 항목 위에 (버튼보다는 아래)
var marksRt = NewUi("Marks", win, typeof(RectTransform), typeof(CanvasRenderer));
Stretch(marksRt, Vector2.zero, Vector2.zero);
var marks = marksRt.gameObject.AddComponent<PixelMarks>();
marks.color = DANGER;
marks.raycastTarget = false;

// 그리기 순서: 창 바탕 → 항목 → 표시 → 차양 → 리본 → X → 아래 버튼
int order = 0;
foreach (var t in new Transform[] { area, marksRt, awning, ribbon, closeRt, prevRt, pageText.transform, nextRt })
    t.SetSiblingIndex(order++);
root.gameObject.SetActive(false);

// ── RulebookView 연결
var view = canvas.gameObject.AddComponent<RulebookView>();
var so = new SerializedObject(view);
so.FindProperty("game").objectReferenceValue = game;
so.FindProperty("content").objectReferenceValue = content;
so.FindProperty("openButton").objectReferenceValue = openButton;
so.FindProperty("window").objectReferenceValue = root.gameObject;
so.FindProperty("closeButton").objectReferenceValue = closeButton;
so.FindProperty("prevButton").objectReferenceValue = prevButton;
so.FindProperty("nextButton").objectReferenceValue = nextButton;
so.FindProperty("prevIcon").objectReferenceValue = prevIcon;
so.FindProperty("nextIcon").objectReferenceValue = nextIcon;
so.FindProperty("titleText").objectReferenceValue = titleText;
so.FindProperty("pageText").objectReferenceValue = pageText;
so.FindProperty("itemArea").objectReferenceValue = area;
so.FindProperty("marks").objectReferenceValue = marks;
var slotsProp = so.FindProperty("slots");
slotsProp.arraySize = slotsList.Count;
for (int i = 0; i < slotsList.Count; i++)
{
    var sp = slotsProp.GetArrayElementAtIndex(i);
    sp.FindPropertyRelative("root").objectReferenceValue = slotsList[i].root;
    sp.FindPropertyRelative("headline").objectReferenceValue = slotsList[i].head;
    sp.FindPropertyRelative("body").objectReferenceValue = slotsList[i].body;
    sp.FindPropertyRelative("frame").objectReferenceValue = slotsList[i].frame;
    sp.FindPropertyRelative("picture").objectReferenceValue = slotsList[i].pic;
}
so.ApplyModifiedPropertiesWithoutUndo();

var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
EditorSceneManager.MarkSceneDirty(scene);
bool saved = EditorSceneManager.SaveScene(scene);
log.Append($"saved={saved} pages={pages.Length} ribbonW={ribbonW} area={area.sizeDelta} at {area.anchoredPosition}");
return log.ToString();

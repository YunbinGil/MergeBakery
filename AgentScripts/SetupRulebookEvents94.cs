// Edit Mode (#94): 룰지에 특수 이벤트·스킬 장을 더한다 (5장 영업 휘핑 소나기, 6장 오븐 고장, 7장 오븐 예열, 8장 생쥐 출몰)와 오른쪽 인덱스 탭 4개(클래식·영업모드·오븐·쥐). 다시 실행하면 5장 이후를 지우고 새로 쓴다.
// - 캡처 그림(Assets/Sprites/Rulebook/*.png) 임포트 설정: Point 필터, 무압축, Pixels Per Unit 100
// - 장·항목 문구와 그림 위 동그라미 자리 → Assets/Settings/Rulebook.asset (1~4장은 건드리지 않는다)
// 먼저: Shot94_*.cs로 캡처 → python Tools/make_rulebook_captures.py <캡처 폴더>.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
if (EditorApplication.isPlaying) return "Edit Mode에서만 실행";

// 화면 좌표 상자: Tools/make_rulebook_captures.py의 CROPS 표와 같아야 한다.
var crops = new Dictionary<string, RectInt>
{
    ["rule_break_oven"] = new RectInt(1340, 368, 280, 396),
    ["rule_break_cookie"] = new RectInt(700, 860, 360, 140),
    ["rule_break_needle"] = new RectInt(480, 548, 960, 260),
    ["rule_break_shower"] = new RectInt(648, 740, 624, 260),
    ["rule_mouse"] = new RectInt(1100, 760, 500, 240),
    ["rule_whip_gauge"] = new RectInt(92, 176, 108, 108),
    ["rule_whip_shower"] = new RectInt(648, 96, 624, 664),
    ["rule_preheat_pieces"] = new RectInt(660, 768, 620, 232),
    ["rule_preheat_heat"] = new RectInt(1340, 368, 400, 444),
    ["rule_preheat_bake"] = new RectInt(1340, 368, 280, 172),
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

// 문구는 docs/game-design.md "오븐 고장과 반죽 소나기", "생쥐 출몰", "휘핑 소나기", "액티브 스킬: 오븐 예열"과 맞춘다.
// 화살표는 동그라미 친 말이 글줄 끝(그림이 오른쪽)이나 처음(그림이 왼쪽)에 있을 때만 그어 글자 위를 가로지르지 않게 한다.
var pages = new[]
{
    // 5장: 영업 탭 (휘핑 소나기는 영업 모드 전용이라 영업 장들 뒤에 붙는다)
    new RulebookContent.Page
    {
        title = "영업 모드 · 휘핑 소나기와 반죽",
        items = new[]
        {
            Item("판매 5건마다 휘핑 게이지가 차오른다.",
                "영업 모드에서만! 주문 목록 옆 <link>원형 게이지</link>",
                "rule_whip_gauge", 1f, false, true,
                M("rule_whip_gauge", 96, 180, 196, 280)),
            Item("가득 차면 휘핑크림 4개가 쏟아진다.",
                "막힌 판을 풀 기회! 쏟아진 휘핑크림은\n평소 휘핑크림처럼 쓴다. <link>휘핑크림</link>",
                "rule_whip_shower", 0.5f, true, false,
                M("rule_whip_shower", 1196, 112, 1280, 194), M("rule_whip_shower", 708, 680, 792, 762)),
            Item("영업 모드에서는 굽기 전 반죽끼리 닿으면 바로 파이!",
                "클래식은 머핀이 된다."),
        },
    },
    // 6장: 오븐 탭
    new RulebookContent.Page
    {
        title = "오븐 고장",
        items = new[]
        {
            Item("오븐이 고장 나면 반죽이 안 구워진다.",
                "반죽끼리도 합쳐지지 않는다.\n고장 나면 오븐 위에 <link>말풍선</link>",
                "rule_break_oven", 0.5f, false, true,
                M("rule_break_oven", 1352, 374, 1604, 476)),
            Item("말풍선대로 쿠키를 오븐에 끌어 넣는다.",
                "빛나는 쿠키를 집어 오븐 위에 놓자.",
                "rule_break_cookie", 0.5f, false, false,
                M("rule_break_cookie", 722, 880, 838, 996), M("rule_break_cookie", 930, 880, 1050, 996)),
            Item("바늘이 초록 구간일 때 클릭하면 수리!",
                "<link>초록 구간</link>에서 클릭하면 고쳐진다.\n실패하면 쿠키가 타 없어지니 다시 쿠키부터.",
                "rule_break_needle", 0.5f, true, true,
                M("rule_break_needle", 708, 660, 884, 716)),
            Item("20초 안에 못 고치면 반죽 소나기!",
                "20초마다 <link>반죽 10개</link>\n수리하면 소나기 반죽만 사라진다.",
                "rule_break_shower", 0.5f, false, true,
                M("rule_break_shower", 650, 750, 1275, 996)),
        },
    },
    // 7장: 오븐 탭
    new RulebookContent.Page
    {
        title = "오븐 예열",
        items = new[]
        {
            Item("도넛~홀케이크를 오븐에 끌어 넣으면 예열!",
                "넣은 조각은 사라지고 예열이 시작된다.\n쿠키·웨딩케이크는 못 넣는다. <link>빛나는 조각</link>만!",
                "rule_preheat_pieces", 0.5f, false, true,
                M("rule_preheat_pieces", 686, 772, 1260, 994)),
            Item("높은 단계를 넣을수록 예열이 빨리 끝난다.",
                "도넛 12초, 머핀 9초, 파이 6초, 홀케이크 3초."),
            Item("풀무를 연타하면 예열이 앞당겨진다.",
                "<link>오븐 옆 풀무</link>는 예열 중에만 나타난다.\n시간은 멈추지 않는다.",
                "rule_preheat_heat", 0.5f, true, true,
                M("rule_preheat_heat", 1618, 630, 1738, 716), M("rule_preheat_heat", 1356, 774, 1580, 814)),
            Item("끝나면 판의 반죽이 한 번에 구워진다.",
                "<link>BAKE 5s</link> 동안은 새 반죽도 바로 구워진다.\n그 뒤 30초는 쿨다운, 오븐이 고장 나면 쓸 수 없다.",
                "rule_preheat_bake", 0.75f, true, true,
                M("rule_preheat_bake", 1352, 374, 1604, 476)),
        },
    },
    // 8장: 쥐 탭
    new RulebookContent.Page
    {
        title = "생쥐 출몰",
        items = new[]
        {
            Item("생쥐가 가장 높은 단계 조각을 노린다.",
                "조각을 물고 <link>끌고 간다</link>. 달려오는 동안 그 조각이 머지되면 놀라서 달아난다.",
                "rule_mouse", 0.75f, false, true,
                M("rule_mouse", 1290, 826, 1566, 988)),
            Item("3초 안에 생쥐를 클릭하면 쫓아낸다.",
                "강아지 발이 쾅! 조각은 그 자리에 남는다."),
            Item("놓치면 그 조각은 사라지고 점수를 잃는다.",
                "물려 간 조각 단계의 점수만큼 깎인다. 하트는 잃지 않는다."),
        },
    },
};
var tabs = new[]
{
    new RulebookContent.Tab { label = "클래식", firstPage = 0 },
    new RulebookContent.Tab { label = "영업모드", firstPage = 1 },
    new RulebookContent.Tab { label = "오븐", firstPage = 5 },
    new RulebookContent.Tab { label = "쥐", firstPage = 7 },
};

const string ContentPath = "Assets/Settings/Rulebook.asset";
var content = AssetDatabase.LoadAssetAtPath<RulebookContent>(ContentPath);
if (content == null) return "Rulebook.asset 없음: SetupRulebook55.cs 먼저";
var cso = new SerializedObject(content);
var pagesProp = cso.FindProperty("pages");
const int First = 4; // 1~4장은 그대로
if (pagesProp.arraySize < First) return $"장이 {pagesProp.arraySize}개뿐: 1~4장이 먼저 있어야 한다";
pagesProp.arraySize = First + pages.Length;
for (int p = 0; p < pages.Length; p++)
{
    var pp = pagesProp.GetArrayElementAtIndex(First + p);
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
var tabsProp = cso.FindProperty("tabs");
tabsProp.arraySize = tabs.Length;
for (int t = 0; t < tabs.Length; t++)
{
    var tp = tabsProp.GetArrayElementAtIndex(t);
    tp.FindPropertyRelative("label").stringValue = tabs[t].label;
    tp.FindPropertyRelative("firstPage").intValue = tabs[t].firstPage;
}
cso.ApplyModifiedPropertiesWithoutUndo();
EditorUtility.SetDirty(content);
AssetDatabase.SaveAssetIfDirty(content);
return $"pages={pagesProp.arraySize}";

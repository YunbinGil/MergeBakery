// Edit Mode (#21): 배경 아트와 UI 최종 배치. 먼저 python Tools/make_game_backgrounds.py · make_ui_sprites.py,
// SetupUiSprites.cs(ui_star 임포트 포함)를 돌린다. 다시 실행해도 같은 결과가 된다 (이 스크립트가 만든 것은 지우고 새로 만든다).
// - 타이틀: Assets/Sources/titleBackground.jpeg 를 화면 전체 배경으로 (로고가 그림에 있어 제목 글자는 끈다). 시작 버튼·안내는 아래쪽
// - 모드 선택: 베이커리 내부 그림(modeSelectBackground.jpeg, 없으면 생성한 bg_interior)을 화면 전체에 깔아 판을 가리고, 제목·모드 카드 뒤에 창(ui_window)을 둔다
// - 플레이: 월드에 작업대 탑뷰(bg_countertop) + 판 자리에 쟁반(tray). 판 벽·바닥 스프라이트는 투명하게 (충돌체는 그대로)
// - 영업 규칙 세트의 오븐 굽기를 끈다 (docs/game-design.md 모드 표)
// - 글자 한국어 통일 (점수·최고·다음·게임 오버), 점수 패널은 Hud가 점수 길이에 맞춰 늘린다
// - 주문 카드: 아래 줄에 별 아이콘 + "보상 N점", 카드 높이는 품목 수에 맞춘다 (OrderCardsView)
// - 게임오버 창: 이번 점수를 크게(72), 라벨·최고 점수·신기록은 작게(36)
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";
AssetDatabase.Refresh();
var log = new System.Text.StringBuilder();

Color Hex(string h, float a = 1f) { ColorUtility.TryParseHtmlString(h, out var c); c.a = a; return c; }
var TEXT = Hex("#3B3030"); var GAUGE = Hex("#D9A441"); var DANGER = Hex("#C8553D");
void Dirty(Object o) { EditorUtility.SetDirty(o); PrefabUtility.RecordPrefabInstancePropertyModifications(o); }
float Up4(float v) => Mathf.Ceil(v / 4f) * 4f;

// ── 임포트 설정 ──
void ImportPixel(string path, float ppu)
{
    var ti = (TextureImporter)AssetImporter.GetAtPath(path);
    ti.textureType = TextureImporterType.Sprite;
    ti.spriteImportMode = SpriteImportMode.Single;
    ti.spritePixelsPerUnit = ppu;
    ti.filterMode = FilterMode.Point;
    ti.textureCompression = TextureImporterCompression.Uncompressed;
    ti.mipmapEnabled = false;
    ti.alphaIsTransparency = true;
    ti.wrapMode = TextureWrapMode.Clamp;
    var s = new TextureImporterSettings();
    ti.ReadTextureSettings(s);
    s.spriteMeshType = SpriteMeshType.FullRect;
    ti.SetTextureSettings(s);
    ti.SaveAndReimport();
}
// 1080p 기준 월드 1유닛 = 22.5도트 (카메라 Orthographic Size 6, 도트 = 4px)
ImportPixel("Assets/Sprites/Backgrounds/bg_countertop.png", 22.5f);
ImportPixel("Assets/Sprites/Backgrounds/tray.png", 22.5f);
ImportPixel("Assets/Sprites/Backgrounds/bg_interior.png", 22.5f);
{
    // 타이틀 그림은 1440×811 일러스트라 1920×1080으로 정수배가 아니다 → Bilinear로 부드럽게 키운다.
    const string titlePath = "Assets/Sources/titleBackground.jpeg";
    var ti = (TextureImporter)AssetImporter.GetAtPath(titlePath);
    ti.textureType = TextureImporterType.Sprite;
    ti.spriteImportMode = SpriteImportMode.Single;
    ti.spritePixelsPerUnit = 100;
    ti.filterMode = FilterMode.Bilinear;
    ti.textureCompression = TextureImporterCompression.Uncompressed;
    ti.mipmapEnabled = false;
    ti.wrapMode = TextureWrapMode.Clamp;
    ti.SaveAndReimport();
}
Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
var countertop = Load("Assets/Sprites/Backgrounds/bg_countertop.png");
var tray = Load("Assets/Sprites/Backgrounds/tray.png");
// 모드 선택 배경: 직접 넣은 일러스트(modeSelectBackground.jpeg)가 있으면 그것을, 없으면 생성한 bg_interior를 쓴다.
var interior = Load("Assets/Sprites/Backgrounds/modeSelectBackground.jpeg") ?? Load("Assets/Sprites/Backgrounds/bg_interior.png");
var titleArt = Load("Assets/Sources/titleBackground.jpeg");
var star = Load("Assets/Sprites/UI/ui_star.png");
Sprite UiS(string name) => Load($"Assets/Sprites/UI/{name}.png");
if (countertop == null || tray == null || interior == null || titleArt == null || star == null) return "스프라이트를 못 읽음";

// ── 영업 규칙 세트: 오븐 굽기 끄기 ──
var shop = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset");
var shopSo = new SerializedObject(shop);
shopSo.FindProperty("ovenBaking").boolValue = false;
shopSo.ApplyModifiedPropertiesWithoutUndo();
AssetDatabase.SaveAssets();

// ── 월드: 작업대 배경 + 쟁반 ──
var cam = Camera.main;
cam.backgroundColor = Hex("#D4B089"); Dirty(cam);
var oldBg = GameObject.Find("WorldBackground");
if (oldBg != null) Object.DestroyImmediate(oldBg);
var bgGo = new GameObject("WorldBackground", typeof(SpriteRenderer));
bgGo.transform.SetSiblingIndex(2);
var bgSr = bgGo.GetComponent<SpriteRenderer>();
bgSr.sprite = countertop; bgSr.sortingOrder = -20;

var container = GameObject.Find("Container").transform;
var oldTray = container.Find("Tray");
if (oldTray != null) Object.DestroyImmediate(oldTray.gameObject);
var trayGo = new GameObject("Tray", typeof(SpriteRenderer));
trayGo.transform.SetParent(container, false);
trayGo.transform.SetAsFirstSibling();
// 판(벽 바깥 기준) x -4..4, y -5.5..5 → 가운데 (0, -0.25), 크기 8 × 10.5
trayGo.transform.localPosition = new Vector3(0f, -0.25f, 0f);
var traySize = tray.bounds.size;
trayGo.transform.localScale = new Vector3(8f / traySize.x, 10.5f / traySize.y, 1f);
var traySr = trayGo.GetComponent<SpriteRenderer>();
traySr.sprite = tray; traySr.sortingOrder = -10;
// 벽·바닥은 쟁반 테두리가 대신 그린다. 렌더러 bounds를 쓰는 코드(주문 카드 위치)가 있어 끄지 않고 투명하게 둔다.
foreach (var name in new[] { "Floor", "WallLeft", "WallRight" })
{
    var sr = container.Find(name).GetComponent<SpriteRenderer>();
    sr.color = new Color(1f, 1f, 1f, 0f); Dirty(sr);
}
log.Append($"tray scale {trayGo.transform.localScale}; ");

// ── HUD 도우미 ──
var canvas = GameObject.Find("HUD").transform;
var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Ramche SDF.asset");
RectTransform R(string path) => (RectTransform)canvas.Find(path);
TMP_Text T(string path) => canvas.Find(path).GetComponent<TMP_Text>();
Vector2 Pref(TMP_Text t, string sample)
{
    var probe = new GameObject("_Measure", typeof(RectTransform), typeof(TextMeshProUGUI));
    probe.transform.SetParent(canvas, false);
    var m = probe.GetComponent<TextMeshProUGUI>();
    m.font = font; m.fontSize = t.fontSize; m.lineSpacing = t.lineSpacing; m.richText = true; m.textWrappingMode = TextWrappingModes.NoWrap;
    var v = m.GetPreferredValues(sample, 9999f, 9999f);
    Object.DestroyImmediate(probe);
    return v;
}
var C = new Vector2(0.5f, 0.5f);
void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
{
    rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size; Dirty(rt);
}
RectTransform NewChild(Transform parent, string name, params System.Type[] comps)
{
    var old = parent.Find(name);
    if (old != null) Object.DestroyImmediate(old.gameObject);
    var types = new System.Type[comps.Length + 1];
    types[0] = typeof(RectTransform);
    comps.CopyTo(types, 1);
    var go = new GameObject(name, types);
    go.layer = parent.gameObject.layer;
    var rt = (RectTransform)go.transform;
    rt.SetParent(parent, false);
    return rt;
}
// 화면 전체를 그림 비율 그대로 덮는 배경 (화면 비율이 달라도 빈 곳 없이, 넘치는 쪽은 잘린다)
void FullScreenArt(Transform parent, Sprite sprite)
{
    var rt = NewChild(parent, "Background", typeof(Image), typeof(AspectRatioFitter));
    rt.SetAsFirstSibling();
    rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
    var img = rt.GetComponent<Image>();
    img.sprite = sprite; img.color = Color.white; img.raycastTarget = false;
    var fit = rt.GetComponent<AspectRatioFitter>();
    fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
    fit.aspectRatio = sprite.rect.width / sprite.rect.height;
    // 부모 Image는 입력을 막는 투명 막으로 둔다.
    var parentImg = parent.GetComponent<Image>();
    parentImg.color = new Color(1f, 1f, 1f, 0f); parentImg.sprite = null; Dirty(parentImg);
}
// 글자 뒤 판 (창 스프라이트)
RectTransform Backplate(Transform parent, string name, Vector2 pos, Vector2 size, float alpha = 1f)
{
    var rt = NewChild(parent, name, typeof(Image));
    Place(rt, C, C, pos, size);
    var img = rt.GetComponent<Image>();
    img.sprite = UiS("ui_window"); img.type = Image.Type.Sliced; img.color = new Color(1f, 1f, 1f, alpha); img.raycastTarget = false;
    return rt;
}

// ── 타이틀: 일러스트 배경, 아래쪽 가운데 시작 버튼, 그 아래 안내 ──
var title = R("Title");
FullScreenArt(title, titleArt);
R("Title/GameTitle").gameObject.SetActive(false);
R("Title/Subtitle").gameObject.SetActive(false);
var start = R("Title/StartButton");
var startSize = start.sizeDelta;
var bottomCenter = new Vector2(0.5f, 0f);
Place(start, bottomCenter, new Vector2(0.5f, 0f), new Vector2(0f, 88f), startSize);
var hint = T("Title/Hint");
hint.color = TEXT; Dirty(hint);
var hintSize = Pref(hint, hint.text);
var hintPlateSize = new Vector2(Up4(hintSize.x + 48f), Up4(hintSize.y + 20f));
Place(hint.rectTransform, bottomCenter, new Vector2(0.5f, 0f), new Vector2(0f, 16f), hintPlateSize);
var hintPlate = Backplate(title, "HintPlate", Vector2.zero, hintPlateSize, 0.92f);
Place(hintPlate, bottomCenter, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(hintPlateSize.x, hintPlateSize.y + 8f));
hintPlate.SetSiblingIndex(hint.transform.GetSiblingIndex());
log.Append($"start {startSize}; hint {hintPlateSize}; ");

// ── 모드 선택: 베이커리 내부 배경 + 창 ──
var mode = R("ModeSelect");
FullScreenArt(mode, interior);
var classic = R("ModeSelect/ClassicRuleSetButton");
var modeTitle = R("ModeSelect/Title");
float cardW = classic.sizeDelta.x, cardH = classic.sizeDelta.y;
float cardsW = cardW * 2f + 40f;
float top = modeTitle.anchoredPosition.y + modeTitle.sizeDelta.y / 2f;
float bottom = classic.anchoredPosition.y - cardH / 2f;
var windowSize = new Vector2(Up4(cardsW + 64f * 2f), Up4(top - bottom + 48f * 2f));
var modeWindow = Backplate(mode, "Window", new Vector2(0f, (top + bottom) / 2f), windowSize);
modeWindow.SetSiblingIndex(1);
log.Append($"mode window {windowSize}; ");

// ── 점수 패널: Hud가 점수 길이에 맞춰 너비를 늘리고, 모드 선택 전에는 숨긴다 ──
var hud = Object.FindFirstObjectByType<Hud>();
var hudSo = new SerializedObject(hud);
var scorePanel = R("ScorePanel");
hudSo.FindProperty("scorePanel").objectReferenceValue = scorePanel;
hudSo.FindProperty("scorePanelPadding").floatValue = 24f;
hudSo.FindProperty("scorePanelMinWidth").floatValue = Up4(Pref(T("ScoreText"), "점수 0000").x + 48f);
hudSo.FindProperty("resultScoreSize").intValue = 72;
hudSo.FindProperty("resultBestSize").intValue = 36;
hudSo.FindProperty("closedMessage").stringValue = "폐점";
hudSo.ApplyModifiedPropertiesWithoutUndo();

// ── 한국어 통일 ──
var nextLabel = T("NextLabel"); nextLabel.text = "다음"; Dirty(nextLabel);
var overText = T("GameOverPanel/GameOverText"); overText.text = "게임 오버"; Dirty(overText);
foreach (var t in canvas.GetComponentsInChildren<TMP_Text>(true))
{
    if (t.text.Contains("Press") || t.text.Contains("Score") || t.text.Contains("BEST") || t.text.Contains("NEXT") || t.text.Contains("GAME"))
        log.Append($"영어 남음: {t.name}='{t.text}'; ");
}

// ── 게임오버 창: 제목 120 / "이번 점수" 36 / 점수 72 / 최고 점수·신기록 36 / 버튼 ──
{
    var panel = R("GameOverPanel");
    var result = T("GameOverPanel/ResultText");
    result.lineSpacing = 0f; Dirty(result);
    var titleSize = Pref(overText, "게임 오버");
    var resultSize = Pref(result, "<size=36>이번 점수</size>\n<size=72>999999</size>\n<size=36>최고 점수 999999</size>");
    var again = R("GameOverPanel/PlayAgainButton");
    var back = R("GameOverPanel/ModeSelectButton");
    float btnW = again.sizeDelta.x, btnH = again.sizeDelta.y;
    float ow = Up4(Mathf.Max(titleSize.x, resultSize.x, btnW * 2f + 32f) + 80f * 2f);
    float oh = Up4(56f + titleSize.y + 16f + resultSize.y + 40f + btnH + 56f);
    Place(R("GameOverPanel/Window"), C, C, Vector2.zero, new Vector2(ow, oh));
    float y = oh / 2f - 56f;
    Place(overText.rectTransform, C, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(ow - 64f, Up4(titleSize.y)));
    y -= Up4(titleSize.y) + 16f;
    Place(result.rectTransform, C, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(ow - 64f, Up4(resultSize.y)));
    y -= Up4(resultSize.y) + 40f;
    Place(again, C, new Vector2(0.5f, 1f), new Vector2(-(btnW / 2f + 16f), y), again.sizeDelta);
    Place(back, C, new Vector2(0.5f, 1f), new Vector2(btnW / 2f + 16f, y), back.sizeDelta);
    log.Append($"over {ow}x{oh}; ");
}

// ── 주문 카드: 아래 줄 별 + "보상 N점", 높이 = 고정 + 품목 수 × 줄 높이 ──
{
    const float pad = 24f, rowH = 28f;
    var items0 = T("OrderCards/Card0/Items");
    float line = Pref(items0, "- 홀케이크\n- 홀케이크").y - Pref(items0, "- 홀케이크").y;
    var sellSize = R("OrderCards/Card0/SellButton").sizeDelta;
    var rewardProbe = Pref(items0, "보상 9999점");
    float rewardRowH = Mathf.Max(sellSize.y, 44f);
    float fixedH = Up4(20f + rowH + 12f) + 12f + rewardRowH + 20f;
    float cardWidth = Mathf.Max(R("OrderCards/Card0").sizeDelta.x, Up4(pad + 44f + 8f + rewardProbe.x + 12f + sellSize.x + pad));
    var view = canvas.GetComponent<OrderCardsView>();
    var vso = new SerializedObject(view);
    vso.FindProperty("cardFixedHeight").floatValue = fixedH;
    vso.FindProperty("itemLineHeight").floatValue = Up4(line);
    for (int i = 0; i < 3; i++)
    {
        string card = $"OrderCards/Card{i}";
        var cardRt = R(card);
        cardRt.sizeDelta = new Vector2(cardWidth, fixedH + Up4(line) * 3f); Dirty(cardRt);

        var icon = NewChild(cardRt, "RewardIcon", typeof(Image));
        icon.anchorMin = icon.anchorMax = Vector2.zero; icon.pivot = new Vector2(0f, 0.5f);
        icon.anchoredPosition = new Vector2(pad, 20f + rewardRowH / 2f); icon.sizeDelta = new Vector2(44f, 44f);
        var iconImg = icon.GetComponent<Image>(); iconImg.sprite = star; iconImg.raycastTarget = false;

        var reward = NewChild(cardRt, "Reward", typeof(TextMeshProUGUI));
        reward.anchorMin = Vector2.zero; reward.anchorMax = new Vector2(1f, 0f); reward.pivot = new Vector2(0f, 0.5f);
        reward.anchoredPosition = new Vector2(pad + 44f + 12f, 20f + rewardRowH / 2f + 2f);
        reward.sizeDelta = new Vector2(-(pad + 44f + 12f + pad), rewardRowH);
        var rewardText = reward.GetComponent<TextMeshProUGUI>();
        rewardText.font = font; rewardText.fontSize = 36; rewardText.color = TEXT;
        rewardText.alignment = TextAlignmentOptions.Left; rewardText.textWrappingMode = TextWrappingModes.NoWrap;
        rewardText.raycastTarget = false; rewardText.text = "보상 0점";
        // 판매 버튼이 보상 줄 위에 그려지게 맨 뒤로
        R($"{card}/SellButton").SetAsLastSibling();

        vso.FindProperty($"cards.Array.data[{i}].reward").objectReferenceValue = rewardText;
    }
    vso.ApplyModifiedPropertiesWithoutUndo();
    var cards = R("OrderCards");
    var vlg = cards.GetComponent<VerticalLayoutGroup>();
    vlg.childControlHeight = false; vlg.childForceExpandHeight = false;
    vlg.childControlWidth = false; vlg.childForceExpandWidth = false;
    vlg.childAlignment = TextAnchor.UpperRight; Dirty(vlg);
    cards.sizeDelta = new Vector2(cardWidth, cards.sizeDelta.y); Dirty(cards);
    log.Append($"card w {cardWidth}, fixed {fixedH}, line {Up4(line)}, rewardRow {rewardRowH}; ");
}

var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
return log.ToString();

// Edit Mode (#24): 주문 카드 묶음 다듬기. 다시 실행해도 같은 결과가 된다. 씬을 저장한다.
// - 하트를 화면 가운데 위로 옮긴다 (왼쪽 위는 점수 패널 다음에 바로 주문 목록)
// - 주문 카드 높이 244 → 220: 시간 줄·품목 줄을 위로 붙이고, 판매 버튼 아래 여백을 남긴다
// - 카드 묶음 맨 위에 "주문 목록" 리본(ui_ribbon 민트, 흰 굵은 글자). 리본 위쪽은 경계선보다 topOffset만큼 위,
//   카드는 그 아래부터 쌓인다 (VerticalLayoutGroup 위 여백). 먼저 SetupUiSprites.cs로 ui_ribbon을 임포트한다.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
if (EditorApplication.isPlaying) return "Edit Mode에서만 실행";
var view = Object.FindFirstObjectByType<OrderCardsView>(FindObjectsInactive.Include);
var so = new SerializedObject(view);
var panel = (RectTransform)so.FindProperty("panel").objectReferenceValue;
var ribbonSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/ui_ribbon.png");
if (ribbonSprite == null) return "ui_ribbon 스프라이트 없음 (SetupUiSprites.cs)";

const float CardHeight = 220f;
const float TopOffset = 0.9f;      // 월드 단위. 하트가 비운 자리만큼 리본을 경계선 위로 올린다 (점수 패널 아래 여백 약 20px)
const float Gap = 8f;               // 리본과 첫 카드 사이
var ribbonSize = ribbonSprite.rect.size * 4f; // UI 도트 하나 = 4단위
var cards = so.FindProperty("cards");
TMP_Text rewardSample = null;

void Place(Transform card, string name, float y, float? height = null)
{
    var r = (RectTransform)card.Find(name);
    if (r == null) return;
    r.anchoredPosition = new Vector2(r.anchoredPosition.x, y);
    if (height.HasValue) r.sizeDelta = new Vector2(r.sizeDelta.x, height.Value);
}

for (int i = 0; i < cards.arraySize; i++)
{
    var root = (GameObject)cards.GetArrayElementAtIndex(i).FindPropertyRelative("root").objectReferenceValue;
    var rect = (RectTransform)root.transform;
    rect.sizeDelta = new Vector2(rect.sizeDelta.x, CardHeight);
    // 위에서부터
    Place(root.transform, "Time", -26f);
    Place(root.transform, "TimeBar", -26f);
    Place(root.transform, "ItemRow", -46f);
    // 아래에서부터 (품목 줄 아래 끝 = 아래에서 78)
    Place(root.transform, "RewardIcon", 46f);
    Place(root.transform, "Reward", 46f, 52f);
    var sell = (RectTransform)root.transform.Find("SellButton");
    if (sell != null)
    {
        // 품목 줄(아래에서 78부터) 밑에 들어가고(세 번째 품목의 체크 배지를 가리지 않음), 아래에 20 여백.
        sell.anchoredPosition = new Vector2(sell.anchoredPosition.x, 20f);
        sell.sizeDelta = new Vector2(sell.sizeDelta.x, 52f);
    }
    rewardSample ??= (TMP_Text)cards.GetArrayElementAtIndex(i).FindPropertyRelative("reward").objectReferenceValue;
}

// 리본 (다시 만들기)
var old = panel.Find("OrderListRibbon");
if (old != null) Object.DestroyImmediate(old.gameObject);
var ribbonGo = new GameObject("OrderListRibbon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
var ribbon = (RectTransform)ribbonGo.transform;
ribbon.SetParent(panel, false);
ribbon.SetAsLastSibling();
ribbonGo.GetComponent<LayoutElement>().ignoreLayout = true;
ribbon.anchorMin = ribbon.anchorMax = ribbon.pivot = new Vector2(0.5f, 1f);
ribbon.anchoredPosition = Vector2.zero;
ribbon.sizeDelta = ribbonSize;
var image = ribbonGo.GetComponent<Image>();
image.sprite = ribbonSprite;
image.raycastTarget = false;

// 글자: 띠 안쪽(위 1도트·아래 7도트·양옆 11도트 비움)에 흰 굵은 글자.
TMP_Text MakeLabel(string name, Color color, Vector2 offset)
{
    var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
    var r = (RectTransform)go.transform;
    r.SetParent(ribbon, false);
    r.anchorMin = Vector2.zero;
    r.anchorMax = Vector2.one;
    r.offsetMin = new Vector2(44f, 28f) + offset;
    r.offsetMax = new Vector2(-44f, -4f) + offset;
    var t = go.GetComponent<TextMeshProUGUI>();
    t.font = rewardSample.font;
    t.fontSharedMaterial = rewardSample.fontSharedMaterial;
    t.text = "주문 목록";
    t.fontSize = 40f;
    t.fontStyle = FontStyles.Bold;
    t.alignment = TextAlignmentOptions.Center;
    t.textWrappingMode = TextWrappingModes.NoWrap;
    t.color = color;
    t.raycastTarget = false;
    return t;
}
MakeLabel("Label", Color.white, Vector2.zero);
so.FindProperty("topOffset").floatValue = TopOffset;
so.ApplyModifiedPropertiesWithoutUndo();

// 하트: 화면 가운데 위 (판 위쪽 틀보다 위). 하트 칸은 묶음 왼쪽부터 놓이므로 묶음 너비를 하트 수에 맞춰 가운데에 둔다.
var hearts = Object.FindFirstObjectByType<HeartsView>(FindObjectsInactive.Include);
var hvso = new SerializedObject(hearts);
var heartRoot = (RectTransform)hvso.FindProperty("heartRoot").objectReferenceValue;
float heartSize = hvso.FindProperty("heartSize").floatValue, heartSpacing = hvso.FindProperty("spacing").floatValue;
int maxHearts = AssetDatabase.LoadAssetAtPath<RuleSet>("Assets/Settings/ShopRuleSet.asset").MaxHearts;
heartRoot.anchorMin = heartRoot.anchorMax = heartRoot.pivot = new Vector2(0.5f, 1f);
heartRoot.sizeDelta = new Vector2(maxHearts * heartSize + (maxHearts - 1) * heartSpacing, heartSize);
heartRoot.anchoredPosition = new Vector2(0f, -20f);
EditorUtility.SetDirty(heartRoot);

// 카드는 리본 아래부터
var layout = panel.GetComponent<VerticalLayoutGroup>();
layout.padding.top = Mathf.RoundToInt(ribbonSize.y + Gap);
float total = layout.padding.top + CardHeight * cards.arraySize + layout.spacing * (cards.arraySize - 1);
panel.sizeDelta = new Vector2(panel.sizeDelta.x, total);
EditorUtility.SetDirty(layout);

var scene = view.gameObject.scene;
EditorSceneManager.MarkSceneDirty(scene);
bool saved = EditorSceneManager.SaveScene(scene);
return $"saved={saved} ribbon={ribbonSize} padTop={layout.padding.top} panelH={total} hearts={heartRoot.sizeDelta}";

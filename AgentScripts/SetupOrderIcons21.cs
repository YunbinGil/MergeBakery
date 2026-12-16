// Edit Mode (#21): 주문 카드의 품목 글자(Items)를 조각 그림 칸 3개(가로)로 바꾼다. 고른 품목에는 체크 배지(ui_check).
// 먼저 python Tools/make_ui_sprites.py → SetupUiSprites.cs(ui_check 임포트). 다시 실행해도 같은 결과가 된다.
// 카드: 위 시간 줄(28) / 품목 칸 줄(96) / 아래 보상·판매 줄(72). 높이는 품목 수와 상관없이 같다 (가로로 늘어서므로).
// 그림은 조각 스프라이트 도트 하나 = 2단위로 OrderCardsView가 크기를 정한다 (홀케이크 47도트 = 94).
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";
void Dirty(Object o) { EditorUtility.SetDirty(o); PrefabUtility.RecordPrefabInstancePropertyModifications(o); }
var check = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/ui_check.png");
if (check == null) return "ui_check 스프라이트 없음";

const float pad = 24f, top = 16f, rowH = 28f, gap = 8f, slot = 96f, slotGap = 8f, bottom = 16f;
var canvas = GameObject.Find("HUD").transform;
var view = canvas.GetComponent<OrderCardsView>();
var so = new SerializedObject(view);
so.FindProperty("iconUnitsPerDot").floatValue = 2f;
var sellH = canvas.Find("OrderCards/Card0/SellButton").GetComponent<RectTransform>().sizeDelta.y;
float cardH = top + rowH + gap + slot + gap + sellH + bottom;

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

for (int i = 0; i < 3; i++)
{
    var card = (RectTransform)canvas.Find($"OrderCards/Card{i}");
    var items = card.Find("Items");
    if (items != null) Object.DestroyImmediate(items.gameObject);
    card.sizeDelta = new Vector2(card.sizeDelta.x, cardH); Dirty(card);

    // 위 시간 줄
    var time = (RectTransform)card.Find("Time");
    time.anchoredPosition = new Vector2(time.anchoredPosition.x, -top - rowH / 2f); Dirty(time);
    var bar = (RectTransform)card.Find("TimeBar");
    bar.anchoredPosition = new Vector2(bar.anchoredPosition.x, -top - rowH / 2f); Dirty(bar);

    // 품목 칸
    var row = NewChild(card, "ItemRow");
    row.anchorMin = row.anchorMax = new Vector2(0f, 1f); row.pivot = new Vector2(0f, 1f);
    row.anchoredPosition = new Vector2(pad, -(top + rowH + gap));
    row.sizeDelta = new Vector2(slot * 3f + slotGap * 2f, slot);
    var icons = so.FindProperty($"cards.Array.data[{i}].itemIcons");
    var checks = so.FindProperty($"cards.Array.data[{i}].itemChecks");
    icons.arraySize = 3; checks.arraySize = 3;
    for (int n = 0; n < 3; n++)
    {
        var s = NewChild(row, $"Slot{n}");
        s.anchorMin = s.anchorMax = new Vector2(0f, 0.5f); s.pivot = new Vector2(0f, 0.5f);
        s.anchoredPosition = new Vector2(n * (slot + slotGap), 0f); s.sizeDelta = new Vector2(slot, slot);
        var icon = NewChild(s, "Icon", typeof(Image));
        icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0.5f, 0.5f);
        icon.anchoredPosition = Vector2.zero; icon.sizeDelta = new Vector2(slot, slot);
        var img = icon.GetComponent<Image>(); img.raycastTarget = false;
        var badge = NewChild(s, "Check", typeof(Image));
        badge.anchorMin = badge.anchorMax = badge.pivot = new Vector2(1f, 0f);
        badge.anchoredPosition = new Vector2(4f, -4f); badge.sizeDelta = new Vector2(44f, 44f);
        var bimg = badge.GetComponent<Image>(); bimg.sprite = check; bimg.raycastTarget = false;
        badge.gameObject.SetActive(false);
        icons.GetArrayElementAtIndex(n).objectReferenceValue = img;
        checks.GetArrayElementAtIndex(n).objectReferenceValue = badge.gameObject;
    }

    // 아래 보상·판매 줄
    foreach (var name in new[] { "RewardIcon", "Reward" })
    {
        var rt = (RectTransform)card.Find(name);
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, bottom + sellH / 2f + (name == "Reward" ? 2f : 0f)); Dirty(rt);
    }
    var sell = (RectTransform)card.Find("SellButton");
    sell.anchoredPosition = new Vector2(sell.anchoredPosition.x, bottom); Dirty(sell);
    sell.SetAsLastSibling();
}
so.ApplyModifiedPropertiesWithoutUndo();
var cards = (RectTransform)canvas.Find("OrderCards");
cards.sizeDelta = new Vector2(cards.sizeDelta.x, cardH * 3f + 16f * 2f); Dirty(cards);

var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
return $"card h {cardH}";

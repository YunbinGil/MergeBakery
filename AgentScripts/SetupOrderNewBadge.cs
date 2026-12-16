// Edit Mode (#45): 주문 카드마다 새 주문이 나타날 때 잠깐 뜨는 "new!" 글자(NewBadge)를 만들고 OrderCardsView.cards[i].newBadge에 연결한다.
// docs/art-style-guide.md: Ramche SDF 폰트, 글자 크기 12의 배수(48, 도트가 UI 도트와 같게), 강조색 #C8553D. 카드 왼쪽 위 모서리에 걸쳐 둔다.
// 평소에는 꺼 두고 OrderCardsView가 켜고 끈다. 다시 실행해도 같은 결과가 된다.
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";
void Dirty(Object o) { EditorUtility.SetDirty(o); PrefabUtility.RecordPrefabInstancePropertyModifications(o); }

var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Ramche SDF.asset");
if (font == null) return "Ramche SDF 없음";
ColorUtility.TryParseHtmlString("#C8553D", out var accent);

var canvas = GameObject.Find("HUD").transform;
var view = canvas.GetComponent<OrderCardsView>();
var so = new SerializedObject(view);
var cards = so.FindProperty("cards");

var made = 0;
for (int i = 0; i < cards.arraySize; i++)
{
    var root = (GameObject)cards.GetArrayElementAtIndex(i).FindPropertyRelative("root").objectReferenceValue;
    var card = root.transform;
    var old = card.Find("NewBadge");
    if (old != null) Object.DestroyImmediate(old.gameObject);

    var go = new GameObject("NewBadge", typeof(RectTransform), typeof(TextMeshProUGUI));
    go.layer = root.layer;
    var rt = (RectTransform)go.transform;
    rt.SetParent(card, false);
    rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
    rt.pivot = new Vector2(0.5f, 0.5f);
    rt.anchoredPosition = new Vector2(64f, 4f); // 카드 윗변에 걸친다
    rt.sizeDelta = new Vector2(144f, 60f);

    var t = go.GetComponent<TextMeshProUGUI>();
    t.font = font;
    t.fontSize = 48;
    t.text = "new!";
    t.color = accent;
    t.alignment = TextAlignmentOptions.Center;
    t.textWrappingMode = TextWrappingModes.NoWrap;
    t.raycastTarget = false;
    rt.SetAsLastSibling();
    go.SetActive(false);
    Dirty(t);

    cards.GetArrayElementAtIndex(i).FindPropertyRelative("newBadge").objectReferenceValue = t;
    made++;
}
so.ApplyModifiedPropertiesWithoutUndo();

var scene = view.gameObject.scene;
EditorSceneManager.MarkSceneDirty(scene);
bool saved = EditorSceneManager.SaveScene(scene);
return $"saved={saved} badges={made}";

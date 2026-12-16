// Edit Mode (#21): 웨딩케이크 배달 버튼 글자 위에 배달원 그림(ui_courier)을 두고, 모드별 점수 이름을 정한다.
// 먼저 python Tools/make_ui_sprites.py → SetupUiSprites.cs(ui_courier 임포트). 다시 실행해도 같은 결과가 된다.
// - 영업 "매출", 클래식 "혈당" (RuleSet.scoreName). 점수 패널·게임오버·모드 버튼·배달·주문 보상 글자가 이 이름을 쓴다
// - 씬에 저장된 보상 글자 형식도 새 기본값({1} = 점수 이름)으로 맞춘다
// - 버튼: 위쪽에 그림(44×32 도트 = 176×128), 아래에 글자. 그림 크기만큼 버튼을 키운다
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";
var log = new System.Text.StringBuilder();
void Dirty(Object o) { EditorUtility.SetDirty(o); PrefabUtility.RecordPrefabInstancePropertyModifications(o); }

void SetScoreName(string path, string value)
{
    var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<RuleSet>(path));
    so.FindProperty("scoreName").stringValue = value;
    so.ApplyModifiedPropertiesWithoutUndo();
}
SetScoreName("Assets/Settings/ShopRuleSet.asset", "매출");
SetScoreName("Assets/Settings/ClassicRuleSet.asset", "혈당");
AssetDatabase.SaveAssets();

var canvas = GameObject.Find("HUD").transform;
var delivery = canvas.GetComponent<DeliveryButtonView>();
var dso = new SerializedObject(delivery);
dso.FindProperty("rewardWithHeart").stringValue = "{1} +{0} + 하트 1";
dso.FindProperty("rewardScoreOnly").stringValue = "{1} +{0}";

var orders = canvas.GetComponent<OrderCardsView>();
var oso = new SerializedObject(orders);
oso.FindProperty("rewardFormat").stringValue = "{1} +{0}";
oso.ApplyModifiedPropertiesWithoutUndo();

var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/ui_courier.png");
if (sprite == null) return "ui_courier 스프라이트 없음";
const float dot = 4f;
var iconSize = new Vector2(sprite.rect.width * dot, sprite.rect.height * dot);
const float iconTop = 12f, iconGap = 0f;

var button = (RectTransform)canvas.Find("DeliveryButton");
var label = (RectTransform)button.Find("Label");
var old = button.Find("Icon");
float baseHeight = button.sizeDelta.y;
if (old != null) { baseHeight -= iconTop + iconSize.y + iconGap; Object.DestroyImmediate(old.gameObject); }
var go = new GameObject("Icon", typeof(RectTransform), typeof(Image));
go.layer = button.gameObject.layer;
var icon = (RectTransform)go.transform;
icon.SetParent(button, false);
icon.SetSiblingIndex(0);
icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 1f);
icon.pivot = new Vector2(0.5f, 1f);
icon.anchoredPosition = new Vector2(0f, -iconTop);
icon.sizeDelta = iconSize;
var img = go.GetComponent<Image>();
img.sprite = sprite; img.raycastTarget = false;

float width = Mathf.Max(button.sizeDelta.x, Mathf.Ceil((iconSize.x + 48f) / 4f) * 4f);
button.sizeDelta = new Vector2(width, baseHeight + iconTop + iconSize.y + iconGap); Dirty(button);
// 글자는 그림 아래 남은 앞면 (아래 외곽선+턱 3도트 = 12, 위는 그림 끝)
label.offsetMax = new Vector2(-12f, -(iconTop + iconSize.y + iconGap)); Dirty(label);
dso.FindProperty("icon").objectReferenceValue = img;
dso.ApplyModifiedPropertiesWithoutUndo();
log.Append($"button {button.sizeDelta}, icon {iconSize}; ");

var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
return log.ToString();

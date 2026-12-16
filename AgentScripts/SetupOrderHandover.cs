// Edit Mode (#24): 영업 모드 연출 다듬기. 다시 실행해도 같은 결과가 된다. 씬·사운드 카탈로그를 저장한다.
// - SoundPlayer가 OrderCardsView.OrderHandedOver를 듣도록 연결 (판매음·새 주문음을 조각이 카드에 다 담길 때에 맞춤)
// - 판매 완료음을 코인 소리(sfx_coin)로, 영업 시작 문 종(sfx_shop-bell) 연결, 머지 음량 낮춤
// - 게임오버 패널의 영업 모드 문구 "영업 종료"
// - 좌상단 점수(매출) 글자 앞 별 (HUD/ScoreIcon, ui_star). 영업 모드에서만 보이고 점수 글자를 그만큼 민다 (Hud)
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
if (EditorApplication.isPlaying) return "Edit Mode에서만 실행";
var view = Object.FindFirstObjectByType<OrderCardsView>(FindObjectsInactive.Include);
var player = Object.FindFirstObjectByType<SoundPlayer>(FindObjectsInactive.Include);
var hud = Object.FindFirstObjectByType<Hud>(FindObjectsInactive.Include);
if (view == null || player == null || hud == null) return "OrderCardsView·SoundPlayer·Hud 중 없음";

// 소리
AssetDatabase.Refresh();
AudioClip ImportSfx(string name)
{
    string path = $"Assets/Audio/Sfx/{name}.wav";
    var importer = (AudioImporter)AssetImporter.GetAtPath(path);
    if (importer == null) return null;
    var sample = importer.defaultSampleSettings;
    sample.loadType = AudioClipLoadType.DecompressOnLoad;
    sample.compressionFormat = AudioCompressionFormat.PCM;
    importer.defaultSampleSettings = sample;
    importer.forceToMono = true;
    importer.SaveAndReimport();
    return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
}
var coin = ImportSfx("sfx_coin");
var bell = ImportSfx("sfx_shop-bell");
if (coin == null || bell == null) return "sfx_coin·sfx_shop-bell 없음 (python Tools/chip-sfx/generate.py)";

var pso = new SerializedObject(player);
pso.FindProperty("orderCards").objectReferenceValue = view;
pso.ApplyModifiedPropertiesWithoutUndo();
var catalog = (SoundCatalog)pso.FindProperty("catalog").objectReferenceValue;
var cso = new SerializedObject(catalog);
cso.FindProperty("sold.clip").objectReferenceValue = coin;
cso.FindProperty("shopBell.clip").objectReferenceValue = bell;
cso.FindProperty("merge.volume").floatValue = 0.5f;
cso.ApplyModifiedPropertiesWithoutUndo();
EditorUtility.SetDirty(catalog);
AssetDatabase.SaveAssets();

// 문구·별
var hso = new SerializedObject(hud);
hso.FindProperty("closedMessage").stringValue = "영업 종료";
var scoreText = (TMPro.TMP_Text)hso.FindProperty("scoreText").objectReferenceValue;
var textRect = scoreText.rectTransform;
var parent = textRect.parent;
var old = parent.Find("ScoreIcon");
if (old != null) Object.DestroyImmediate(old.gameObject);
var go = new GameObject("ScoreIcon", typeof(RectTransform), typeof(Image));
var rect = (RectTransform)go.transform;
rect.SetParent(parent, false);
rect.SetSiblingIndex(textRect.GetSiblingIndex() + 1);
rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
const float size = 44f; // ui_star 11도트 × 4단위 (주문 카드 별과 같은 크기)
rect.sizeDelta = new Vector2(size, size);
// 점수 글자 원래 자리에 두고, 글자 줄 높이 가운데에 맞춘다.
float lineHeight = scoreText.GetPreferredValues("매출 0").y;
rect.anchoredPosition = new Vector2(textRect.anchoredPosition.x, textRect.anchoredPosition.y - Mathf.Round((lineHeight - size) * 0.5f));
var image = go.GetComponent<Image>();
image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/ui_star.png");
image.raycastTarget = false;
image.enabled = false;
hso.FindProperty("scoreIcon").objectReferenceValue = image;
hso.FindProperty("scoreIconGap").floatValue = 12f;
hso.ApplyModifiedPropertiesWithoutUndo();

var scene = view.gameObject.scene;
EditorSceneManager.MarkSceneDirty(scene);
bool saved = EditorSceneManager.SaveScene(scene);
return $"saved={saved} coin={coin.length:0.00}s bell={bell.length:0.00}s star at {rect.anchoredPosition} line={lineHeight:0}";

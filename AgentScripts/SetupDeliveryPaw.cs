// Edit Mode (#46): 웨딩케이크 배달 연출용 흰 강아지 앞발(DeliveryPaw, ui_paw)을 HUD에 만들고 DeliveryButtonView에 연결한다.
// - 앞발: Sliced 이미지(위 92도트가 발, 아래 다리는 세로로 늘어남), 도트 하나 = 4단위(UI 도트와 같음) → 너비 280. 피벗은 위 가운데(발톱 끝),
//   앵커는 캔버스 가운데(뷰가 캔버스 로컬 좌표를 그대로 anchoredPosition으로 쓴다). 클릭은 받지 않고, 평소에는 꺼 둔다.
// - 그리는 순서: 배달 버튼 바로 앞(아래) → 점수·하트·판 위에, 버튼 밑으로 들어가 보인다.
// - 배달 버튼에 RectMask2D: 배달원이 버튼 안에서만 슝 빠져나가 보이게.
// - 멍멍 소리: Tools/chip-sfx/generate.py의 sfx_dog-bark.wav를 SoundCatalog.dogBark에 넣고, SoundPlayer.delivery에 이 뷰를 연결한다.
// 다시 실행해도 같은 결과가 된다. 먼저 python Tools/make_ui_sprites.py → SetupUiSprites.cs (ui_paw 임포트).
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";
void Dirty(Object o) { EditorUtility.SetDirty(o); PrefabUtility.RecordPrefabInstancePropertyModifications(o); }

var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/ui_paw.png");
if (sprite == null) return "ui_paw 스프라이트 없음";

var view = Object.FindFirstObjectByType<DeliveryButtonView>(FindObjectsInactive.Include);
var so = new SerializedObject(view);
var button = (Button)so.FindProperty("button").objectReferenceValue;
var canvas = button.GetComponentInParent<Canvas>(true).transform;
var cam = (Camera)new SerializedObject(Object.FindFirstObjectByType<Hud>(FindObjectsInactive.Include)).FindProperty("worldCamera").objectReferenceValue;

var old = canvas.Find("DeliveryPaw");
if (old != null) Object.DestroyImmediate(old.gameObject);
var go = new GameObject("DeliveryPaw", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
go.layer = canvas.gameObject.layer;
var rt = (RectTransform)go.transform;
rt.SetParent(canvas, false);
rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
rt.pivot = new Vector2(0.5f, 1f);
const float unitsPerDot = 4f;
rt.sizeDelta = new Vector2(sprite.rect.width * unitsPerDot, sprite.rect.height * unitsPerDot);
var img = go.GetComponent<Image>();
img.sprite = sprite;
img.type = Image.Type.Sliced;
img.pixelsPerUnitMultiplier = 1f; // PPU 25 스프라이트 → 도트 하나 = 4단위
img.raycastTarget = false;
rt.SetSiblingIndex(button.transform.GetSiblingIndex());
go.SetActive(false);
Dirty(img);

if (button.GetComponent<RectMask2D>() == null) button.gameObject.AddComponent<RectMask2D>();
Dirty(button.gameObject);

so.FindProperty("paw").objectReferenceValue = rt;
so.FindProperty("worldCamera").objectReferenceValue = cam;
// 발톱 끝이 케이크 가운데를 조금 넘게: 발가락이 케이크 가까운 쪽을 덮어 잡고, 먼 쪽은 보인다.
so.FindProperty("gripReach").floatValue = 20f;
so.FindProperty("dragDuration").floatValue = 0.7f;
so.ApplyModifiedPropertiesWithoutUndo();

// 멍멍 소리
AssetDatabase.Refresh();
const string barkPath = "Assets/Audio/Sfx/sfx_dog-bark.wav";
var importer = (AudioImporter)AssetImporter.GetAtPath(barkPath);
if (importer == null) return "sfx_dog-bark.wav 없음 (python Tools/chip-sfx/generate.py)";
var sample = importer.defaultSampleSettings;
sample.loadType = AudioClipLoadType.DecompressOnLoad;
sample.compressionFormat = AudioCompressionFormat.PCM;
importer.defaultSampleSettings = sample;
importer.forceToMono = true;
importer.SaveAndReimport();
var player = Object.FindFirstObjectByType<SoundPlayer>(FindObjectsInactive.Include);
var pso = new SerializedObject(player);
pso.FindProperty("delivery").objectReferenceValue = view;
pso.ApplyModifiedPropertiesWithoutUndo();
var catalog = (SoundCatalog)pso.FindProperty("catalog").objectReferenceValue;
var cso = new SerializedObject(catalog);
cso.FindProperty("dogBark.clip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(barkPath);
cso.ApplyModifiedPropertiesWithoutUndo();
AssetDatabase.SaveAssets();

var scene = view.gameObject.scene;
EditorSceneManager.MarkSceneDirty(scene);
bool saved = EditorSceneManager.SaveScene(scene);
return $"saved={saved} paw size={rt.sizeDelta} sibling={rt.GetSiblingIndex()} button sibling={button.transform.GetSiblingIndex()} cam={(cam != null ? cam.name : "none")}";

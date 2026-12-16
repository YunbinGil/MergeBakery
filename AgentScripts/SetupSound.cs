// Edit Mode (#22): Tools/chip-sfx/generate.py로 만든 Assets/Audio의 WAV를 가져와 SoundCatalog 에셋에 연결하고,
// 씬에 SoundPlayer를 만들어 GameManager·Dropper·카탈로그·자기 소리가 있는 버튼(silentButtons)을 연결한 뒤 씬을 저장한다.
// 다시 실행하면 SoundPlayer 오브젝트를 지우고 새로 만든다. 카탈로그 에셋은 클립만 다시 연결한다.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";

AssetDatabase.Refresh();

AudioClip Clip(string name)
{
    string path = name.StartsWith("bgm_") ? "Assets/Audio/Bgm/" + name + ".ogg" : "Assets/Audio/Sfx/" + name + ".wav";
    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    if (clip == null) throw new System.Exception("클립 없음: " + name);
    return clip;
}

// 가져오기 설정: 효과음은 메모리에 풀어 두고 바로 재생, BGM은 Vorbis 스트리밍.
foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
{
    var path = AssetDatabase.GUIDToAssetPath(guid);
    var importer = (AudioImporter)AssetImporter.GetAtPath(path);
    bool isBgm = path.StartsWith("Assets/Audio/Bgm/");
    var settings = importer.defaultSampleSettings;
    settings.loadType = isBgm ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
    settings.compressionFormat = isBgm ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
    settings.quality = 0.7f;
    importer.defaultSampleSettings = settings;
    importer.forceToMono = !isBgm;
    importer.loadInBackground = isBgm;
    importer.SaveAndReimport();
}

const string catalogPath = "Assets/Settings/SoundCatalog.asset";
var catalog = AssetDatabase.LoadAssetAtPath<SoundCatalog>(catalogPath);
if (catalog == null)
{
    catalog = ScriptableObject.CreateInstance<SoundCatalog>();
    AssetDatabase.CreateAsset(catalog, catalogPath);
}

catalog.drop.clip = Clip("sfx_drop");
catalog.drop.layer = Clip("tmp_drop-layer");
catalog.impact.clip = Clip("sfx_impact");
catalog.impact.volume = 1.5f;          // 짧은 소리라 드롭·UI 단계 음량에서 묻히지 않게
catalog.impactMinVolume = 0.45f;
catalog.merge.clip = Clip("sfx_merge");
catalog.merge.layer = Clip("tmp_merge-layer");
catalog.weddingFanfare.clip = Clip("sfx_wedding-fanfare");
catalog.deadLineWarning.clip = Clip("sfx_deadline-warning");
catalog.whipCream.clip = Clip("tmp_whip-cream");
catalog.ovenDing.clip = Clip("tmp_oven-ding");
var puffs = new List<SoundCatalog.Sfx>();
for (int i = 0; i < 4; i++)
    puffs.Add(new SoundCatalog.Sfx { clip = Clip("sfx_bake-puff-" + i), priority = SoundCatalog.Priority.Merge });
catalog.bakePuff = puffs.ToArray();
catalog.bakePuffFirstTier = 3;
catalog.doughPie.clip = Clip("sfx_dough-pie");
catalog.newOrder.clip = Clip("sfx_new-order");
catalog.orderHurry.clip = Clip("sfx_order-hurry");
catalog.sellStart.clip = Clip("sfx_sell-start");
catalog.sellCancel.clip = Clip("sfx_sell-cancel");
catalog.pieceSelect.clip = Clip("sfx_piece-select");
catalog.pieceDeselect.clip = Clip("sfx_piece-deselect");
catalog.sellReady.clip = Clip("sfx_sell-ready");
catalog.sold.clip = Clip("tmp_sold");
catalog.heartLost.clip = Clip("sfx_heart-lost");
catalog.heartGained.clip = Clip("sfx_heart-gained");
catalog.delivered.clip = Clip("tmp_delivered");
catalog.gameOver.clip = Clip("sfx_game-over");
catalog.shopClosed.clip = Clip("sfx_shop-closed");
catalog.newRecord.clip = Clip("sfx_new-record");
catalog.button.clip = Clip("sfx_button");
catalog.pauseOpen.clip = Clip("sfx_pause-open");
catalog.pauseClose.clip = Clip("sfx_pause-close");
// BGM: 메뉴 곡, 플레이 곡 (영업은 같은 곡을 shopBgmPitch로 빠르게)
catalog.menuBgm = Clip("bgm_menu");
catalog.classicBgm = Clip("bgm_play");
catalog.shopBgm = Clip("bgm_play");
EditorUtility.SetDirty(catalog);
AssetDatabase.SaveAssets();

// 씬 연결
var game = Object.FindFirstObjectByType<GameManager>();
var dropper = Object.FindFirstObjectByType<Dropper>();
if (game == null || dropper == null) return "GameManager·Dropper 없음";

var old = GameObject.Find("SoundPlayer");
if (old != null) Object.DestroyImmediate(old);
var go = new GameObject("SoundPlayer");
var player = go.AddComponent<SoundPlayer>();

// 자기 소리가 따로 있는 버튼: 주문 카드·판매(판매 소리), 배달(배달 소리), 일시정지·계속하기(일시정지 소리).
var silent = new List<Button>();
var orders = Object.FindFirstObjectByType<OrderCardsView>(FindObjectsInactive.Include);
if (orders != null)
{
    var cards = new SerializedObject(orders).FindProperty("cards");
    for (int i = 0; i < cards.arraySize; i++)
    {
        var card = cards.GetArrayElementAtIndex(i);
        if (card.FindPropertyRelative("button").objectReferenceValue is Button b) silent.Add(b);
        if (card.FindPropertyRelative("sellButton").objectReferenceValue is Button s) silent.Add(s);
    }
}
var delivery = Object.FindFirstObjectByType<DeliveryButtonView>(FindObjectsInactive.Include);
if (delivery != null && new SerializedObject(delivery).FindProperty("button").objectReferenceValue is Button db) silent.Add(db);
var pause = Object.FindFirstObjectByType<PauseView>(FindObjectsInactive.Include);
if (pause != null)
{
    var pso = new SerializedObject(pause);
    if (pso.FindProperty("pauseButton").objectReferenceValue is Button pb) silent.Add(pb);
    if (pso.FindProperty("resumeButton").objectReferenceValue is Button rb) silent.Add(rb);
}

var so = new SerializedObject(player);
so.FindProperty("game").objectReferenceValue = game;
so.FindProperty("dropper").objectReferenceValue = dropper;
so.FindProperty("catalog").objectReferenceValue = catalog;
var silentProp = so.FindProperty("silentButtons");
silentProp.arraySize = silent.Count;
for (int i = 0; i < silent.Count; i++) silentProp.GetArrayElementAtIndex(i).objectReferenceValue = silent[i];
so.ApplyModifiedPropertiesWithoutUndo();

bool hasListener = Object.FindFirstObjectByType<AudioListener>() != null;
var scene = EditorSceneManager.GetActiveScene();
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
return $"SoundCatalog 연결, SoundPlayer 생성 (silentButtons {silent.Count}개), AudioListener {(hasListener ? "있음" : "없음!")}";

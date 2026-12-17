// Edit Mode (#26): 화면 비율 대응. HUD CanvasScaler를 Expand(기준 1920×1080)로 바꾸고,
// 배경 둘레 나무 타일(bg_countertop_tile_above·_below)을 배경과 같은 설정으로 임포트하고,
// Main Camera에 CameraFit을 붙여 WorldBackground·타일을 연결하고, 타이틀 그림에 TitleBackgroundFit을 붙인 뒤 씬을 저장한다.
// 다시 실행해도 같은 결과.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";
AssetDatabase.Refresh();

var bgRenderer = GameObject.Find("WorldBackground").GetComponent<SpriteRenderer>();
var bgImporter = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(bgRenderer.sprite));
Sprite ImportTile(string path)
{
    var imp = (TextureImporter)AssetImporter.GetAtPath(path);
    var settings = new TextureImporterSettings();
    bgImporter.ReadTextureSettings(settings);
    imp.SetTextureSettings(settings);
    imp.textureCompression = bgImporter.textureCompression;
    imp.SaveAndReimport();
    return AssetDatabase.LoadAssetAtPath<Sprite>(path);
}
var tileAbove = ImportTile("Assets/Sprites/Backgrounds/bg_countertop_tile_above.png");
var tileBelow = ImportTile("Assets/Sprites/Backgrounds/bg_countertop_tile_below.png");

var hud = GameObject.Find("HUD");
var scaler = hud.GetComponent<CanvasScaler>();
Undo.RecordObject(scaler, "Aspect fit");
scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
scaler.referenceResolution = new Vector2(1920, 1080);
scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
EditorUtility.SetDirty(scaler);

var cam = Camera.main;
var fit = cam.GetComponent<CameraFit>();
if (fit == null) fit = Undo.AddComponent<CameraFit>(cam.gameObject);
var so = new SerializedObject(fit);
so.FindProperty("baseOrthographicSize").floatValue = 6f;
so.FindProperty("baseAspect").floatValue = 16f / 9f;
so.FindProperty("background").objectReferenceValue = bgRenderer;
so.FindProperty("tileAbove").objectReferenceValue = tileAbove;
so.FindProperty("tileBelow").objectReferenceValue = tileBelow;
so.ApplyModifiedProperties();
cam.orthographicSize = 6f;
Undo.RecordObject(bgRenderer.transform, "Aspect fit");
bgRenderer.transform.localScale = Vector3.one;

var title = hud.transform.Find("Title");
var titleBg = title.Find("Background").gameObject;
var titleFit = titleBg.GetComponent<TitleBackgroundFit>();
if (titleFit == null) titleFit = Undo.AddComponent<TitleBackgroundFit>(titleBg);
var tso = new SerializedObject(titleFit);
tso.FindProperty("letterbox").objectReferenceValue = title.GetComponent<Image>();
tso.ApplyModifiedProperties();

var bg = bgRenderer;
var scene = cam.gameObject.scene;
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
return $"scaler={scaler.screenMatchMode} fit={fit != null} titleFit={titleFit != null} tiles={tileAbove.rect.size}/{tileAbove.pixelsPerUnit} bg={bg.sprite.rect.size} ppu={bg.sprite.pixelsPerUnit} bounds={bg.bounds.size}";

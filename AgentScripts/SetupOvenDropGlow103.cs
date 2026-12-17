// Edit Mode (#103): 조각을 집고 있는 동안 오븐 둘레를 빨갛게 깜빡이는 드롭 안내 발광 준비.
// - Assets/Sprites/Events/oven_outline.png (python Tools/make_oven_outline.py) 임포트: Point, 무압축, PPU 22.5, 가운데 피벗 (오븐 그림과 같게)
// - 문 열림: Assets/Sprites/Events/oven_open_1·2.png (python Tools/make_event_sprites.py)를 같은 설정으로 임포트해 OvenView.doorOpenFrames에 연결
// - Oven/Visual/Body 아래 DropGlow(SpriteRenderer, Sprite-Unlit-Default, Body 바로 뒤 정렬, 꺼 둠)를 만들고
//   OvenView.dropGlow·glowConfig(PieceTierConfig)에 연결. 다시 실행하면 DropGlow를 지우고 새로 만든다
using UnityEditor;
using UnityEngine;
if (EditorApplication.isPlaying) return "Edit Mode에서만 실행";
AssetDatabase.Refresh();
Sprite Import(string path)
{
    var ti = (TextureImporter)AssetImporter.GetAtPath(path);
    if (ti == null) return null;
    ti.textureType = TextureImporterType.Sprite;
    ti.spriteImportMode = SpriteImportMode.Single;
    ti.spritePixelsPerUnit = 22.5f;
    ti.filterMode = FilterMode.Point;
    ti.textureCompression = TextureImporterCompression.Uncompressed;
    ti.mipmapEnabled = false;
    ti.alphaIsTransparency = true;
    ti.wrapMode = TextureWrapMode.Clamp;
    var s = new TextureImporterSettings();
    ti.ReadTextureSettings(s);
    s.spriteMeshType = SpriteMeshType.FullRect;
    s.spriteAlignment = (int)SpriteAlignment.Center;
    ti.SetTextureSettings(s);
    ti.SaveAndReimport();
    return AssetDatabase.LoadAssetAtPath<Sprite>(path);
}
var sprite = Import("Assets/Sprites/Events/oven_outline.png");
if (sprite == null) return "oven_outline.png 없음 (python Tools/make_oven_outline.py)";
var open1 = Import("Assets/Sprites/Events/oven_open_1.png");
var open2 = Import("Assets/Sprites/Events/oven_open_2.png");
if (open1 == null || open2 == null) return "oven_open_1/2.png 없음 (python Tools/make_event_sprites.py)";

var oven = Object.FindFirstObjectByType<OvenView>(FindObjectsInactive.Include);
var config = AssetDatabase.LoadAssetAtPath<PieceTierConfig>("Assets/Settings/PieceTierConfig.asset");
if (oven == null || config == null) return "OvenView 또는 PieceTierConfig 없음";
var so = new SerializedObject(oven);
var body = so.FindProperty("body").objectReferenceValue as SpriteRenderer;
if (body == null) return "OvenView.body 없음";
if (sprite.rect.width != body.sprite.rect.width + 8 || sprite.rect.height != body.sprite.rect.height + 8)
    return $"외곽선 크기 {sprite.rect.size}가 오븐 {body.sprite.rect.size}보다 사방 4도트 크지 않음";

var old = body.transform.Find("DropGlow");
if (old != null) Object.DestroyImmediate(old.gameObject);
var go = new GameObject("DropGlow", typeof(SpriteRenderer));
go.layer = body.gameObject.layer;
go.transform.SetParent(body.transform, false);
var sr = go.GetComponent<SpriteRenderer>();
sr.sprite = sprite;
sr.sharedMaterial = body.sharedMaterial;
sr.sortingLayerID = body.sortingLayerID;
sr.sortingOrder = body.sortingOrder - 1;
sr.enabled = false;

so.FindProperty("dropGlow").objectReferenceValue = sr;
so.FindProperty("glowConfig").objectReferenceValue = config;
var frames = so.FindProperty("doorOpenFrames");
frames.arraySize = 2;
frames.GetArrayElementAtIndex(0).objectReferenceValue = open1;
frames.GetArrayElementAtIndex(1).objectReferenceValue = open2;
so.ApplyModifiedPropertiesWithoutUndo();
EditorUtility.SetDirty(oven);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(oven.gameObject.scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(oven.gameObject.scene);
return "DropGlow·문 열림 연결 완료";

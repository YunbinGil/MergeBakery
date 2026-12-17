// Edit Mode (#27): 손맛 설정.
// 1) Piece 프리팹의 SpriteRenderer를 자식 Visual로 옮긴다 (머지 반응이 그림만 키우게). 이미 옮겼으면 건너뛴다.
// 2) Main Camera에 CameraShake를 붙이고 GameManager를 연결한다.
// 3) 씬에 DropGuide 오브젝트(SpriteRenderer, 재질은 현재 조각 미리보기와 같게)를 만들고 Dropper를 연결한다.
// 다시 실행하면 CameraShake·DropGuide를 지우고 새로 만든다. 끝나면 씬을 저장한다.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";

var log = new System.Collections.Generic.List<string>();

// 1) Piece 프리팹
const string prefabPath = "Assets/Prefabs/Piece.prefab";
var root = PrefabUtility.LoadPrefabContents(prefabPath);
try
{
    var rootRenderer = root.GetComponent<SpriteRenderer>();
    if (rootRenderer != null)
    {
        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        var childRenderer = visual.AddComponent<SpriteRenderer>();
        EditorUtility.CopySerialized(rootRenderer, childRenderer);
        Object.DestroyImmediate(rootRenderer);
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        log.Add("Piece 프리팹: SpriteRenderer → Visual 자식");
    }
    else log.Add("Piece 프리팹: 이미 Visual 자식 있음");
}
finally
{
    PrefabUtility.UnloadPrefabContents(root);
}

var game = Object.FindFirstObjectByType<GameManager>();
var dropper = Object.FindFirstObjectByType<Dropper>();
if (game == null || dropper == null) return "GameManager·Dropper 없음";

// 2) 카메라 흔들림
var cam = Camera.main;
if (cam == null) return "Main Camera 없음";
var oldShake = cam.GetComponent<CameraShake>();
if (oldShake != null) Object.DestroyImmediate(oldShake);
var shake = cam.gameObject.AddComponent<CameraShake>();
var shakeSo = new SerializedObject(shake);
shakeSo.FindProperty("game").objectReferenceValue = game;
shakeSo.ApplyModifiedPropertiesWithoutUndo();
log.Add("Main Camera에 CameraShake");

// 3) 드롭 가이드선
var old = GameObject.Find("DropGuide");
if (old != null) Object.DestroyImmediate(old);
var preview = new SerializedObject(dropper).FindProperty("currentPreview").objectReferenceValue as SpriteRenderer;
var go = new GameObject("DropGuide");
if (preview != null && preview.transform.parent != null) go.transform.SetParent(preview.transform.parent, false);
var renderer = go.AddComponent<SpriteRenderer>();
if (preview != null) renderer.sharedMaterial = preview.sharedMaterial;
renderer.enabled = false;
var guide = go.AddComponent<DropGuide>();
var guideSo = new SerializedObject(guide);
guideSo.FindProperty("dropper").objectReferenceValue = dropper;
guideSo.ApplyModifiedPropertiesWithoutUndo();
log.Add($"DropGuide 생성 (부모 {(go.transform.parent != null ? go.transform.parent.name : "-")})");

var scene = EditorSceneManager.GetActiveScene();
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
return string.Join("\n", log);

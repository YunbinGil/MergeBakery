// Edit Mode (#103): 예열 게이지의 한계 표시(중간선, Mark)를 씬에서 지운다. 더는 쓰지 않는다.
using UnityEditor;
using UnityEngine;
if (EditorApplication.isPlaying) return "Edit Mode에서만 실행";
var oven = Object.FindFirstObjectByType<OvenView>(FindObjectsInactive.Include);
if (oven == null) return "OvenView 없음";
var so = new SerializedObject(oven);
var mark = so.FindProperty("gaugeMark").objectReferenceValue as SpriteRenderer;
if (mark == null) return "Mark 이미 없음";
Object.DestroyImmediate(mark.gameObject);
so.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(oven.gameObject.scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(oven.gameObject.scene);
return "Mark 삭제";

// Edit Mode: PieceTierConfig의 비어 있는 단계 sprite에 기본 원(2D Sprite 패키지의 Circle)을 넣고 저장한다.
// 이미 sprite가 있는 단계는 건드리지 않는다. 반지름·색·점수는 바꾸지 않는다.
using UnityEditor;
using UnityEngine;
const string ConfigPath = "Assets/Settings/PieceTierConfig.asset";
const string CirclePath = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Circle.png";
var config = AssetDatabase.LoadAssetAtPath<PieceTierConfig>(ConfigPath);
var circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
if (config == null || circle == null) return $"missing config={config} circle={circle}";

var so = new SerializedObject(config);
var tiers = so.FindProperty("tiers");
int filled = 0;
for (int i = 0; i < tiers.arraySize; i++)
{
    var sprite = tiers.GetArrayElementAtIndex(i).FindPropertyRelative("sprite");
    if (sprite.objectReferenceValue != null) continue;
    sprite.objectReferenceValue = circle;
    filled++;
}
so.ApplyModifiedPropertiesWithoutUndo();
EditorUtility.SetDirty(config);
AssetDatabase.SaveAssetIfDirty(config);
return $"filled {filled}/{tiers.arraySize}";

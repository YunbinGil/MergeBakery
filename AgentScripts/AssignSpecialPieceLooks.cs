// Edit Mode: PieceTierConfig의 특수 조각(휘핑크림·반죽) 이름·스프라이트·색과 휘핑크림 크기 단계를 넣고 저장한다.
// 스프라이트는 기본 원(2D Sprite 패키지의 Circle). 휘핑크림 크기는 마카롱(단계 2) — docs/game-design.md.
// 단계 데이터(tiers)는 건드리지 않는다.
using UnityEditor;
using UnityEngine;
const string ConfigPath = "Assets/Settings/PieceTierConfig.asset";
const string CirclePath = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Circle.png";
var config = AssetDatabase.LoadAssetAtPath<PieceTierConfig>(ConfigPath);
var circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
if (config == null || circle == null) return $"missing config={config} circle={circle}";

var so = new SerializedObject(config);
void SetLook(string prop, string name, Color tint)
{
    var look = so.FindProperty(prop);
    look.FindPropertyRelative("name").stringValue = name;
    look.FindPropertyRelative("sprite").objectReferenceValue = circle;
    look.FindPropertyRelative("tint").colorValue = tint;
}
SetLook("whipCream", "휘핑크림", new Color(1f, 1f, 1f, 1f));          // 흰색: 갈색 계열 품목과 섞이지 않게
SetLook("dough", "반죽", new Color(0.96f, 0.88f, 0.70f, 1f));         // 연한 크림색 반죽
so.FindProperty("whipCreamSizeTier").intValue = 2;
so.ApplyModifiedPropertiesWithoutUndo();
EditorUtility.SetDirty(config);
AssetDatabase.SaveAssetIfDirty(config);
return $"whip={config.NameOf(DropSpec.WhipCream)} r={config.RadiusOf(DropSpec.WhipCream)}, " +
       $"dough={config.NameOf(DropSpec.Dough)} r={config.RadiusOf(DropSpec.Dough)}";

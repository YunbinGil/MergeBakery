// Edit Mode: PieceTierConfig를 베이커리 9단계 사다리로 맞춘다 (docs/game-design.md "단계 사다리").
// 단계 0~8의 반지름·스프라이트·색·점수는 그대로 두고, 그 위 단계는 지운다. 이름을 넣고 드롭 가능 단계 수를 4로 둔다.
// 이미 9단계면 이름과 드롭 가능 단계 수만 다시 맞춘다.
using UnityEditor;
using UnityEngine;
const string ConfigPath = "Assets/Settings/PieceTierConfig.asset";
string[] names = { "스프링클", "초코칩", "마카롱", "쿠키", "도넛", "머핀", "파이", "홀케이크", "웨딩케이크" };
const int Droppable = 4;

var config = AssetDatabase.LoadAssetAtPath<PieceTierConfig>(ConfigPath);
if (config == null) return $"missing {ConfigPath}";

var so = new SerializedObject(config);
var tiers = so.FindProperty("tiers");
int before = tiers.arraySize;
if (before < names.Length) return $"only {before} tiers, need {names.Length}";

tiers.arraySize = names.Length;
for (int i = 0; i < names.Length; i++)
    tiers.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue = names[i];
so.FindProperty("droppableTierCount").intValue = Droppable;

so.ApplyModifiedPropertiesWithoutUndo();
EditorUtility.SetDirty(config);
AssetDatabase.SaveAssetIfDirty(config);
return $"tiers {before} -> {config.TierCount}, droppable {config.DroppableTierCount}";

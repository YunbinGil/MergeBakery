// Edit Mode (#64): 룰지 4장(영업 모드 · 휘핑크림과 배달)에 매장 문 닫기 항목을 4번째로 넣는다. 씬은 건드리지 않는다.
// 먼저: Play Mode에서 AgentScripts/Shot64_CloseShop.cs → close.png 캡처 → python Tools/make_rulebook_captures.py <캡처 폴더>.
// 항목 문구·동그라미 자리는 AgentScripts/SetupRulebook55.cs의 항목 데이터와 같게 둔다 (전체를 다시 만들 때 그쪽이 기준).
// 다시 실행해도 같은 항목을 덮어쓴다.
using UnityEditor;
using UnityEngine;
if (EditorApplication.isPlaying) return "Edit Mode에서만 실행";

const string Pic = "Assets/Sprites/Rulebook/rule_shop_close.png";
var crop = new RectInt(1320, 900, 440, 152);
AssetDatabase.ImportAsset(Pic);
var ti = (TextureImporter)AssetImporter.GetAtPath(Pic);
if (ti == null) return $"{Pic} 없음: python Tools/make_rulebook_captures.py 먼저";
ti.textureType = TextureImporterType.Sprite;
ti.spriteImportMode = SpriteImportMode.Single;
ti.spritePixelsPerUnit = 100;
ti.filterMode = FilterMode.Point;
ti.textureCompression = TextureImporterCompression.Uncompressed;
ti.mipmapEnabled = false;
ti.alphaIsTransparency = true;
ti.wrapMode = TextureWrapMode.Clamp;
ti.SaveAndReimport();
var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Pic);
if (sprite.texture.width != crop.width || sprite.texture.height != crop.height) return $"그림 크기 {sprite.texture.width}x{sprite.texture.height} ≠ 상자 {crop.size}";

// 화면 좌표(왼쪽 위 기준 px) 상자 → 그림 안 비율 (왼쪽 아래 0)
Rect M(float x0, float y0, float x1, float y1)
    => Rect.MinMaxRect((x0 - crop.x) / crop.width, 1f - (y1 - crop.y) / crop.height, (x1 - crop.x) / crop.width, 1f - (y0 - crop.y) / crop.height);

var content = AssetDatabase.LoadAssetAtPath<RulebookContent>("Assets/Settings/Rulebook.asset");
var so = new SerializedObject(content);
var pages = so.FindProperty("pages");
var page = pages.GetArrayElementAtIndex(pages.arraySize - 1);
if (page.FindPropertyRelative("title").stringValue != "영업 모드 · 휘핑크림과 배달") return "마지막 장이 휘핑크림과 배달 장이 아님";
var items = page.FindPropertyRelative("items");
if (items.arraySize < 3) return $"항목 {items.arraySize}개: 3개(휘핑크림·웨딩케이크·배달) 뒤에 넣는다";
items.arraySize = 4;
var it = items.GetArrayElementAtIndex(3);
it.FindPropertyRelative("headline").stringValue = "영업은 언제든 끝낼 수 있다.";
it.FindPropertyRelative("body").stringValue = "일시정지하면 오른쪽 아래에 <link>매장 문 닫기</link>\n버튼이 보인다. 마감하면 지금 매출 그대로 최고 매출에 남는다.";
it.FindPropertyRelative("picture").objectReferenceValue = sprite;
it.FindPropertyRelative("pictureScale").floatValue = 0.75f;
it.FindPropertyRelative("pictureLeft").boolValue = false;
var marks = it.FindPropertyRelative("pictureMarks");
marks.arraySize = 1;
marks.GetArrayElementAtIndex(0).rectValue = M(1336, 916, 1744, 1036);
it.FindPropertyRelative("arrow").boolValue = true;
so.ApplyModifiedPropertiesWithoutUndo();
EditorUtility.SetDirty(content);
AssetDatabase.SaveAssets();
return $"items={items.arraySize} mark={marks.GetArrayElementAtIndex(0).rectValue}";

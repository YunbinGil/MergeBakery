// Edit Mode (#23): 파티클 재질(Assets/Settings/ParticleFx.mat)과 설정 에셋(Assets/Settings/ParticleFx.asset)을 만들어 값을 채우고,
// 씬에 ParticleFx 오브젝트를 만들어 GameManager·설정·재질을 연결한 뒤 씬을 저장한다.
// 다시 실행하면 ParticleFx 오브젝트를 지우고 새로 만들고, 에셋 값은 다시 채운다. 색은 docs/art-style-guide.md "파티클".
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";

Color Hex(string hex, float alpha = 1f)
{
    ColorUtility.TryParseHtmlString("#" + hex, out var c);
    c.a = alpha;
    return c;
}
Color[] Colors(params string[] hexes) => System.Array.ConvertAll(hexes, h => Hex(h));
ParticleFxConfig.Burst Burst(int count, float speedMin, float speedMax, float dotsMin, float dotsMax,
    float lifeMin, float lifeMax, float gravity, float spawnRadius, float upBias) => new ParticleFxConfig.Burst
{
    count = count,
    speed = new Vector2(speedMin, speedMax),
    dots = new Vector2(dotsMin, dotsMax),
    lifetime = new Vector2(lifeMin, lifeMax),
    gravity = gravity,
    spawnRadius = spawnRadius,
    upBias = upBias,
};

// 재질: 정점 색을 그대로 쓰는 URP 2D 스프라이트 Unlit. 흰 도트 텍스처는 ParticleFx가 실행 중에 만든다.
const string materialPath = "Assets/Settings/ParticleFx.mat";
var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
if (shader == null) return "Sprite-Unlit-Default 셰이더 없음";
var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
if (material == null)
{
    material = new Material(shader);
    AssetDatabase.CreateAsset(material, materialPath);
}
material.shader = shader;
EditorUtility.SetDirty(material);

const string configPath = "Assets/Settings/ParticleFx.asset";
var config = AssetDatabase.LoadAssetAtPath<ParticleFxConfig>(configPath);
if (config == null)
{
    config = ScriptableObject.CreateInstance<ParticleFxConfig>();
    AssetDatabase.CreateAsset(config, configPath);
}

var so = new SerializedObject(config);
void SetBurst(string field, ParticleFxConfig.Burst b) => so.FindProperty(field).boxedValue = b;
void SetColors(SerializedProperty prop, Color[] colors)
{
    prop.arraySize = colors.Length;
    for (int i = 0; i < colors.Length; i++) prop.GetArrayElementAtIndex(i).colorValue = colors[i];
}

so.FindProperty("dotUnits").floatValue = 1f / 22.5f;
so.FindProperty("sortingOrder").intValue = 10;

//                           개수  속도         도트       수명         중력  시작 반지름  위쪽 치우침
SetBurst("mergeSmallest", Burst(8, 1.2f, 2.2f, 1f, 2f, 0.25f, 0.40f, 0.6f, 0.7f, 0.3f));
SetBurst("mergeLargest", Burst(28, 2.5f, 4.5f, 2f, 3f, 0.45f, 0.70f, 0.8f, 0.8f, 0.3f));
SetBurst("weddingBurst", Burst(60, 3.5f, 6.5f, 2f, 4f, 0.80f, 1.30f, 0.7f, 0.7f, 0.5f));
SetBurst("weddingSparkle", Burst(24, 0.4f, 1.2f, 1f, 2f, 0.60f, 1.00f, -0.1f, 1.1f, 0f));
SetBurst("bakeCrumbs", Burst(14, 1.5f, 3.0f, 1f, 2f, 0.30f, 0.50f, 0.9f, 0.8f, 0.6f));
SetBurst("bakeSteam", Burst(10, 0.4f, 0.9f, 2f, 3f, 0.50f, 0.80f, -0.15f, 0.5f, 1f));

// 단계별 색: 기준 이미지에서 뽑은 몸통·보조색·하이라이트(·그림자) (art-style-guide "단계별 조각 색")
var tiers = new (string name, string[] hex)[]
{
    ("스프링클", new[] { "F5E06E", "F16886", "9BC4B0", "FFFFFF" }),
    ("초코칩", new[] { "7F432E", "9F6145", "54271D" }),
    ("마카롱", new[] { "FDB5BB", "9BC4B0", "F3EACF" }),
    ("쿠키", new[] { "EBB164", "7E3E25", "EEB970" }),
    ("도넛", new[] { "F597A1", "CC773F", "FEB4B7" }),
    ("머핀", new[] { "D8934E", "E2C291", "864123" }),
    ("파이", new[] { "E3984D", "8E2829", "F7D49A" }),
    ("홀케이크", new[] { "E88F8E", "7C2E27", "D56365", "FCC1C0" }),
    ("웨딩케이크", new[] { "F1DCC8", "FCF7E7", "D8BAA7" }),
};
var tierProp = so.FindProperty("tierColors");
tierProp.arraySize = tiers.Length;
for (int i = 0; i < tiers.Length; i++)
{
    var element = tierProp.GetArrayElementAtIndex(i);
    element.FindPropertyRelative("name").stringValue = tiers[i].name;
    SetColors(element.FindPropertyRelative("colors"), Colors(tiers[i].hex));
}

// 웨딩케이크: 아이보리 + 꽃 색(분홍·노랑·민트) + 보상 금색, 반짝이는 흰색·금색
SetColors(so.FindProperty("weddingColors"), Colors("F1DCC8", "FCF7E7", "F16886", "F5E06E", "9BC4B0", "F0B23A"));
SetColors(so.FindProperty("sparkleColors"), Colors("FFFFFF", "F0B23A", "FCF7E7"));
// 김: 휘핑크림 하이라이트·크림 색, 반투명
SetColors(so.FindProperty("steamColors"), new[] { Hex("FDFCF7", 0.8f), Hex("F1E6D4", 0.8f) });
so.ApplyModifiedPropertiesWithoutUndo();
EditorUtility.SetDirty(config);
AssetDatabase.SaveAssets();

var game = Object.FindFirstObjectByType<GameManager>();
if (game == null) return "GameManager 없음";
var old = GameObject.Find("ParticleFx");
if (old != null) Object.DestroyImmediate(old);
var go = new GameObject("ParticleFx");
var fx = go.AddComponent<ParticleFx>();
var fxSo = new SerializedObject(fx);
fxSo.FindProperty("game").objectReferenceValue = game;
fxSo.FindProperty("config").objectReferenceValue = config;
fxSo.FindProperty("material").objectReferenceValue = material;
fxSo.ApplyModifiedPropertiesWithoutUndo();

var scene = EditorSceneManager.GetActiveScene();
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
return $"ParticleFx 생성, 설정·재질 연결 ({scene.path})";

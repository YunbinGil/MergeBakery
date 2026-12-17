// Edit Mode (#84): 실행 중에 만들던 고정 개수 오브젝트를 씬에 미리 만들어 두고 실행 중에는 켜고 끄기만 하게 한다.
// - HeartsView: 하트 칸 (룰셋 최대 하트 수 중 가장 큰 값만큼)
// - OrderCardsView: 카드마다 CanvasGroup, new! 그림자 글자
// - ParticleFx: 파티클 시스템 다섯 개. 도트 텍스처는 흰 1×1 PNG 에셋(Assets/Sprites/FX/particle_dot.png)으로 만들어 재질에 넣는다.
// 다시 실행해도 같은 결과 (지우고 다시 만들거나 있는 것을 다시 맞춘다). 씬(Assets/Scenes/Game.unity)을 저장한다.
// 사용: unity command script.eval --file AgentScripts/SetupPrebuiltUi84.cs
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";

const string scenePath = "Assets/Scenes/Game.unity";
var scene = EditorSceneManager.GetActiveScene();
if (scene.path != scenePath) scene = EditorSceneManager.OpenScene(scenePath);

// 도트 텍스처 에셋
const string dotPath = "Assets/Sprites/FX/particle_dot.png";
if (!File.Exists(dotPath))
{
    Directory.CreateDirectory(Path.GetDirectoryName(dotPath));
    var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
    tex.SetPixel(0, 0, Color.white);
    tex.Apply();
    File.WriteAllBytes(dotPath, tex.EncodeToPNG());
    Object.DestroyImmediate(tex);
    AssetDatabase.ImportAsset(dotPath);
}
var importer = (TextureImporter)AssetImporter.GetAtPath(dotPath);
importer.textureType = TextureImporterType.Default;
importer.filterMode = FilterMode.Point;
importer.wrapMode = TextureWrapMode.Clamp;
importer.mipmapEnabled = false;
importer.alphaIsTransparency = true;
importer.textureCompression = TextureImporterCompression.Uncompressed;
importer.SaveAndReimport();
var dot = AssetDatabase.LoadAssetAtPath<Texture2D>(dotPath);

var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/ParticleFx.mat");
if (material == null) return "ParticleFx.mat 없음";
material.mainTexture = dot;
EditorUtility.SetDirty(material);
AssetDatabase.SaveAssets();

var hearts = Object.FindFirstObjectByType<HeartsView>(FindObjectsInactive.Include);
var orders = Object.FindFirstObjectByType<OrderCardsView>(FindObjectsInactive.Include);
var fx = Object.FindFirstObjectByType<ParticleFx>(FindObjectsInactive.Include);
if (hearts == null || orders == null || fx == null) return "HeartsView·OrderCardsView·ParticleFx 중 없는 것이 있음";

string r1 = hearts.RebuildHearts();
string r2 = orders.RebuildCardParts();
string r3 = fx.RebuildSystems();

EditorSceneManager.MarkSceneDirty(scene);
bool saved = EditorSceneManager.SaveScene(scene);
return $"{r1} / {r2} / {r3} / 도트 {dot != null} / 저장 {saved}";

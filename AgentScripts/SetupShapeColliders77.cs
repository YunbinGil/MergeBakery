// Edit Mode (#77): 머핀·파이·케이크·반죽 스프라이트에 알파의 볼록 껍질(convex hull) Physics Shape를 넣고,
// PieceTierConfig에서 이 넷과 웨딩케이크(#48, 윤곽은 SetupWeddingCakePhysicsShape.cs)의 shapeCollider를 켠다.
// 볼록 껍질은 불투명 픽셀의 네 모서리를 모두 감싸므로 그림 밖으로 나가지 않고, 오목한 곳이 없어 쌓일 때 끼지 않는다.
// 계단 꼭짓점이 많으므로 넓이가 가장 작은 삼각형을 이루는 꼭짓점부터 지워(Visvalingam) MaxVerts개 이하로 줄인다.
// 꼭짓점을 지우면 껍질이 안쪽으로만 줄어 여전히 볼록하다. 좌표는 스프라이트 가운데가 원점인 픽셀 단위.
// 사용: unity command script.eval --file AgentScripts/SetupShapeColliders77.cs
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

const int MaxVerts = 24;          // 이보다 많으면 계속 지운다
const float MinKeepArea = 0.5f;   // 이보다 작은 삼각형(픽셀²)의 꼭짓점은 개수와 상관없이 지운다
const string dir = "Assets/Sprites/PiecesLowRes/";
var hullSprites = new[] { "5muffin", "6pie", "7cake", "dough" };
var shapeTierSprites = new HashSet<string> { "5muffin", "6pie", "7cake", "8weddingCake" };

List<Vector2> Hull(List<Vector2> pts)
{
    pts = pts.Distinct().OrderBy(p => p.x).ThenBy(p => p.y).ToList();
    float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
    var lower = new List<Vector2>();
    foreach (var p in pts)
    {
        while (lower.Count >= 2 && Cross(lower[^2], lower[^1], p) <= 0) lower.RemoveAt(lower.Count - 1);
        lower.Add(p);
    }
    var upper = new List<Vector2>();
    for (int i = pts.Count - 1; i >= 0; i--)
    {
        var p = pts[i];
        while (upper.Count >= 2 && Cross(upper[^2], upper[^1], p) <= 0) upper.RemoveAt(upper.Count - 1);
        upper.Add(p);
    }
    lower.RemoveAt(lower.Count - 1);
    upper.RemoveAt(upper.Count - 1);
    lower.AddRange(upper);
    return lower; // 시계 반대 방향
}

float TriArea(Vector2 a, Vector2 b, Vector2 c) => Mathf.Abs((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)) * 0.5f;

List<Vector2> Reduce(List<Vector2> hull)
{
    var h = new List<Vector2>(hull);
    while (h.Count > 3)
    {
        int best = -1;
        float bestArea = float.MaxValue;
        for (int i = 0; i < h.Count; i++)
        {
            float a = TriArea(h[(i - 1 + h.Count) % h.Count], h[i], h[(i + 1) % h.Count]);
            if (a < bestArea) { bestArea = a; best = i; }
        }
        if (h.Count <= MaxVerts && bestArea >= MinKeepArea) break;
        h.RemoveAt(best);
    }
    return h;
}

var log = new System.Text.StringBuilder();
foreach (var name in hullSprites)
{
    string path = dir + name + ".png";
    var tex = new Texture2D(2, 2);
    tex.LoadImage(File.ReadAllBytes(path));
    int w = tex.width, h = tex.height;
    float cx = w * 0.5f, cy = h * 0.5f;
    var corners = new List<Vector2>();
    for (int y = 0; y < tex.height; y++)
    for (int x = 0; x < tex.width; x++)
    {
        if (tex.GetPixel(x, y).a < 0.5f) continue;
        corners.Add(new Vector2(x - cx, y - cy));
        corners.Add(new Vector2(x + 1 - cx, y - cy));
        corners.Add(new Vector2(x - cx, y + 1 - cy));
        corners.Add(new Vector2(x + 1 - cx, y + 1 - cy));
    }
    Object.DestroyImmediate(tex);
    var hull = Hull(corners);
    var outline = Reduce(hull).ToArray();

    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
    var factory = new SpriteDataProviderFactories();
    factory.Init();
    var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
    provider.InitSpriteEditorDataProvider();
    var rect = provider.GetSpriteRects()[0];
    provider.GetDataProvider<ISpritePhysicsOutlineDataProvider>()
        .SetOutlines(rect.spriteID, new List<Vector2[]> { outline });
    provider.Apply();
    importer.SaveAndReimport();

    log.Append($"{name} {w}x{h} hull={hull.Count} -> {outline.Length}: ")
       .Append(string.Join(" ", outline.Select(p => $"({p.x:0.#},{p.y:0.#})"))).Append("\n");
}

// PieceTierConfig: 모양 콜라이더를 쓰는 단계·반죽 표시
var config = AssetDatabase.LoadAssetAtPath<PieceTierConfig>("Assets/Settings/PieceTierConfig.asset");
var so = new SerializedObject(config);
var tiers = so.FindProperty("tiers");
for (int i = 0; i < tiers.arraySize; i++)
{
    var t = tiers.GetArrayElementAtIndex(i);
    var sprite = t.FindPropertyRelative("sprite").objectReferenceValue as Sprite;
    bool on = sprite != null && shapeTierSprites.Contains(sprite.name);
    t.FindPropertyRelative("shapeCollider").boolValue = on;
    log.Append($"tier{i} {sprite?.name} shape={on}; ");
}
so.FindProperty("dough").FindPropertyRelative("shapeCollider").boolValue = true;
so.FindProperty("whipCream").FindPropertyRelative("shapeCollider").boolValue = false;
so.ApplyModifiedPropertiesWithoutUndo();
AssetDatabase.SaveAssets();
return log.ToString();

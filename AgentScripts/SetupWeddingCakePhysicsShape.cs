// Edit Mode (#48): 웨딩케이크 스프라이트(8weddingCake, 55×55px)에 층 모양을 따르는 Physics Shape를 넣는다.
// 알파로 자동 생성되는 모양은 사다리꼴에 가까워 윗층 옆 빈 공간이 크게 남으므로, 픽셀 테두리를 따라 직접 그린 윤곽을 쓴다.
// 좌표는 스프라이트 가운데가 원점인 픽셀 단위 (가장자리 = ±27.5). 왼쪽 위에서 아래로 내려가며 적고 좌우 대칭으로 닫는다.
// 사용: unity command script.eval --file AgentScripts/SetupWeddingCakePhysicsShape.cs
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

const string path = "Assets/Sprites/PiecesLowRes/8weddingCake.png";
var left = new[]
{
    new Vector2(-3.5f, 27.5f),   // 꼭대기 장식
    new Vector2(-7.5f, 24.5f),   // 윗층
    new Vector2(-10.5f, 13.5f),  // 윗층 아랫단
    new Vector2(-10.5f, 9.5f),
    new Vector2(-14.5f, 6.5f),   // 가운데층
    new Vector2(-14.5f, 0.5f),
    new Vector2(-19.5f, -2.5f),  // 아래층
    new Vector2(-22.5f, -12.5f),
    new Vector2(-22.5f, -20.5f),
    new Vector2(-14.5f, -24.5f), // 접시
    new Vector2(-5.5f, -27.5f),
};
// 시계 반대 방향: 왼쪽을 위→아래, 오른쪽을 아래→위
var outline = left.Concat(left.Reverse().Select(p => new Vector2(-p.x, p.y))).ToArray();

var importer = (TextureImporter)AssetImporter.GetAtPath(path);
var factory = new SpriteDataProviderFactories();
factory.Init();
var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
provider.InitSpriteEditorDataProvider();
var rect = provider.GetSpriteRects()[0];
var physics = provider.GetDataProvider<ISpritePhysicsOutlineDataProvider>();
physics.SetOutlines(rect.spriteID, new List<Vector2[]> { outline });
provider.Apply();
importer.SaveAndReimport();

var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
var pts = new List<Vector2>();
sprite.GetPhysicsShape(0, pts);
return $"shapes={sprite.GetPhysicsShapeCount()} verts={pts.Count} " +
    string.Join(" ", pts.Select(p => $"({p.x * sprite.pixelsPerUnit:F1},{p.y * sprite.pixelsPerUnit:F1})"));

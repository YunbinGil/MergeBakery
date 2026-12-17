// Edit Mode (#15): Tools/make_ui_sprites.py가 만든 Assets/Sprites/UI/*.png 임포트 설정.
// 픽셀아트: Point 필터·무압축·밉맵 없음. Pixels Per Unit 25 → 1920×1080 캔버스에서 도트 하나 = 4단위.
// 9-slice 테두리(왼, 아래, 오른, 위 도트 수)는 생성기의 상자 모양에 맞춘다.
using UnityEditor;
using UnityEngine;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";
AssetDatabase.Refresh();
var borders = new System.Collections.Generic.Dictionary<string, Vector4>
{
    ["ui_panel"] = new Vector4(3, 4, 3, 3),
    ["ui_window"] = new Vector4(3, 4, 3, 3),
    ["ui_button_primary"] = new Vector4(3, 5, 3, 3),
    ["ui_button_primary_highlighted"] = new Vector4(3, 5, 3, 3),
    ["ui_button_primary_pressed"] = new Vector4(3, 3, 3, 5),
    ["ui_button_secondary"] = new Vector4(3, 5, 3, 3),
    ["ui_button_secondary_highlighted"] = new Vector4(3, 5, 3, 3),
    ["ui_button_secondary_pressed"] = new Vector4(3, 3, 3, 5),
    ["ui_button_disabled"] = new Vector4(3, 5, 3, 3),
    ["ui_gauge_frame"] = new Vector4(2, 2, 2, 2),
    ["ui_gauge_fill"] = Vector4.zero,
    ["ui_heart"] = Vector4.zero,
    ["ui_star"] = Vector4.zero,
    ["ui_courier"] = Vector4.zero,
    ["ui_check"] = Vector4.zero,
    // 앞발(#46): 위 92도트가 발, 아래는 모든 줄이 같은 다리라 세로로만 늘린다.
    ["ui_paw"] = new Vector4(0, 0, 0, 92),
    // 주문 목록 리본(#24): 늘리지 않고 그대로 쓴다.
    ["ui_ribbon"] = Vector4.zero,
    // 룰지(#55): 제목 리본은 가운데 띠만 가로로 늘린다. 차양은 가로로 반복(Tiled). 원형 버튼·아이콘은 늘리지 않는다.
    ["ui_ribbon_title"] = new Vector4(18, 0, 18, 0),
    ["ui_awning"] = Vector4.zero,
    ["ui_button_round"] = Vector4.zero,
    ["ui_button_round_highlighted"] = Vector4.zero,
    ["ui_button_round_pressed"] = Vector4.zero,
    ["ui_icon_close"] = Vector4.zero,
    ["ui_icon_arrow_left"] = Vector4.zero,
    ["ui_icon_arrow_right"] = Vector4.zero,
};
var log = new System.Text.StringBuilder();
foreach (var kv in borders)
{
    string path = $"Assets/Sprites/UI/{kv.Key}.png";
    var ti = (TextureImporter)AssetImporter.GetAtPath(path);
    if (ti == null) { log.Append($"없음 {path}; "); continue; }
    ti.textureType = TextureImporterType.Sprite;
    ti.spriteImportMode = SpriteImportMode.Single;
    ti.spritePixelsPerUnit = 25;
    ti.filterMode = FilterMode.Point;
    ti.textureCompression = TextureImporterCompression.Uncompressed;
    ti.mipmapEnabled = false;
    ti.alphaIsTransparency = true;
    ti.wrapMode = TextureWrapMode.Clamp;
    var s = new TextureImporterSettings();
    ti.ReadTextureSettings(s);
    s.spriteMeshType = SpriteMeshType.FullRect;
    s.spriteBorder = kv.Value;
    ti.SetTextureSettings(s);
    ti.SaveAndReimport();
    log.Append($"{kv.Key} ");
}
return log.ToString();

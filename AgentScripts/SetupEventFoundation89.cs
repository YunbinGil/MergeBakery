// Edit Mode (#89): 특수 이벤트 기반을 씬에 만든다. 다시 실행하면 지우고 다시 만든다 (같은 결과). Assets/Scenes/Game.unity를 저장한다.
// 먼저: python Tools/make_event_sprites.py, python Tools/chip-sfx/generate.py
// - 스프라이트 임포트: Assets/Sprites/Events/oven.png, oven_bubble.png (Point, PPU 22.5, 가운데 피벗)
// - 소리 임포트: sfx_event-*.wav 다섯 개 → SoundCatalog.alert*
// - 오븐 (월드, 판 오른쪽 옆): Oven(OvenView) / Visual / Body, SmokeNormal, SmokeBroken(파티클 시스템 미리 만듦), Bubble(+Icon, Label)
// - HUD: EventBanner(EventAnnouncer) / Shadow, Label (화면 중앙 큰 글씨), DragPaw (ui_paw, 앞발 드래그용)
// - PieceDrag (PieceDragController): 앞발 드래그 입력. Dropper.pieceDrag, SoundPlayer.announcer·pieceDrag 연결
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";
AssetDatabase.Refresh();

const string scenePath = "Assets/Scenes/Game.unity";
var scene = EditorSceneManager.GetActiveScene();
if (scene.path != scenePath) scene = EditorSceneManager.OpenScene(scenePath);

Sprite ImportSprite(string path)
{
    var ti = (TextureImporter)AssetImporter.GetAtPath(path);
    if (ti == null) return null;
    ti.textureType = TextureImporterType.Sprite;
    ti.spriteImportMode = SpriteImportMode.Single;
    ti.spritePixelsPerUnit = 22.5f;
    ti.filterMode = FilterMode.Point;
    ti.textureCompression = TextureImporterCompression.Uncompressed;
    ti.mipmapEnabled = false;
    ti.alphaIsTransparency = true;
    ti.wrapMode = TextureWrapMode.Clamp;
    var s = new TextureImporterSettings();
    ti.ReadTextureSettings(s);
    s.spriteMeshType = SpriteMeshType.FullRect;
    s.spriteAlignment = (int)SpriteAlignment.Center;
    ti.SetTextureSettings(s);
    ti.SaveAndReimport();
    return AssetDatabase.LoadAssetAtPath<Sprite>(path);
}

var ovenSprite = ImportSprite("Assets/Sprites/Events/oven.png");
var bubbleSprite = ImportSprite("Assets/Sprites/Events/oven_bubble.png");
if (ovenSprite == null || bubbleSprite == null) return "Assets/Sprites/Events의 그림 없음 (python Tools/make_event_sprites.py)";

var game = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
var dropper = Object.FindFirstObjectByType<Dropper>(FindObjectsInactive.Include);
var player = Object.FindFirstObjectByType<SoundPlayer>(FindObjectsInactive.Include);
var hud = Object.FindFirstObjectByType<Hud>(FindObjectsInactive.Include);
var camera = Camera.main;
var shake = camera.GetComponent<CameraShake>();
var canvas = GameObject.Find("HUD").transform;
var dropperSo = new SerializedObject(dropper);
var aimRef = dropperSo.FindProperty("aimAction").objectReferenceValue;
var dropRef = dropperSo.FindProperty("dropAction").objectReferenceValue;
var ink = new Color32(0x3B, 0x30, 0x30, 0xFF);
var log = new System.Text.StringBuilder();

// ── 소리 ──
var catalog = (SoundCatalog)new SerializedObject(player).FindProperty("catalog").objectReferenceValue;
var catalogSo = new SerializedObject(catalog);
foreach (var (field, file) in new[]
{
    ("alertWhipShower", "sfx_event-whip-shower"), ("alertOvenBroken", "sfx_event-oven-broken"),
    ("alertDoughShower", "sfx_event-dough-shower"), ("alertMouse", "sfx_event-mouse"),
    ("alertOvenRepaired", "sfx_event-oven-repaired"),
})
{
    string path = $"Assets/Audio/Sfx/{file}.wav";
    var importer = (AudioImporter)AssetImporter.GetAtPath(path);
    if (importer == null) return $"{file}.wav 없음 (python Tools/chip-sfx/generate.py)";
    var sample = importer.defaultSampleSettings;
    sample.loadType = AudioClipLoadType.DecompressOnLoad;
    sample.compressionFormat = AudioCompressionFormat.PCM;
    importer.defaultSampleSettings = sample;
    importer.forceToMono = true;
    importer.SaveAndReimport();
    catalogSo.FindProperty(field + ".clip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
}
catalogSo.ApplyModifiedPropertiesWithoutUndo();
EditorUtility.SetDirty(catalog);

// ── 오븐 (월드) ──
var oldOven = GameObject.Find("Oven");
if (oldOven != null) Object.DestroyImmediate(oldOven);
var particleMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/ParticleFx.mat");
var unlit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
if (particleMaterial == null || unlit == null) return "ParticleFx.mat 또는 Sprite-Unlit-Default 없음";

var ovenRoot = new GameObject("Oven");
ovenRoot.transform.position = new Vector3(6.4f, 1.9f, 0f);
var visual = new GameObject("Visual");
visual.transform.SetParent(ovenRoot.transform, false);

var bodyGo = new GameObject("Body", typeof(SpriteRenderer));
bodyGo.transform.SetParent(visual.transform, false);
var body = bodyGo.GetComponent<SpriteRenderer>();
body.sprite = ovenSprite;
body.sharedMaterial = unlit;
body.sortingOrder = 2;

ParticleSystem MakeSmoke(string name, Vector3 localPos, Color32 a, Color32 b, float rate, Vector2 size, Vector2 speed, Vector2 life)
{
    var go = new GameObject(name);
    go.transform.SetParent(visual.transform, false);
    go.transform.localPosition = localPos;
    go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // 콘이 위(+Y)로 향하게
    var ps = go.AddComponent<ParticleSystem>();
    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    const float dot = 1f / 22.5f;
    var main = ps.main;
    main.playOnAwake = false;
    main.loop = true;
    main.simulationSpace = ParticleSystemSimulationSpace.World;
    main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
    main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
    main.startSize = new ParticleSystem.MinMaxCurve(size.x * dot, size.y * dot);
    main.startRotation = 0f;
    main.startColor = new ParticleSystem.MinMaxGradient(a, b);
    main.gravityModifier = 0f;
    main.maxParticles = 60;
    var emission = ps.emission;
    emission.enabled = true;
    emission.rateOverTime = rate;
    var shape = ps.shape;
    shape.enabled = true;
    shape.shapeType = ParticleSystemShapeType.Cone;
    shape.angle = 10f;
    shape.radius = 0.1f;
    // 픽셀아트라 부드럽게 사라지지 않고 투명도가 계단으로 떨어진다.
    var fade = ps.colorOverLifetime;
    fade.enabled = true;
    var gradient = new Gradient { mode = GradientMode.Fixed };
    gradient.SetKeys(
        new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
        new[] { new GradientAlphaKey(0.9f, 0.5f), new GradientAlphaKey(0.55f, 0.8f), new GradientAlphaKey(0.25f, 1f) });
    fade.color = gradient;
    var r = go.GetComponent<ParticleSystemRenderer>();
    r.renderMode = ParticleSystemRenderMode.Billboard;
    r.sharedMaterial = particleMaterial;
    r.sortingOrder = 10;
    return ps;
}
// 굴뚝 입구는 그림 가운데 기준 (43.5 - 28, 32 - 0) / 22.5
var chimney = new Vector3(0.69f, 1.45f, 0f);
var normalSmoke = MakeSmoke("SmokeNormal", chimney, new Color32(0xFD, 0xFC, 0xF7, 0xFF), new Color32(0xF1, 0xE6, 0xD4, 0xFF),
    3f, new Vector2(2f, 3f), new Vector2(0.45f, 0.75f), new Vector2(1.6f, 2.4f));
var brokenSmoke = MakeSmoke("SmokeBroken", chimney, new Color32(0x3B, 0x30, 0x30, 0xFF), new Color32(0x54, 0x27, 0x1D, 0xFF),
    8f, new Vector2(3f, 4f), new Vector2(0.7f, 1.1f), new Vector2(2f, 3f));

var bubble = new GameObject("Bubble", typeof(SpriteRenderer));
bubble.transform.SetParent(visual.transform, false);
bubble.transform.localPosition = new Vector3(0f, 2.8f, 0f);
var bubbleSr = bubble.GetComponent<SpriteRenderer>();
bubbleSr.sprite = bubbleSprite;
bubbleSr.sharedMaterial = unlit;
bubbleSr.sortingOrder = 12;

var iconGo = new GameObject("Icon", typeof(SpriteRenderer));
iconGo.transform.SetParent(bubble.transform, false);
iconGo.transform.localPosition = new Vector3(0f, 0.18f, 0f);
var iconSr = iconGo.GetComponent<SpriteRenderer>();
iconSr.sharedMaterial = unlit;
iconSr.sortingOrder = 13;
iconSr.enabled = false;

var labelGo = new GameObject("Label", typeof(TextMeshPro));
labelGo.transform.SetParent(bubble.transform, false);
labelGo.transform.localPosition = new Vector3(0f, 0.2f, 0f);
var label = labelGo.GetComponent<TextMeshPro>();
label.text = "!";
label.fontSize = 10.667f;   // 글자 도트 하나 = 조각 도트 둘
label.fontStyle = FontStyles.Bold;
label.alignment = TextAlignmentOptions.Center;
label.color = ink;
label.rectTransform.sizeDelta = new Vector2(1.8f, 1f);
label.GetComponent<MeshRenderer>().sortingOrder = 13;

var ovenView = ovenRoot.AddComponent<OvenView>();
var oso = new SerializedObject(ovenView);
oso.FindProperty("game").objectReferenceValue = game;
oso.FindProperty("visual").objectReferenceValue = visual;
oso.FindProperty("body").objectReferenceValue = body;
oso.FindProperty("normalSmoke").objectReferenceValue = normalSmoke;
oso.FindProperty("brokenSmoke").objectReferenceValue = brokenSmoke;
oso.FindProperty("bubble").objectReferenceValue = bubble;
oso.FindProperty("bubbleIcon").objectReferenceValue = iconSr;
oso.FindProperty("bubbleLabel").objectReferenceValue = label;
oso.ApplyModifiedPropertiesWithoutUndo();
log.Append("오븐 ");

// ── HUD: 중앙 알림, 앞발 ──
foreach (var name in new[] { "EventBanner", "DragPaw" })
{
    var old = canvas.Find(name);
    if (old != null) Object.DestroyImmediate(old.gameObject);
}

var banner = new GameObject("EventBanner", typeof(RectTransform));
var bannerRt = (RectTransform)banner.transform;
bannerRt.SetParent(canvas, false);
bannerRt.anchorMin = bannerRt.anchorMax = new Vector2(0.5f, 0.5f);
bannerRt.sizeDelta = new Vector2(1600f, 220f);
bannerRt.anchoredPosition = new Vector2(0f, 120f);

TextMeshProUGUI MakeBannerText(string name, Vector2 offset, Color color)
{
    var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
    var rt = (RectTransform)go.transform;
    rt.SetParent(bannerRt, false);
    rt.anchorMin = Vector2.zero;
    rt.anchorMax = Vector2.one;
    rt.offsetMin = offset;
    rt.offsetMax = offset;
    var t = go.GetComponent<TextMeshProUGUI>();
    t.text = "";
    t.fontSize = 120;                       // Ramche는 12px 격자 → 12의 배수
    t.fontStyle = FontStyles.Bold;
    t.alignment = TextAlignmentOptions.Center;
    t.color = color;
    t.raycastTarget = false;
    t.textWrappingMode = TextWrappingModes.NoWrap;
    t.overflowMode = TextOverflowModes.Overflow;
    return t;
}
// 그림자는 같은 글자를 #3B3030으로 오른쪽 아래 도트 하나(4단위) 옮겨 뒤에 깐다.
var shadowText = MakeBannerText("Shadow", new Vector2(4f, -4f), ink);
var labelText = MakeBannerText("Label", Vector2.zero, Color.white);

// 가장 위 전환 덮개 바로 아래에 그린다.
var overlay = canvas.Find("TransitionOverlay");
bannerRt.SetSiblingIndex(overlay != null ? overlay.GetSiblingIndex() : canvas.childCount - 1);

var announcer = banner.AddComponent<EventAnnouncer>();
var aso = new SerializedObject(announcer);
aso.FindProperty("game").objectReferenceValue = game;
aso.FindProperty("cameraShake").objectReferenceValue = shake;
aso.FindProperty("label").objectReferenceValue = labelText;
aso.FindProperty("shadow").objectReferenceValue = shadowText;
var gold = new Color32(0xF0, 0xB2, 0x3A, 0xFF);
var danger = new Color32(0xC8, 0x55, 0x3D, 0xFF);
var mint = new Color32(0x6E, 0x9C, 0x8F, 0xFF);
var table = new (EventAlert alert, string text, Color32 color, float shakeDots, float seconds)[]
{
    (EventAlert.WhipShower, "휘핑 소나기!", gold, 0f, 0f),
    (EventAlert.OvenBroken, "오븐 고장!", danger, 3f, 0.3f),
    (EventAlert.DoughShower, "반죽이 쏟아져요!", danger, 3f, 0.35f),
    (EventAlert.MouseAppears, "생쥐다!", danger, 0f, 0f),
    (EventAlert.OvenRepaired, "오븐 수리 완료!", mint, 0f, 0f),
};
var entries = aso.FindProperty("entries");
entries.arraySize = table.Length;
for (int i = 0; i < table.Length; i++)
{
    var e = entries.GetArrayElementAtIndex(i);
    e.FindPropertyRelative("alert").enumValueIndex = (int)table[i].alert;
    e.FindPropertyRelative("text").stringValue = table[i].text;
    e.FindPropertyRelative("color").colorValue = table[i].color;
    e.FindPropertyRelative("shakeDots").floatValue = table[i].shakeDots;
    e.FindPropertyRelative("shakeSeconds").floatValue = table[i].seconds;
}
aso.ApplyModifiedPropertiesWithoutUndo();
log.Append("알림 ");

// 앞발: DeliveryPaw와 같은 그림·크기·피벗
var pawSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/ui_paw.png");
var pawGo = new GameObject("DragPaw", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
pawGo.layer = canvas.gameObject.layer;
var pawRt = (RectTransform)pawGo.transform;
pawRt.SetParent(canvas, false);
pawRt.anchorMin = pawRt.anchorMax = new Vector2(0.5f, 0.5f);
pawRt.pivot = new Vector2(0.5f, 1f);
pawRt.sizeDelta = new Vector2(pawSprite.rect.width * 4f, pawSprite.rect.height * 4f);
var pawImg = pawGo.GetComponent<Image>();
pawImg.sprite = pawSprite;
pawImg.type = Image.Type.Sliced;
pawImg.pixelsPerUnitMultiplier = 1f;
pawImg.raycastTarget = false;
pawRt.SetSiblingIndex(bannerRt.GetSiblingIndex()); // 알림 글씨 바로 아래
pawGo.SetActive(false);

// ── 앞발 드래그 입력 ──
var oldDrag = GameObject.Find("PieceDrag");
if (oldDrag != null) Object.DestroyImmediate(oldDrag);
var dragGo = new GameObject("PieceDrag");
var drag = dragGo.AddComponent<PieceDragController>();
var dso = new SerializedObject(drag);
dso.FindProperty("game").objectReferenceValue = game;
dso.FindProperty("oven").objectReferenceValue = ovenView;
dso.FindProperty("worldCamera").objectReferenceValue = camera;
dso.FindProperty("pointAction").objectReferenceValue = aimRef;
dso.FindProperty("clickAction").objectReferenceValue = dropRef;
dso.FindProperty("paw").objectReferenceValue = pawRt;
dso.ApplyModifiedPropertiesWithoutUndo();

dropperSo.FindProperty("pieceDrag").objectReferenceValue = drag;
dropperSo.ApplyModifiedPropertiesWithoutUndo();
var pso = new SerializedObject(player);
pso.FindProperty("announcer").objectReferenceValue = announcer;
pso.FindProperty("pieceDrag").objectReferenceValue = drag;
pso.ApplyModifiedPropertiesWithoutUndo();
log.Append("앞발 드래그 연결");

EditorUtility.SetDirty(dropper);
EditorUtility.SetDirty(player);
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
AssetDatabase.SaveAssets();
return log.ToString();

using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 실행: unity command script run --file AgentScripts/BuildScene.cs --entry BuildScene.All
// 여러 번 실행해도 같은 결과가 나오도록 기존 오브젝트를 지우고 다시 만든다. (에셋은 있으면 재사용)
// 경계선 게이지만 지금 씬에 추가: unity command script run --file AgentScripts/BuildScene.cs --entry BuildScene.AddDeadLineGauge
public static class BuildScene
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const string ConfigPath = "Assets/Settings/PieceTierConfig.asset";
    const string ControlsPath = "Assets/Settings/MergeDropControls.inputactions";
    const string PhysicsPath = "Assets/Settings/PiecePhysics.physicsMaterial2D";
    const string PrefabPath = "Assets/Prefabs/Piece.prefab";
    const string SpriteDir = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/";

    // 컨테이너 치수 (월드 단위). 안쪽 x: -3.5 ~ 3.5, 바닥 윗면 y: -5
    const float InnerHalfWidth = 3.5f;
    const float FloorTop = -5f;
    const float WallThickness = 0.5f;
    const float WallTop = 5f;
    const float DeadLineY = 3f;
    const float DropY = 4.3f;

    public static string All()
    {
        if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";

        var circle = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "Circle.png");
        var square = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "Square.png");

        // 단계 데이터는 에셋에만 있다. 빌더는 만들지 않고 연결만 한다.
        var config = AssetDatabase.LoadAssetAtPath<PieceTierConfig>(ConfigPath);
        if (!config) return ConfigPath + " 없음: 에셋을 먼저 만들고 단계 값을 채울 것";
        var physics = LoadOrCreate(PhysicsPath, () => new PhysicsMaterial2D("PiecePhysics") { friction = 0.2f, bounciness = 0.05f });
        var actions = BuildControls();
        var prefab = BuildPiecePrefab(circle, physics);

        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);

        foreach (var name in new[] { "Container", "Game", "HUD", "Pieces", "Previews" })
        {
            var old = GameObject.Find(name);
            if (old) Object.DestroyImmediate(old);
        }

        // 카메라
        var cam = Camera.main;
        cam.orthographic = true;
        cam.orthographicSize = 6f;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        cam.backgroundColor = new Color(0.12f, 0.13f, 0.16f);
        cam.clearFlags = CameraClearFlags.SolidColor;

        // 컨테이너
        var container = new GameObject("Container").transform;
        var wallColor = new Color(0.45f, 0.47f, 0.52f);
        float wallHeight = WallTop - (FloorTop - WallThickness);
        float wallCenterY = (WallTop + FloorTop - WallThickness) * 0.5f;
        float wallX = InnerHalfWidth + WallThickness * 0.5f;
        MakeBlock("Floor", container, square, wallColor, new Vector2(0f, FloorTop - WallThickness * 0.5f), new Vector2(InnerHalfWidth * 2f + WallThickness * 2f, WallThickness), true);
        MakeBlock("WallLeft", container, square, wallColor, new Vector2(-wallX, wallCenterY), new Vector2(WallThickness, wallHeight), true);
        MakeBlock("WallRight", container, square, wallColor, new Vector2(wallX, wallCenterY), new Vector2(WallThickness, wallHeight), true);
        var deadLine = MakeBlock("DeadLine", container, square, new Color(0.95f, 0.25f, 0.25f, 0.8f), new Vector2(0f, DeadLineY), new Vector2(InnerHalfWidth * 2f, 0.05f), false);

        var pieces = new GameObject("Pieces").transform;

        // 미리보기
        var previews = new GameObject("Previews").transform;
        var current = MakePreview("CurrentPreview", previews, circle, new Vector2(0f, DropY));
        var next = MakePreview("NextPreview", previews, circle, new Vector2(InnerHalfWidth + 2.2f, 3.6f));

        // HUD (uGUI, Screen Space Overlay)
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var hudGo = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        hudGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = hudGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        var scoreText = MakeText("ScoreText", hudGo.transform, font, "Score: 0", 56, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(600f, 80f));
        var nextLabel = MakeText("NextLabel", hudGo.transform, font, "NEXT", 40, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 60f));
        var nextName = MakeNextName(hudGo.transform, font);

        // 게임오버 패널보다 먼저 만들어 패널 아래에 그려지게 한다.
        var gauge = MakeDeadLineGauge(hudGo.transform, square);

        var gameOverPanel = new GameObject("GameOverPanel", typeof(RectTransform), typeof(Image));
        gameOverPanel.transform.SetParent(hudGo.transform, false);
        var panelRect = (RectTransform)gameOverPanel.transform;
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        var panelImage = gameOverPanel.GetComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.6f);
        panelImage.raycastTarget = false;
        MakeText("GameOverText", gameOverPanel.transform, font, "GAME OVER\n<size=48>Press R to restart</size>", 110, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, 400f));
        gameOverPanel.SetActive(false);

        // 게임 로직
        var gameGo = new GameObject("Game");
        var game = gameGo.AddComponent<GameManager>();
        var dropper = gameGo.AddComponent<Dropper>();
        var hud = gameGo.AddComponent<Hud>();

        Wire(game,
            ("config", config), ("piecePrefab", prefab.GetComponent<Piece>()), ("pieceRoot", pieces),
            ("deadLine", deadLine.transform));
        // Restart·Pause·Start 액션은 화면 흐름(ScreenFlow·TitleView, #20)이 쓴다. 연결은 AgentScripts/SetupScreenFlow.cs.
        Wire(dropper,
            ("game", game), ("worldCamera", cam), ("aimAction", RefFor(actions, "Aim")), ("dropAction", RefFor(actions, "Drop")),
            ("currentPreview", current), ("nextPreview", next));
        SetFloat(dropper, "minX", -InnerHalfWidth);
        SetFloat(dropper, "maxX", InnerHalfWidth);
        SetFloat(dropper, "dropY", DropY);
        Wire(hud,
            ("game", game), ("worldCamera", cam), ("scoreText", scoreText), ("nextLabel", nextLabel),
            ("nextPreview", next.transform), ("gameOverPanel", gameOverPanel),
            ("dropper", dropper), ("nextNameText", nextName));
        WireGauge(hud, gauge);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return "ok";
    }

    /// <summary>씬을 다시 만들지 않고, 지금 씬의 HUD에 경계선 게이지만 (다시) 만들어 Hud에 연결한다.</summary>
    public static string AddDeadLineGauge()
    {
        if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);

        var hudGo = GameObject.Find("HUD");
        var hud = Object.FindFirstObjectByType<Hud>();
        if (!hudGo || !hud) return "HUD 또는 Hud 컴포넌트 없음: BuildScene.All을 먼저 실행할 것";

        var old = hudGo.transform.Find("DeadLineGauge");
        if (old) Object.DestroyImmediate(old.gameObject);

        var square = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "Square.png");
        var gauge = MakeDeadLineGauge(hudGo.transform, square);
        var panel = hudGo.transform.Find("GameOverPanel");
        if (panel) gauge.root.SetSiblingIndex(panel.GetSiblingIndex());
        WireGauge(hud, gauge);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "ok";
    }

    /// <summary>씬을 다시 만들지 않고, 지금 씬의 HUD에 NEXT 품목 이름만 (다시) 만들어 Hud에 연결한다.</summary>
    public static string AddNextName()
    {
        if (EditorApplication.isPlaying) return "Play Mode에서는 실행하지 않음";
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);

        var hudGo = GameObject.Find("HUD");
        var hud = Object.FindFirstObjectByType<Hud>();
        var dropper = Object.FindFirstObjectByType<Dropper>();
        if (!hudGo || !hud || !dropper) return "HUD·Hud·Dropper 없음: BuildScene.All을 먼저 실행할 것";

        var old = hudGo.transform.Find("NextName");
        if (old) Object.DestroyImmediate(old.gameObject);

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var nextName = MakeNextName(hudGo.transform, font);
        // 게임오버 패널 아래에 그려지게 NEXT 라벨 바로 뒤에 둔다.
        var label = hudGo.transform.Find("NextLabel");
        if (label) nextName.transform.SetSiblingIndex(label.GetSiblingIndex() + 1);
        Wire(hud, ("dropper", dropper), ("nextNameText", nextName));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "ok";
    }

    // NEXT 미리보기 아래의 품목 이름. 글자는 Hud가 Dropper.NextChanged로, 위치는 매 프레임 미리보기에 맞춘다.
    static Text MakeNextName(Transform hud, Font font) =>
        MakeText("NextName", hud, font, "", 32, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 50f));

    // 경계선 위에 붙는 가로 게이지. 위치·너비는 Hud가 매 프레임 경계선에 맞춘다.
    static (RectTransform root, Image background, Image fill) MakeDeadLineGauge(Transform hud, Sprite square)
    {
        var root = new GameObject("DeadLineGauge", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(hud, false);
        var rt = (RectTransform)root.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(600f, 16f);
        var background = root.GetComponent<Image>();
        background.sprite = square;
        background.color = new Color(0f, 0f, 0f, 0.45f);
        background.raycastTarget = false;

        var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(root.transform, false);
        var fillRect = (RectTransform)fillGo.transform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        var fill = fillGo.GetComponent<Image>();
        fill.sprite = square;
        fill.color = new Color(0.95f, 0.25f, 0.25f, 0.9f);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 0f;
        fill.raycastTarget = false;

        root.SetActive(false);
        return (rt, background, fill);
    }

    static void WireGauge(Hud hud, (RectTransform root, Image background, Image fill) gauge) =>
        Wire(hud, ("deadLineGauge", gauge.root), ("deadLineGaugeBackground", gauge.background), ("deadLineGaugeFill", gauge.fill));

    static T LoadOrCreate<T>(string path, System.Func<T> create) where T : Object
    {
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing) return existing;
        EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
        var asset = create();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        var parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }

    static InputActionAsset BuildControls()
    {
        var asset = ScriptableObject.CreateInstance<InputActionAsset>();
        asset.name = "MergeDropControls";
        var map = asset.AddActionMap("Gameplay");
        map.AddAction("Aim", InputActionType.Value, "<Pointer>/position", expectedControlLayout: "Vector2");
        var drop = map.AddAction("Drop", InputActionType.Button, "<Mouse>/leftButton");
        drop.AddBinding("<Touchscreen>/primaryTouch/press");
        map.AddAction("Restart", InputActionType.Button, "<Keyboard>/r");
        map.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
        map.AddAction("Start", InputActionType.Button, "<Keyboard>/anyKey");

        File.WriteAllText(ControlsPath, asset.ToJson());
        Object.DestroyImmediate(asset);
        AssetDatabase.ImportAsset(ControlsPath, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
    }

    static InputActionReference RefFor(InputActionAsset asset, string actionName)
    {
        var refs = AssetDatabase.LoadAllAssetsAtPath(ControlsPath).OfType<InputActionReference>();
        return refs.First(r => r.action != null && r.action.name == actionName);
    }

    static GameObject BuildPiecePrefab(Sprite circle, PhysicsMaterial2D physics)
    {
        EnsureFolder("Assets/Prefabs");
        var go = new GameObject("Piece");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = circle;
        sr.sortingOrder = 1;
        var col = go.AddComponent<CircleCollider2D>();
        col.radius = circle.bounds.extents.x;
        col.sharedMaterial = physics;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.sharedMaterial = physics;
        go.AddComponent<Piece>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static SpriteRenderer MakeBlock(string name, Transform parent, Sprite square, Color color, Vector2 pos, Vector2 size, bool solid)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = new Vector3(size.x / square.bounds.size.x, size.y / square.bounds.size.y, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = square;
        sr.color = color;
        sr.sortingOrder = solid ? 0 : 2;
        if (solid) go.AddComponent<BoxCollider2D>();
        return sr;
    }

    static SpriteRenderer MakePreview(string name, Transform parent, Sprite circle, Vector2 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = circle;
        sr.sortingOrder = 3;
        return sr;
    }

    static Text MakeText(string name, Transform parent, Font font, string content, int size, TextAnchor align,
        Vector2 anchor, Vector2 anchoredPos, Vector2 rectSize)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = rectSize;
        var text = go.GetComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.alignment = align;
        text.color = Color.white;
        text.supportRichText = true;
        text.raycastTarget = false;
        return text;
    }

    static void Wire(Object target, params (string prop, Object value)[] fields)
    {
        var so = new SerializedObject(target);
        foreach (var (prop, value) in fields)
        {
            var p = so.FindProperty(prop);
            if (p == null) throw new System.Exception($"{target.GetType().Name}.{prop} 없음");
            p.objectReferenceValue = value;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetFloat(Object target, string prop, float value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(prop).floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}

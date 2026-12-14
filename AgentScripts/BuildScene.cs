using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 실행: unity command script run --file AgentScripts/BuildScene.cs --entry BuildScene.All
// 여러 번 실행해도 같은 결과가 나오도록 기존 오브젝트를 지우고 다시 만든다. (에셋은 있으면 재사용)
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
            ("deadLine", deadLine.transform), ("restartAction", RefFor(actions, "Restart")));
        Wire(dropper,
            ("game", game), ("worldCamera", cam), ("aimAction", RefFor(actions, "Aim")), ("dropAction", RefFor(actions, "Drop")),
            ("currentPreview", current), ("nextPreview", next));
        SetFloat(dropper, "minX", -InnerHalfWidth);
        SetFloat(dropper, "maxX", InnerHalfWidth);
        SetFloat(dropper, "dropY", DropY);
        Wire(hud,
            ("game", game), ("worldCamera", cam), ("scoreText", scoreText), ("nextLabel", nextLabel),
            ("nextPreview", next.transform), ("gameOverPanel", gameOverPanel));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return "ok";
    }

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

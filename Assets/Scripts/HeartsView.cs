using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 영업 모드 가게 평판: 하트 칸(최대 하트 수만큼)과 하트를 잃고 얻을 때의 피드백 (HUD 캔버스).
/// 잃은 하트는 커졌다가 흔들리며 빈 하트로 바뀌고, 화면 전체가 짧게 붉게 번쩍인다.
/// 회복한 하트(웨딩케이크 배달)는 하얗게 커졌다가 꽉 찬 하트로 돌아온다. 가게 평판이 꺼져 있으면 숨긴다.
/// </summary>
/// <remarks>
/// 하트 칸 묶음(heartRoot), 하트 칸(hearts), 번쩍임 이미지(flashOverlay)는 모두 씬에 미리 만들어 두고 켜고 끄기만 한다.
/// 하트 칸은 룰셋들의 최대 하트 수 중 가장 큰 값만큼 Edit Mode의 "하트 칸 다시 만들기"로 만든다 (#84).
/// 애니메이션은 unscaled 시간으로 돌아서 폐점(게임오버) 뒤에도 끝까지 보인다.
/// </remarks>
public class HeartsView : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [Tooltip("하트 칸들을 담는 묶음 (왼쪽부터 채움)")]
    [SerializeField] private RectTransform heartRoot;
    [Tooltip("하트를 잃을 때 번쩍이는 전체 화면 이미지 (클릭을 받지 않음)")]
    [SerializeField] private Image flashOverlay;

    [Tooltip("하트 칸 (왼쪽부터). \"하트 칸 다시 만들기\"로 만든다. 판의 최대 하트 수만큼만 켠다")]
    [SerializeField] private Image[] hearts = new Image[0];

    [Header("모양")]
    [Tooltip("하트 그림 (Assets/Sprites/UI/ui_heart). 흰 그림을 fullColor·emptyColor로 칠한다")]
    [SerializeField] private Sprite heartSpriteAsset;
    [SerializeField] private float heartSize = 64f;
    [SerializeField] private float spacing = 12f;
    [SerializeField] private Color fullColor = new Color(0.93f, 0.22f, 0.32f, 1f);
    [SerializeField] private Color emptyColor = new Color(1f, 1f, 1f, 0.2f);

    [Header("감소 피드백")]
    [Tooltip("잃은 하트가 커졌다가 흔들리며 빈 하트가 되는 시간(초)")]
    [SerializeField, Min(0.05f)] private float loseDuration = 0.6f;
    [Tooltip("잃은 하트가 가장 클 때의 배율")]
    [SerializeField, Min(1f)] private float losePunchScale = 1.5f;
    [Tooltip("흔들림 폭 (하트 크기 대비)")]
    [SerializeField, Range(0f, 1f)] private float loseShake = 0.15f;
    [SerializeField] private Color flashColor = new Color(0.9f, 0.1f, 0.1f, 0.35f);
    [SerializeField, Min(0.05f)] private float flashDuration = 0.4f;

    [Header("회복 피드백")]
    [Tooltip("회복한 하트가 커졌다가 꽉 찬 하트로 돌아오는 시간(초)")]
    [SerializeField, Min(0.05f)] private float gainDuration = 0.5f;
    [Tooltip("회복한 하트가 가장 클 때의 배율")]
    [SerializeField, Min(1f)] private float gainPunchScale = 1.4f;

    private int losingIndex = -1;
    private float loseElapsed;
    private int gainingIndex = -1;
    private float gainElapsed;
    private float flashElapsed;
    private bool warnedShortage;

    private void Awake()
    {
        flashOverlay.raycastTarget = false;
        flashOverlay.gameObject.SetActive(false);
        flashElapsed = flashDuration;
    }

    private void OnEnable()
    {
        game.HeartsChanged += OnHeartsChanged;
        game.HeartLost += OnHeartLost;
        game.HeartGained += OnHeartGained;
        game.StateChanged += OnStateChanged;
        Refresh();
    }

    private void OnDisable()
    {
        game.HeartsChanged -= OnHeartsChanged;
        game.HeartLost -= OnHeartLost;
        game.HeartGained -= OnHeartGained;
        game.StateChanged -= OnStateChanged;
    }

    private void OnHeartsChanged(int _) => Refresh();

    private void OnStateChanged(GameManager.GameState _) => Refresh();

    private void OnHeartLost(GameManager.HeartLossCause cause, int heartsLeft)
    {
        // 남은 하트 수가 곧 방금 잃은 칸의 번호 (왼쪽부터 채우므로).
        StopLoseAnimation();
        losingIndex = heartsLeft;
        loseElapsed = 0f;
        flashElapsed = 0f;
        flashOverlay.gameObject.SetActive(true);
        Refresh();
    }

    private void OnHeartGained(int hearts)
    {
        // 회복한 뒤 하트 수 - 1이 곧 방금 채운 칸의 번호. 같은 칸이 잃는 중이었으면 그 애니메이션을 끊는다.
        int index = hearts - 1;
        if (losingIndex == index) StopLoseAnimation();
        StopGainAnimation();
        gainingIndex = index;
        gainElapsed = 0f;
        Refresh();
    }

    private void Refresh()
    {
        bool visible = game.ReputationEnabled;
        if (heartRoot.gameObject.activeSelf != visible) heartRoot.gameObject.SetActive(visible);
        if (!visible)
        {
            StopLoseAnimation();
            StopGainAnimation();
            return;
        }

        int max = game.MaxHearts;
        if (max > hearts.Length && !warnedShortage)
        {
            warnedShortage = true;
            Debug.LogError($"HeartsView: 최대 하트 {max}개인데 하트 칸이 {hearts.Length}개뿐. \"하트 칸 다시 만들기\"를 실행할 것", this);
        }
        for (int i = 0; i < hearts.Length; i++)
        {
            bool used = i < max;
            if (hearts[i].gameObject.activeSelf != used) hearts[i].gameObject.SetActive(used);
            // 잃는 중인 칸은 애니메이션이 끝날 때까지 색을 애니메이션이 정한다.
            if (i != losingIndex && i != gainingIndex) hearts[i].color = i < game.Hearts ? fullColor : emptyColor;
        }
        // 재시작으로 하트가 다시 차면 잃는 애니메이션을 끊는다.
        if (losingIndex >= 0 && losingIndex < game.Hearts) StopLoseAnimation();
        // 다시 잃어 빈 칸이 되면 회복 애니메이션을 끊는다.
        if (gainingIndex >= game.Hearts) StopGainAnimation();
    }

    private void Update()
    {
        if (flashElapsed < flashDuration)
        {
            flashElapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(flashElapsed / flashDuration);
            var c = flashColor;
            c.a *= 1f - t;
            flashOverlay.color = c;
            if (t >= 1f) flashOverlay.gameObject.SetActive(false);
        }

        UpdateGainAnimation();

        if (losingIndex < 0 || losingIndex >= hearts.Length) return;
        loseElapsed += Time.unscaledDeltaTime;
        float p = Mathf.Clamp01(loseElapsed / loseDuration);
        var heart = (RectTransform)hearts[losingIndex].transform;

        // 앞 30%: 꽉 찬 하트가 커지며 하얗게 번쩍. 나머지: 흔들리며 원래 크기의 빈 하트로.
        float scale;
        Color color;
        if (p < 0.3f)
        {
            float a = p / 0.3f;
            scale = Mathf.Lerp(1f, losePunchScale, a);
            color = Color.Lerp(fullColor, Color.white, a);
        }
        else
        {
            float a = (p - 0.3f) / 0.7f;
            scale = Mathf.Lerp(losePunchScale, 1f, a);
            color = Color.Lerp(Color.white, emptyColor, a);
        }
        float shake = p < 1f ? Mathf.Sin(loseElapsed * 60f) * loseShake * heartSize * (1f - p) : 0f;
        heart.localScale = Vector3.one * scale;
        heart.anchoredPosition = SlotPosition(losingIndex) + new Vector2(shake, 0f);
        hearts[losingIndex].color = color;

        if (p >= 1f) StopLoseAnimation();
    }

    private void StopLoseAnimation()
    {
        if (losingIndex >= 0 && losingIndex < hearts.Length)
        {
            var heart = (RectTransform)hearts[losingIndex].transform;
            heart.localScale = Vector3.one;
            heart.anchoredPosition = SlotPosition(losingIndex);
            hearts[losingIndex].color = losingIndex < game.Hearts ? fullColor : emptyColor;
        }
        losingIndex = -1;
    }

    // 회복: 앞 40%는 빈 하트가 하얗게 커지고, 나머지는 원래 크기의 꽉 찬 하트로 돌아온다.
    private void UpdateGainAnimation()
    {
        if (gainingIndex < 0 || gainingIndex >= hearts.Length) return;
        gainElapsed += Time.unscaledDeltaTime;
        float p = Mathf.Clamp01(gainElapsed / gainDuration);
        float scale;
        Color color;
        if (p < 0.4f)
        {
            float a = p / 0.4f;
            scale = Mathf.Lerp(1f, gainPunchScale, a);
            color = Color.Lerp(emptyColor, Color.white, a);
        }
        else
        {
            float a = (p - 0.4f) / 0.6f;
            scale = Mathf.Lerp(gainPunchScale, 1f, a);
            color = Color.Lerp(Color.white, fullColor, a);
        }
        hearts[gainingIndex].transform.localScale = Vector3.one * scale;
        hearts[gainingIndex].color = color;
        if (p >= 1f) StopGainAnimation();
    }

    private void StopGainAnimation()
    {
        if (gainingIndex >= 0 && gainingIndex < hearts.Length)
        {
            hearts[gainingIndex].transform.localScale = Vector3.one;
            hearts[gainingIndex].color = gainingIndex < game.Hearts ? fullColor : emptyColor;
        }
        gainingIndex = -1;
    }

    private Vector2 SlotPosition(int index) =>
        new Vector2(index * (heartSize + spacing) + heartSize * 0.5f, -heartSize * 0.5f);

#if UNITY_EDITOR
    /// <summary>
    /// heartRoot 안의 하트 칸을 지우고, 룰셋 에셋들의 최대 하트 수 중 가장 큰 값만큼 다시 만들어 hearts에 연결한다 (Edit Mode 전용).
    /// 씬 저장은 부르는 쪽이 한다.
    /// </summary>
    [ContextMenu("하트 칸 다시 만들기")]
    public string RebuildHearts()
    {
        if (EditorApplication.isPlaying) return "Edit Mode에서만";
        if (heartRoot == null || heartSpriteAsset == null) return "heartRoot·하트 그림 연결이 비어 있음";

        int count = 1;
        foreach (var guid in AssetDatabase.FindAssets("t:RuleSet"))
        {
            var rules = AssetDatabase.LoadAssetAtPath<RuleSet>(AssetDatabase.GUIDToAssetPath(guid));
            if (rules != null) count = Mathf.Max(count, rules.MaxHearts);
        }

        Undo.RecordObject(this, "하트 칸 다시 만들기");
        for (int i = heartRoot.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(heartRoot.GetChild(i).gameObject);
        hearts = new Image[count];
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject($"Heart{i}", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "하트 칸 다시 만들기");
            go.layer = heartRoot.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(heartRoot, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(heartSize, heartSize);
            rt.anchoredPosition = SlotPosition(i);
            var image = go.GetComponent<Image>();
            image.sprite = heartSpriteAsset;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = fullColor;
            hearts[i] = image;
        }
        EditorUtility.SetDirty(this);
        return $"하트 칸 {count}개";
    }
#endif
}

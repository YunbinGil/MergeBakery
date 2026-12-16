using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 영업 모드 가게 평판: 하트 칸(최대 하트 수만큼)과 하트를 잃고 얻을 때의 피드백 (HUD 캔버스).
/// 잃은 하트는 커졌다가 흔들리며 빈 하트로 바뀌고, 화면 전체가 짧게 붉게 번쩍인다.
/// 회복한 하트(웨딩케이크 배달)는 하얗게 커졌다가 꽉 찬 하트로 돌아온다. 가게 평판이 꺼져 있으면 숨긴다.
/// </summary>
/// <remarks>
/// 하트 칸 묶음(heartRoot)과 번쩍임 이미지(flashOverlay)는 씬에 미리 만들어 두고, 하트 칸 하나하나는 코드에서 만든다.
/// 하트 스프라이트(픽셀아트)를 넣지 않으면 코드에서 흰 하트를 만든다. 애니메이션은 unscaled 시간으로 돌아서 폐점(게임오버) 뒤에도 끝까지 보인다.
/// </remarks>
public class HeartsView : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [Tooltip("하트 칸들을 담는 묶음 (왼쪽부터 채움)")]
    [SerializeField] private RectTransform heartRoot;
    [Tooltip("하트를 잃을 때 번쩍이는 전체 화면 이미지 (클릭을 받지 않음)")]
    [SerializeField] private Image flashOverlay;

    [Header("모양")]
    [Tooltip("하트 그림 (Assets/Sprites/UI/ui_heart). 비우면 코드에서 흰 하트를 만들어 fullColor로 칠한다")]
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

    private readonly List<Image> hearts = new List<Image>();
    private Sprite heartSprite;
    private int losingIndex = -1;
    private float loseElapsed;
    private int gainingIndex = -1;
    private float gainElapsed;
    private float flashElapsed;

    private void Awake()
    {
        heartSprite = heartSpriteAsset != null ? heartSpriteAsset : CreateHeartSprite(128);
        flashOverlay.raycastTarget = false;
        flashOverlay.gameObject.SetActive(false);
        flashElapsed = flashDuration;
    }

    private void OnDestroy()
    {
        if (heartSprite == null || heartSprite == heartSpriteAsset) return;
        Destroy(heartSprite.texture);
        Destroy(heartSprite);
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
        while (hearts.Count < max) hearts.Add(CreateHeart(hearts.Count));
        for (int i = 0; i < hearts.Count; i++)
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

        if (losingIndex < 0 || losingIndex >= hearts.Count) return;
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
        if (losingIndex >= 0 && losingIndex < hearts.Count)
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
        if (gainingIndex < 0 || gainingIndex >= hearts.Count) return;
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
        if (gainingIndex >= 0 && gainingIndex < hearts.Count)
        {
            hearts[gainingIndex].transform.localScale = Vector3.one;
            hearts[gainingIndex].color = gainingIndex < game.Hearts ? fullColor : emptyColor;
        }
        gainingIndex = -1;
    }

    private Vector2 SlotPosition(int index) =>
        new Vector2(index * (heartSize + spacing) + heartSize * 0.5f, -heartSize * 0.5f);

    private Image CreateHeart(int index)
    {
        var go = new GameObject($"Heart{index}", typeof(RectTransform), typeof(Image));
        go.layer = heartRoot.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(heartRoot, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(heartSize, heartSize);
        rt.anchoredPosition = SlotPosition(index);
        var image = go.GetComponent<Image>();
        image.sprite = heartSprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    // 하트 곡선 (x² + y² − 1)³ − x²y³ ≤ 0 을 채운 흰 스프라이트. 가장자리는 1픽셀 정도 부드럽게.
    private static Sprite CreateHeartSprite(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            name = "HeartSprite",
        };
        var pixels = new Color32[size * size];
        const float extent = 1.3f; // 곡선이 x ∈ [-1.14, 1.14], y ∈ [-1, 1.24] 안에 들어온다
        float step = 2f * extent / size;
        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                // 2×2 슈퍼샘플로 가장자리를 부드럽게.
                int inside = 0;
                for (int s = 0; s < 4; s++)
                {
                    float x = -extent + (px + 0.25f + 0.5f * (s & 1)) * step;
                    float y = -extent + (py + 0.25f + 0.5f * (s >> 1)) * step + 0.1f;
                    float k = x * x + y * y - 1f;
                    if (k * k * k - x * x * y * y * y <= 0f) inside++;
                }
                pixels[py * size + px] = new Color32(255, 255, 255, (byte)(inside * 255 / 4));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}

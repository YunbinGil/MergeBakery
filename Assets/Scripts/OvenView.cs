using System;
using TMPro;
using UnityEngine;

/// <summary>오븐 상태 (#79, #89): 평소 · 고장 · 예열 중 · 쿨다운.</summary>
public enum OvenState { Normal, Broken, Preheating, Cooldown }

/// <summary>
/// 판 오른쪽 옆에 고정으로 놓인 오븐 (#89). 오븐 고장·오븐 예열이 함께 쓴다.
/// 이 컴포넌트는 상태 표시만 맡는다 (<see cref="SetState"/>): 평소에는 굽는 연기, 고장 때는 검은 연기와 말풍선,
/// 예열 중에는 달아오른 빛, 쿨다운에는 식은 빛. 각 상태가 언제 되는지(규칙)는 이벤트 쪽이 정한다.
/// 강아지 앞발 드래그의 놓는 자리(<see cref="Contains"/>)이기도 하다.
/// </summary>
/// <remarks>
/// 연기 파티클 시스템·말풍선은 씬에 미리 만들어 두고 실행 중에는 켜고 끄기만 한다 (#84).
/// 판을 시작하기 전(타이틀·모드 선택)에는 통째로 숨기고, 새 판이 시작되면 평소 상태로 돌아온다.
/// 말풍선 내용(그림·글자)은 <see cref="SetBubbleContent"/>로 이벤트가 바꾼다. 고장이 되면 말풍선은 저절로 켜진다.
/// </remarks>
public class OvenView : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [Tooltip("판을 시작하기 전에는 통째로 숨기는 그림 묶음 (연기·말풍선 포함)")]
    [SerializeField] private GameObject visual;
    [SerializeField] private SpriteRenderer body;

    [Header("연기")]
    [Tooltip("평소 굽는 연기 (옅은 크림색 김)")]
    [SerializeField] private ParticleSystem normalSmoke;
    [Tooltip("고장 때 검은 연기")]
    [SerializeField] private ParticleSystem brokenSmoke;

    [Header("말풍선")]
    [SerializeField] private GameObject bubble;
    [Tooltip("말풍선 안 그림 (없으면 꺼 둠)")]
    [SerializeField] private SpriteRenderer bubbleIcon;
    [SerializeField] private TMP_Text bubbleLabel;
    [Tooltip("고장 때 말풍선에 처음 뜨는 글자. 이벤트가 SetBubbleContent로 바꾼다")]
    [SerializeField] private string defaultBubbleText = "!";

    [Tooltip("그림과 글자를 함께 보일 때 말풍선 안 그림의 자리 (말풍선 가운데 기준, 월드 단위). 그림만/글자만이면 가운데")]
    [SerializeField] private Vector2 iconPosWithText = new Vector2(-0.733f, 0.2f);
    [Tooltip("그림과 글자를 함께 보일 때 말풍선 안 글자의 자리")]
    [SerializeField] private Vector2 labelPosWithIcon = new Vector2(0.578f, 0.2f);
    [Tooltip("그림 없이 글자만 보일 때 글자의 자리")]
    [SerializeField] private Vector2 labelPosAlone = new Vector2(0f, 0.2f);
    [Tooltip("그림과 글자를 함께 보일 때 그림 크기 배율")]
    [SerializeField] private float iconScaleWithText = 0.6f;
    [Tooltip("그림과 함께 보일 때 글자 크기. 글자만 보일 땐 원래 크기")]
    [SerializeField] private float labelSizeWithIcon = 4f;

    [Header("상태 글자 (#93)")]
    [Tooltip("말풍선에 상태 글자(HEAT 12s·COOL 30s)를 띄울 때의 글자 크기. 말풍선 폭에 한 줄로 들어가게")]
    [SerializeField, Min(1f)] private float statusFontSize = 4f;

    [Header("상태 게이지 (#93)")]
    [Tooltip("오븐 아래 게이지 묶음 (틀 + 채움 + 표시). 비어 있으면 게이지 없음")]
    [SerializeField] private GameObject gaugeRoot;
    [Tooltip("게이지 채움 (왼쪽에서 오른쪽으로 찬다. 1도트 크기 그림을 늘려 쓴다)")]
    [SerializeField] private SpriteRenderer gaugeFill;
    [Tooltip("게이지 위 한계 표시 (풀무로 줄일 수 있는 끝)")]
    [SerializeField] private SpriteRenderer gaugeMark;
    [Tooltip("채움이 찰 수 있는 안쪽 크기 (월드 단위)")]
    [SerializeField] private Vector2 gaugeInnerSize = new Vector2(2.3f, 0.26f);

    [Header("쿨다운 덮개 (#93)")]
    [Tooltip("쿨다운 동안 오븐을 덮는 푸른 막 (MeshFilter + MeshRenderer, 오븐 그림 가운데에 둔다). 12시 방향부터 시계 방향으로 걷힌다")]
    [SerializeField] private MeshFilter cooldownOverlay;
    [Tooltip("덮개 색 (알파가 투명도)")]
    [SerializeField] private Color cooldownOverlayColor = new Color32(0x4A, 0x86, 0xC8, 0x99);
    [Tooltip("덮개가 덮는 영역의 가운데 (오븐 그림 가운데 기준, 월드 단위). 굴뚝 빼고 몸통·다리만 덮게 맞춘다")]
    [SerializeField] private Vector2 overlayCenter = new Vector2(0f, -0.156f);
    [Tooltip("덮개가 덮는 영역의 반 크기 (월드 단위)")]
    [SerializeField] private Vector2 overlayHalfSize = new Vector2(1.156f, 1.133f);
    [Tooltip("덮개 가장자리를 몇 도 간격으로 자를지")]
    [SerializeField, Range(1f, 10f)] private float overlayStepDegrees = 3f;

    private Mesh overlayMesh;
    private string statusText = string.Empty;
    private bool statusShown;
    private TextWrappingModes statusWrapBefore;

    [Header("상태 색 (오븐 그림에 곱한다)")]
    [SerializeField] private Color normalTint = Color.white;
    [SerializeField] private Color brokenTint = new Color(0.72f, 0.66f, 0.66f, 1f);
    [SerializeField] private Color preheatingTint = new Color(1f, 0.78f, 0.62f, 1f);
    [SerializeField] private Color cooldownTint = new Color(0.78f, 0.84f, 0.92f, 1f);

    [Header("놓는 자리")]
    [Tooltip("그림 둘레로 얼마나 넓게 놓는 자리로 칠지 (월드 단위)")]
    [SerializeField, Min(0f)] private float dropMargin = 0.5f;
    [Tooltip("앞발이 조각을 끌고 올 때 오븐 위에서 조각이 향하는 곳 (오븐 그림 가운데 기준, 월드 단위)")]
    [SerializeField] private Vector2 insertOffset = new Vector2(0f, 0.2f);
    [Tooltip("조각을 끌고 오븐 위에 있을 때 오븐 그림의 밝기 배율")]
    [SerializeField, Min(1f)] private float hoverBrightness = 1.15f;

    [Header("드롭 안내 발광 (#103)")]
    [Tooltip("조각을 집고 있는 동안 오븐 둘레에 깜빡이는 외곽선 (Body 자식, 흰색 그림, 평소 꺼 둠). 비어 있으면 발광 없음")]
    [SerializeField] private SpriteRenderer dropGlow;
    [Tooltip("색·깜빡임 값을 조각 발광과 같게 읽어 오는 설정 (OvenGlowColor, GlowPeriod, GlowMin/MaxAlpha)")]
    [SerializeField] private PieceTierConfig glowConfig;

    [Header("문 열림 (#103)")]
    [Tooltip("조각을 끌고 오븐 위에 올리면 문이 열리는 그림, 닫힘 다음부터 활짝 열림까지 차례로 (보통 2장). 비어 있으면 문이 안 열린다")]
    [SerializeField] private Sprite[] doorOpenFrames;
    [Tooltip("문 그림 한 단계를 넘기는 데 걸리는 시간 (초)")]
    [SerializeField, Min(0.01f)] private float doorStepSeconds = 0.06f;

    private OvenState state = OvenState.Normal;
    private bool hovered;
    private bool dropGlowOn;
    private Sprite closedSprite;
    private int doorLevel;          // 0 = 닫힘, n = doorOpenFrames[n-1]
    private float doorTimer;
    private bool bubbleForced;
    private float labelDefaultSize = -1f;

    /// <summary>지금 오븐 상태.</summary>
    public OvenState State => state;
    /// <summary>말풍선이 보이는지.</summary>
    public bool IsBubbleShown => bubble != null && bubble.activeSelf;
    /// <summary>말풍선 글자.</summary>
    public string BubbleText => bubbleLabel != null ? bubbleLabel.text : string.Empty;
    /// <summary>앞발이 조각을 오븐에 넣을 때 조각이 향하는 월드 좌표.</summary>
    public Vector2 InsertPoint => (Vector2)body.bounds.center + insertOffset;
    /// <summary>오븐 그림이 차지하는 월드 영역.</summary>
    public Bounds Bounds => body.bounds;
    /// <summary>평소 연기가 나오는 중인지.</summary>
    public bool IsNormalSmokeOn => normalSmoke != null && normalSmoke.emission.enabled && normalSmoke.isPlaying;
    /// <summary>검은 연기가 나오는 중인지.</summary>
    public bool IsBrokenSmokeOn => brokenSmoke != null && brokenSmoke.emission.enabled && brokenSmoke.isPlaying;

    /// <summary>상태가 바뀜 (새 상태).</summary>
    public event Action<OvenState> StateChanged;

    private void OnEnable()
    {
        if (game == null) return;
        game.Restarted += OnRestarted;
        game.StateChanged += OnGameStateChanged;
        Refresh();
    }

    private void OnDisable()
    {
        if (game == null) return;
        game.Restarted -= OnRestarted;
        game.StateChanged -= OnGameStateChanged;
    }

    /// <summary>
    /// 오븐 상태를 바꾼다. 연기·말풍선·색이 그에 맞게 바뀐다.
    /// 고장이 아니게 되면 이벤트가 바꿔 둔 말풍선 내용도 기본으로 돌아간다.
    /// </summary>
    public void SetState(OvenState next)
    {
        if (state == next) return;
        state = next;
        if (state != OvenState.Broken) ResetBubbleContent();
        Refresh();
        StateChanged?.Invoke(state);
    }

    /// <summary>고장 말풍선의 그림과 글자를 바꾼다 (icon이 null이면 그림 없이 글자만).</summary>
    public void SetBubbleContent(Sprite icon, string text)
    {
        if (bubbleIcon != null)
        {
            bubbleIcon.sprite = icon;
            bubbleIcon.enabled = icon != null;
        }
        if (bubbleLabel != null) bubbleLabel.text = text ?? string.Empty;
        bubbleForced = true;
        ApplyBubbleLayout(icon != null && !string.IsNullOrEmpty(text));
    }

    // 그림과 글자가 함께면 그림은 왼쪽, 글자는 오른쪽으로 나눠 놓는다. 아니면 가운데 하나만.
    private void ApplyBubbleLayout(bool both)
    {
        if (bubbleIcon != null)
        {
            var p = bubbleIcon.transform.localPosition;
            var pos = both ? iconPosWithText : new Vector2(0f, iconPosWithText.y);
            bubbleIcon.transform.localPosition = new Vector3(pos.x, pos.y, p.z);
            bubbleIcon.transform.localScale = Vector3.one * (both ? iconScaleWithText : 1f);
        }
        if (bubbleLabel != null)
        {
            var p = bubbleLabel.transform.localPosition;
            var pos = both ? labelPosWithIcon : labelPosAlone;
            bubbleLabel.transform.localPosition = new Vector3(pos.x, pos.y, p.z);
            if (labelDefaultSize < 0f) labelDefaultSize = bubbleLabel.fontSize;
            bubbleLabel.fontSize = both ? labelSizeWithIcon : labelDefaultSize;
            bubbleLabel.textWrappingMode = both ? TextWrappingModes.NoWrap : bubbleLabel.textWrappingMode;
        }
    }

    /// <summary>
    /// 말풍선에 상태 글자(HEAT 12s·BAKE 5s·COOL 30s)를 띄운다. 비우면 말풍선을 숨긴다.
    /// 고장 중에는 고장 말풍선(그림 + DRAG)이 우선이라 건드리지 않는다.
    /// </summary>
    public void SetStatusText(string text)
    {
        text ??= string.Empty;
        if (text == statusText) return;
        statusText = text;
        ApplyStatusBubble();
    }

    // 고장이 아닐 때 상태 글자가 있으면 말풍선을 켜고 글자만 보인다 (그림 없이, 조금 작은 글자).
    private void ApplyStatusBubble()
    {
        if (bubble == null || bubbleLabel == null || state == OvenState.Broken) return;
        bool show = statusText.Length > 0 && game != null && game.HasStarted;
        if (bubble.activeSelf != show) bubble.SetActive(show);
        if (show)
        {
            if (bubbleIcon != null) bubbleIcon.enabled = false;
            ApplyBubbleLayout(false);
            bubbleLabel.fontSize = statusFontSize;
            if (!statusShown) statusWrapBefore = bubbleLabel.textWrappingMode;
            bubbleLabel.textWrappingMode = TextWrappingModes.NoWrap;
            if (bubbleLabel.text != statusText) bubbleLabel.text = statusText;
            statusShown = true;
        }
        else if (statusShown)
        {
            statusShown = false;
            ApplyBubbleLayout(false);
            bubbleLabel.textWrappingMode = statusWrapBefore;
            bubbleLabel.text = defaultBubbleText;
        }
    }

    /// <summary>
    /// 오븐 아래 게이지를 그린다. ratio는 채운 비율(0~1), color는 채움 색, mark는 한계 표시 위치(0~1, 음수면 숨김).
    /// </summary>
    public void SetGauge(float ratio, Color color, float mark = -1f)
    {
        if (gaugeRoot == null) return;
        bool shown = game != null && game.HasStarted;
        if (gaugeRoot.activeSelf != shown) gaugeRoot.SetActive(shown);
        if (!shown) return;

        ratio = Mathf.Clamp01(ratio);
        if (gaugeFill != null)
        {
            float unit = gaugeFill.sprite != null ? gaugeFill.sprite.bounds.size.x : 1f;
            float width = gaugeInnerSize.x * ratio;
            gaugeFill.enabled = width > 0.001f;
            gaugeFill.transform.localScale = new Vector3(width / unit, gaugeInnerSize.y / unit, 1f);
            gaugeFill.transform.localPosition = new Vector3(-gaugeInnerSize.x * 0.5f + width * 0.5f, 0f, 0f);
            gaugeFill.color = color;
        }
        if (gaugeMark != null)
        {
            gaugeMark.enabled = mark >= 0f;
            if (mark >= 0f)
                gaugeMark.transform.localPosition = new Vector3(-gaugeInnerSize.x * 0.5f + gaugeInnerSize.x * Mathf.Clamp01(mark), 0f, 0f);
        }
    }

    /// <summary>
    /// 쿨다운 덮개를 그린다. covered는 아직 덮고 있는 비율(0~1): 1이면 오븐 전체, 줄어들수록 12시 방향부터 시계 방향으로 걷힌다.
    /// 0 이하면 숨긴다.
    /// </summary>
    public void SetCooldownOverlay(float covered)
    {
        if (cooldownOverlay == null) return;
        bool shown = covered > 0.001f && game != null && game.HasStarted;
        var go = cooldownOverlay.gameObject;
        if (go.activeSelf != shown) go.SetActive(shown);
        if (!shown) return;

        if (overlayMesh == null)
        {
            overlayMesh = new Mesh { name = "CooldownOverlay" };
            overlayMesh.MarkDynamic();
            cooldownOverlay.sharedMesh = overlayMesh;
        }
        covered = Mathf.Clamp01(covered);
        var half = overlayHalfSize;
        var center = (Vector2)(body.bounds.center - cooldownOverlay.transform.position) + overlayCenter;

        // 덮인 부분은 시계 방향 기준 (1-covered)·360도부터 360도까지 = 수학 각도로 90-(1-covered)·360 부터 -270 까지.
        float from = 90f - (1f - covered) * 360f;
        float to = -270f;
        int steps = Mathf.Max(1, Mathf.CeilToInt((from - to) / overlayStepDegrees));
        var verts = new Vector3[steps + 2];
        var colors = new Color[steps + 2];
        var uvs = new Vector2[steps + 2];
        var tris = new int[steps * 3];
        verts[0] = center;
        for (int i = 0; i <= steps; i++)
        {
            float a = Mathf.Lerp(from, to, (float)i / steps) * Mathf.Deg2Rad;
            verts[i + 1] = center + RayToRect(new Vector2(Mathf.Cos(a), Mathf.Sin(a)), half);
        }
        for (int i = 0; i < verts.Length; i++) { colors[i] = cooldownOverlayColor; uvs[i] = Vector2.zero; }
        for (int i = 0; i < steps; i++)
        {
            // 시계 방향으로 도는 부채꼴이라 뒤집어 앞면이 보이게 한다.
            tris[i * 3] = 0;
            tris[i * 3 + 1] = i + 2;
            tris[i * 3 + 2] = i + 1;
        }
        overlayMesh.Clear();
        overlayMesh.vertices = verts;
        overlayMesh.colors = colors;
        overlayMesh.uv = uvs;
        overlayMesh.triangles = tris;
        overlayMesh.RecalculateBounds();
    }

    // 가운데에서 dir 방향으로 쏜 선이 가운데 기준 직사각형(반 크기 half)의 가장자리와 만나는 점.
    private static Vector2 RayToRect(Vector2 dir, Vector2 half)
    {
        float tx = Mathf.Abs(dir.x) < 1e-5f ? float.MaxValue : half.x / Mathf.Abs(dir.x);
        float ty = Mathf.Abs(dir.y) < 1e-5f ? float.MaxValue : half.y / Mathf.Abs(dir.y);
        return dir * Mathf.Min(tx, ty);
    }

    /// <summary>오븐 아래 게이지를 숨긴다.</summary>
    public void HideGauge()
    {
        if (gaugeRoot != null && gaugeRoot.activeSelf) gaugeRoot.SetActive(false);
    }

    /// <summary>월드 좌표가 오븐에 놓는 자리 안인지.</summary>
    public bool Contains(Vector2 world)
    {
        var b = body.bounds;
        b.Expand(new Vector3(dropMargin * 2f, dropMargin * 2f, 0f));
        return world.x >= b.min.x && world.x <= b.max.x && world.y >= b.min.y && world.y <= b.max.y;
    }

    /// <summary>조각을 끌고 오븐 위에 있는 동안 오븐을 살짝 밝게 해 놓을 수 있음을 알린다.</summary>
    public void SetHover(bool on)
    {
        if (hovered == on) return;
        hovered = on;
        ApplyTint();
    }

    /// <summary>
    /// 조각을 집고 있는 동안 오븐 둘레를 빨갛게 깜빡여 "여기에 놓는다"고 알린다 (#103).
    /// 색과 깜빡임은 조각의 오븐 발광과 같다. 판이 다시 시작되면 저절로 꺼진다.
    /// </summary>
    public void SetDropGlow(bool on)
    {
        dropGlowOn = on && dropGlow != null && glowConfig != null;
        if (dropGlow == null) return;
        dropGlow.enabled = dropGlowOn;
        TickDropGlow();
    }

    // 집는 동안은 Time.timeScale = 0이라 실제 시간으로 깜빡이고 문도 실제 시간으로 열린다. 값은 매번 설정에서 읽는다.
    private void Update()
    {
        TickDropGlow();
        TickDoor();
    }

    // 놓을 수 있는 조각을 끌고 오븐 위에 있을 때만(예열 가능·고장 수리) 문이 열리고, 벗어나면 닫힌다.
    private void TickDoor()
    {
        if (body == null || doorOpenFrames == null || doorOpenFrames.Length == 0) return;
        if (closedSprite == null) closedSprite = body.sprite;
        int target = hovered && dropGlowOn ? doorOpenFrames.Length : 0;
        if (doorLevel == target) { doorTimer = 0f; return; }
        doorTimer += Time.unscaledDeltaTime;
        if (doorTimer < doorStepSeconds) return;
        doorTimer = 0f;
        doorLevel += target > doorLevel ? 1 : -1;
        body.sprite = doorLevel == 0 ? closedSprite : doorOpenFrames[doorLevel - 1];
    }

    private void TickDropGlow()
    {
        if (!dropGlowOn) return;
        float wave = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * 2f * Mathf.PI / glowConfig.GlowPeriod);
        var c = glowConfig.OvenGlowColor;
        c.a = Mathf.Lerp(glowConfig.GlowMinAlpha, glowConfig.GlowMaxAlpha, wave);
        dropGlow.color = c;
    }

    private void OnRestarted()
    {
        SetDropGlow(false);
        doorLevel = 0;
        if (body != null && closedSprite != null) body.sprite = closedSprite;
        hovered = false;
        state = OvenState.Normal;
        ResetBubbleContent();
        Refresh();
    }

    private void OnGameStateChanged(GameManager.GameState _) => Refresh();

    private void ResetBubbleContent()
    {
        if (!bubbleForced) return;
        bubbleForced = false;
        if (bubbleIcon != null)
        {
            bubbleIcon.sprite = null;
            bubbleIcon.enabled = false;
        }
        if (bubbleLabel != null) bubbleLabel.text = defaultBubbleText;
        ApplyBubbleLayout(false);
    }

    private void Refresh()
    {
        bool shown = game != null && game.HasStarted;
        if (visual != null && visual.activeSelf != shown) visual.SetActive(shown);
        if (!shown) return;

        SetEmitting(normalSmoke, state == OvenState.Normal || state == OvenState.Preheating);
        SetEmitting(brokenSmoke, state == OvenState.Broken);
        if (state == OvenState.Broken)
        {
            statusShown = false;
            if (bubble != null && !bubble.activeSelf) bubble.SetActive(true);
            if (bubbleLabel != null && string.IsNullOrEmpty(bubbleLabel.text)) bubbleLabel.text = defaultBubbleText;
        }
        else ApplyStatusBubble();
        if (bubble != null && state != OvenState.Broken && statusText.Length == 0 && bubble.activeSelf) bubble.SetActive(false);
        ApplyTint();
    }

    private void ApplyTint()
    {
        if (body == null) return;
        var c = state switch
        {
            OvenState.Broken => brokenTint,
            OvenState.Preheating => preheatingTint,
            OvenState.Cooldown => cooldownTint,
            _ => normalTint,
        };
        if (hovered) c = new Color(Mathf.Min(1f, c.r * hoverBrightness), Mathf.Min(1f, c.g * hoverBrightness), Mathf.Min(1f, c.b * hoverBrightness), c.a);
        body.color = c;
    }

    private static void SetEmitting(ParticleSystem system, bool on)
    {
        if (system == null) return;
        if (on)
        {
            if (!system.isPlaying) system.Play();
            var emission = system.emission;
            emission.enabled = true;
        }
        else
        {
            var emission = system.emission;
            emission.enabled = false;
            if (system.isPlaying) system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}

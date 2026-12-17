using System.Collections;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 머지 순간(단계가 높을수록 크게), 웨딩케이크 완성, 반죽 굽기 완료 때 네모 도트 파티클을 터뜨린다.
/// GameManager의 Merged·DoughBaked 이벤트를 듣고, 수치와 색은 ParticleFxConfig에서 읽는다.
/// 판이 다시 시작되거나 타이틀·모드 선택으로 돌아가면 남은 파티클을 지운다.
/// </summary>
/// <remarks>
/// 파티클 시스템 다섯 개는 자식으로 미리 만들어 두고 Emit만 한다. Edit Mode의 "파티클 시스템 다시 만들기"로 만든다 (#84).
/// 도트 그림은 재질(Assets/Settings/ParticleFx.mat)의 흰 1×1 텍스처를 그대로 쓴다. 정렬 순서는 만들 때 설정에서 읽으므로
/// ParticleFxConfig.SortingOrder를 바꾸면 다시 만든다.
/// </remarks>
public class ParticleFx : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private ParticleFxConfig config;
    [Tooltip("도트를 그릴 재질 (URP 2D Sprite-Unlit, 흰 1×1 도트 텍스처)")]
    [SerializeField] private Material material;

    [Header("미리 만든 파티클 시스템 (\"파티클 시스템 다시 만들기\")")]
    [SerializeField] private ParticleSystem mergeSystem;
    [SerializeField] private ParticleSystem weddingSystem;
    [SerializeField] private ParticleSystem sparkleSystem;
    [SerializeField] private ParticleSystem crumbSystem;
    [SerializeField] private ParticleSystem steamSystem;

    private void Awake()
    {
        if (mergeSystem == null || weddingSystem == null || sparkleSystem == null || crumbSystem == null || steamSystem == null)
            Debug.LogError("ParticleFx: 파티클 시스템 연결이 비어 있음. \"파티클 시스템 다시 만들기\"를 실행할 것", this);
    }

    private void OnEnable()
    {
        if (game == null) return;
        game.Merged += OnMerged;
        game.DoughBaked += OnDoughBaked;
        game.Restarted += Clear;
        game.StateChanged += OnStateChanged;
    }

    private void OnDisable()
    {
        if (game == null) return;
        game.Merged -= OnMerged;
        game.DoughBaked -= OnDoughBaked;
        game.Restarted -= Clear;
        game.StateChanged -= OnStateChanged;
    }

    private void OnMerged(int tier, bool fromDough, Vector2 position)
    {
        var tiers = game.Config;
        if (tiers == null || config == null) return;
        float radius = tiers.Get(tier).radius;

        if (tier == tiers.MaxTier)
        {
            Emit(weddingSystem, config.WeddingBurst, position, radius, config.WeddingColors);
            StartCoroutine(EmitLater(sparkleSystem, config.WeddingSparkle, position, radius, config.SparkleColors,
                config.WeddingBurst.lifetime.x * 0.5f));
            return;
        }

        // 머지 결과는 1단계(초코칩)부터 MaxTier - 1(홀케이크)까지. 그 안의 위치로 묶음 크기를 고른다.
        float t = Mathf.InverseLerp(1, tiers.MaxTier - 1, tier);
        Emit(mergeSystem, config.MergeBurst(t), position, radius, config.ColorsOf(tier));
    }

    private void OnDoughBaked(int tier, Vector2 position)
    {
        var tiers = game.Config;
        if (tiers == null || config == null) return;
        float radius = tiers.Get(tier).radius;
        Emit(crumbSystem, config.BakeCrumbs, position, radius, config.ColorsOf(tier));
        Emit(steamSystem, config.BakeSteam, position, radius, config.SteamColors);
    }

    private void OnStateChanged(GameManager.GameState state)
    {
        if (state == GameManager.GameState.Title || state == GameManager.GameState.Ready) Clear();
    }

    /// <summary>남은 파티클과 늦게 터질 반짝이를 모두 지운다.</summary>
    public void Clear()
    {
        StopAllCoroutines();
        foreach (var system in new[] { mergeSystem, weddingSystem, sparkleSystem, crumbSystem, steamSystem })
            if (system != null) system.Clear();
    }

    private IEnumerator EmitLater(ParticleSystem system, ParticleFxConfig.Burst burst, Vector2 position,
        float radius, Color[] colors, float delay)
    {
        yield return new WaitForSeconds(delay);
        Emit(system, burst, position, radius, colors);
    }

    private void Emit(ParticleSystem system, ParticleFxConfig.Burst burst, Vector2 center, float radius, Color[] colors)
    {
        if (burst.count <= 0 || system == null) return;
        var main = system.main;
        main.gravityModifier = burst.gravity;

        // 0이면 사방, 1이면 위쪽 반원으로 퍼진다.
        float halfSpan = Mathf.Lerp(Mathf.PI, Mathf.PI * 0.5f, burst.upBias);
        var emit = new ParticleSystem.EmitParams();
        for (int i = 0; i < burst.count; i++)
        {
            float angle = Mathf.PI * 0.5f + Random.Range(-halfSpan, halfSpan);
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            emit.position = center + direction * (radius * burst.spawnRadius * Random.Range(0.6f, 1f));
            emit.velocity = direction * Random.Range(burst.speed.x, burst.speed.y);
            emit.startSize = Mathf.Max(1, Mathf.Round(Random.Range(burst.dots.x, burst.dots.y))) * config.DotUnits;
            emit.startLifetime = Random.Range(burst.lifetime.x, burst.lifetime.y);
            emit.startColor = colors != null && colors.Length > 0 ? colors[Random.Range(0, colors.Length)] : Color.white;
            system.Emit(emit, 1);
        }
    }

#if UNITY_EDITOR
    /// <summary>
    /// 자식 파티클 시스템 다섯 개를 지우고 다시 만들어 연결한다 (Edit Mode 전용). 씬 저장은 부르는 쪽이 한다.
    /// </summary>
    [ContextMenu("파티클 시스템 다시 만들기")]
    public string RebuildSystems()
    {
        if (EditorApplication.isPlaying) return "Edit Mode에서만";
        if (material == null) return "재질 연결이 비어 있음";
        Undo.RecordObject(this, "파티클 시스템 다시 만들기");
        for (int i = transform.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(transform.GetChild(i).gameObject);
        mergeSystem = CreateSystem("Merge");
        weddingSystem = CreateSystem("Wedding");
        sparkleSystem = CreateSystem("WeddingSparkle");
        crumbSystem = CreateSystem("BakeCrumbs");
        steamSystem = CreateSystem("BakeSteam");
        EditorUtility.SetDirty(this);
        return "파티클 시스템 5개";
    }

    private ParticleSystem CreateSystem(string label)
    {
        var go = new GameObject(label);
        Undo.RegisterCreatedObjectUndo(go, "파티클 시스템 다시 만들기");
        go.transform.SetParent(transform, false);
        var system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = system.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravitySource = ParticleSystemGravitySource.Physics2D;
        main.maxParticles = 1000;
        main.startRotation = 0f;

        var emission = system.emission;
        emission.enabled = false;
        var shape = system.shape;
        shape.enabled = false;

        // 픽셀아트라 부드럽게 사라지지 않고 투명도가 계단으로 떨어진다.
        var fade = system.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient { mode = GradientMode.Fixed };
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0.55f, 0.85f), new GradientAlphaKey(0.25f, 1f) });
        fade.color = gradient;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = material;
        renderer.sortingOrder = config != null ? config.SortingOrder : 10;
        return system;
    }
#endif
}

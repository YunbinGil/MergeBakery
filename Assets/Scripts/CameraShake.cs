using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 큰 머지(결과 단계가 minTier 이상)에서 월드 카메라를 짧게 흔든다 (#27). 단계가 높을수록 세고 길다.
/// HUD는 Screen Space - Overlay라 흔들리지 않는다. 흔들림은 조각 도트 격자에 맞춰 옮겨 픽셀이 번지지 않게 한다.
/// 이 카메라를 그리는 동안(URP beginCameraRendering → endCameraRendering)만 위치를 옮기므로, 조준 입력(Dropper)·
/// 주문 카드 연출 등 카메라로 좌표를 바꾸는 코드는 언제나 흔들리지 않은 위치를 읽는다. Main Camera에 붙인다.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraShake : MonoBehaviour
{
    [SerializeField] private GameManager game;

    [Header("언제")]
    [Tooltip("이 단계 이상이 머지로 생기면 흔든다 (기본 6 = 파이)")]
    [SerializeField, Min(0)] private int minTier = 6;

    [Header("세기·시간 (minTier → 최고 단계로 보간)")]
    [Tooltip("minTier 머지의 최대 흔들림 (조각 도트 수, 1도트 = 1/22.5유닛)")]
    [SerializeField, Min(0f)] private float minAmplitudeDots = 1f;
    [Tooltip("최고 단계(웨딩케이크) 머지의 최대 흔들림 (조각 도트 수)")]
    [SerializeField, Min(0f)] private float maxAmplitudeDots = 4f;
    [Tooltip("minTier 머지의 흔들림 시간 (초)")]
    [SerializeField, Min(0f)] private float minDuration = 0.12f;
    [Tooltip("최고 단계 머지의 흔들림 시간 (초)")]
    [SerializeField, Min(0f)] private float maxDuration = 0.3f;
    [Tooltip("초당 흔들림 방향이 바뀌는 횟수")]
    [SerializeField, Min(1f)] private float frequency = 30f;
    [Tooltip("조각 도트 하나의 월드 크기. 흔들림을 이 격자에 맞춘다 (0이면 맞추지 않음)")]
    [SerializeField, Min(0f)] private float dotUnits = 1f / 22.5f;

    private Camera shakenCamera;
    private Vector3 basePosition;
    private float amplitude;   // 월드 단위
    private float duration;
    private float elapsed = -1f;  // 0 미만이면 흔들리지 않는 중
    private float nextStepTime;
    private Vector2 offset;

    /// <summary>지금 흔들리는 중인지.</summary>
    public bool IsShaking => elapsed >= 0f;
    /// <summary>흔들리지 않을 때의 카메라 위치.</summary>
    public Vector3 BasePosition => basePosition;
    /// <summary>지금 그릴 때 얹는 흔들림 (월드 단위).</summary>
    public Vector2 Offset => offset;

    private void Awake()
    {
        shakenCamera = GetComponent<Camera>();
        basePosition = transform.localPosition;
    }

    private void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
        if (game == null) return;
        game.Merged += OnMerged;
        game.Restarted += Stop;
        game.StateChanged += OnStateChanged;
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
        RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
        if (game != null)
        {
            game.Merged -= OnMerged;
            game.Restarted -= Stop;
            game.StateChanged -= OnStateChanged;
        }
        Stop();
    }

    private void OnMerged(int tier, bool fromDough, Vector2 position)
    {
        var config = game.Config;
        if (config == null || tier < minTier) return;
        float t = config.MaxTier > minTier ? Mathf.InverseLerp(minTier, config.MaxTier, tier) : 1f;
        float newAmplitude = Mathf.Lerp(minAmplitudeDots, maxAmplitudeDots, t) * DotSize;
        float newDuration = Mathf.Lerp(minDuration, maxDuration, t);
        Shake(newAmplitude, newDuration);
    }

    /// <summary>
    /// 이벤트 알림용 흔들림 (#89). 세기는 조각 도트 수, 시간은 초. 이미 흔들리는 중이면 남은 흔들림보다 셀 때만 새로 시작한다.
    /// </summary>
    public void ShakeDots(float amplitudeDots, float seconds) => Shake(amplitudeDots * DotSize, seconds);

    private void Shake(float newAmplitude, float newDuration)
    {
        if (newAmplitude <= 0f || newDuration <= 0f) return;

        // 이미 흔들리는 중이면 남은 흔들림보다 셀 때만 새로 시작한다.
        if (IsShaking && amplitude * Remaining >= newAmplitude) return;
        amplitude = newAmplitude;
        duration = newDuration;
        elapsed = 0f;
        nextStepTime = 0f;
    }

    private void OnStateChanged(GameManager.GameState state)
    {
        if (state == GameManager.GameState.Title || state == GameManager.GameState.Ready) Stop();
    }

    /// <summary>흔들림을 멈춘다.</summary>
    public void Stop()
    {
        elapsed = -1f;
        offset = Vector2.zero;
    }

    private float DotSize => dotUnits > 0f ? dotUnits : 1f;
    private float Remaining => duration > 0f ? Mathf.Clamp01(1f - elapsed / duration) : 0f;

    // 그리는 동안만 흔들림을 얹고, 다 그리면 기준 위치로 되돌린다.
    private void OnBeginCameraRendering(ScriptableRenderContext context, Camera cam)
    {
        if (cam != shakenCamera || offset == Vector2.zero) return;
        basePosition = transform.localPosition;
        transform.localPosition = basePosition + (Vector3)offset;
    }

    private void OnEndCameraRendering(ScriptableRenderContext context, Camera cam)
    {
        if (cam != shakenCamera || offset == Vector2.zero) return;
        transform.localPosition = basePosition;
    }

    // 흔들림 오프셋만 갱신한다. 카메라는 그릴 때만 옮긴다.
    private void LateUpdate()
    {
        if (!IsShaking) return;
        elapsed += Time.deltaTime;
        if (elapsed >= duration)
        {
            Stop();
            return;
        }

        // 일정 간격으로만 새 방향을 고른다 (매 프레임 바꾸면 프레임률에 따라 떨림이 달라진다).
        if (elapsed >= nextStepTime)
        {
            nextStepTime = elapsed + 1f / frequency;
            float a = amplitude * Remaining;
            var random = Random.insideUnitCircle.normalized * a;
            // 직전과 반대쪽으로 튀게 해 흔들림이 또렷하다.
            if (Vector2.Dot(random, offset) > 0f) random = -random;
            offset = Snap(random);
        }
    }

    private Vector2 Snap(Vector2 v)
    {
        if (dotUnits <= 0f) return v;
        return new Vector2(Mathf.Round(v.x / dotUnits) * dotUnits, Mathf.Round(v.y / dotUnits) * dotUnits);
    }
}

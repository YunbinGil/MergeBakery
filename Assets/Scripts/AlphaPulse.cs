using UnityEngine;

/// <summary>
/// 같은 오브젝트의 CanvasGroup 투명도를 min~max 사이로 부드럽게 오르내린다 (타이틀의 "아무 키나 눌러도 시작" 안내 등).
/// 실제 시간 기준이라 시간 배율과 상관없이 움직이고, 같은 period를 쓰는 오브젝트끼리는 늘 같은 투명도라 함께 깜빡인다.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class AlphaPulse : MonoBehaviour
{
    [Tooltip("가장 흐릴 때 투명도")]
    [SerializeField, Range(0f, 1f)] private float minAlpha = 0.25f;
    [Tooltip("가장 진할 때 투명도")]
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 1f;
    [Tooltip("진했다 흐려졌다 한 번 도는 데 걸리는 시간(초)")]
    [SerializeField, Min(0.1f)] private float period = 2f;

    private CanvasGroup group;

    private void Awake() => group = GetComponent<CanvasGroup>();

    private void OnDisable()
    {
        if (group != null) group.alpha = maxAlpha;
    }

    private void Update()
    {
        // 코사인: 켜질 때 가장 진한 쪽에서 시작
        float k = 0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * Mathf.PI * 2f / period);
        group.alpha = Mathf.Lerp(minAlpha, maxAlpha, k);
    }
}

using System.Collections;
using UnityEngine;

/// <summary>
/// 켜질 때마다 패널을 투명에서 불투명으로 서서히 나타낸다. 판 위에 겹쳐 뜨는 화면(게임오버·폐점, 일시정지)의 전환 효과.
/// </summary>
/// <remarks>일시정지 중에도 돌도록 Time.unscaledDeltaTime을 쓴다.</remarks>
[RequireComponent(typeof(CanvasGroup))]
public class FadeInPanel : MonoBehaviour
{
    [SerializeField, Min(0f)] private float duration = 0.3f;

    private CanvasGroup group;

    private void Awake() => group = GetComponent<CanvasGroup>();

    private void OnEnable()
    {
        group.alpha = 0f;
        StartCoroutine(FadeIn());
    }

    private IEnumerator FadeIn()
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            group.alpha = t / duration;
            yield return null;
        }
        group.alpha = 1f;
    }
}

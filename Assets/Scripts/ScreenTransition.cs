using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 전환 효과: 화면 전체를 덮는 이미지로 어두워졌다가, 가장 어두울 때 화면을 바꾸고, 다시 밝아진다.
/// 전환 중에는 덮개가 레이캐스트를 막아 버튼·드롭 입력이 들어가지 않는다.
/// </summary>
/// <remarks>
/// 일시정지·판매 중에도 돌도록 Time.unscaledDeltaTime을 쓴다. 덮개 이미지는 HUD 캔버스의 맨 위(마지막 자식)에 둔다.
/// </remarks>
public class ScreenTransition : MonoBehaviour
{
    [Tooltip("화면 전체를 덮는 이미지. 전환 중에만 켠다")]
    [SerializeField] private Image overlay;
    [SerializeField] private Color color = Color.black;
    [Tooltip("어두워지는 시간 (초)")]
    [SerializeField, Min(0f)] private float fadeOutDuration = 0.25f;
    [Tooltip("밝아지는 시간 (초)")]
    [SerializeField, Min(0f)] private float fadeInDuration = 0.25f;

    /// <summary>전환 중인지. 전환 중에는 다른 전환을 시작하지 않는다.</summary>
    public bool IsBusy { get; private set; }

    private void Awake() => SetAlpha(0f);

    private void OnDisable()
    {
        // 전환 도중 꺼지면 덮개를 걷고 다음 전환을 받을 수 있게 한다.
        IsBusy = false;
        SetAlpha(0f);
    }

    /// <summary>
    /// 전환 효과를 시작한다. 가장 어두울 때 atMidpoint로 화면을 바꾼다. 이미 전환 중이면 false.
    /// </summary>
    public bool Play(Action atMidpoint)
    {
        if (IsBusy || !isActiveAndEnabled) return false;
        StartCoroutine(Run(atMidpoint));
        return true;
    }

    private IEnumerator Run(Action atMidpoint)
    {
        IsBusy = true;
        yield return Fade(0f, 1f, fadeOutDuration);
        try { atMidpoint?.Invoke(); }
        catch (Exception e) { Debug.LogException(e); }
        yield return Fade(1f, 0f, fadeInDuration);
        IsBusy = false;
        SetAlpha(0f);
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            SetAlpha(Mathf.Lerp(from, to, t / duration));
            yield return null;
        }
        SetAlpha(to);
    }

    // 알파가 0이고 전환 중이 아니면 덮개를 끈다. 전환 중에는 밝아지는 동안에도 켜 두어 입력을 막는다.
    private void SetAlpha(float alpha)
    {
        if (overlay == null) return;
        overlay.color = new Color(color.r, color.g, color.b, alpha);
        bool on = IsBusy || alpha > 0f;
        if (overlay.gameObject.activeSelf != on) overlay.gameObject.SetActive(on);
    }
}

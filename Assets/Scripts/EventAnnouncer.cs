using System;
using TMPro;
using UnityEngine;

/// <summary>특수 이벤트 알림 종류 (#79, #89). 글씨·소리·카메라 흔들림은 docs/game-design.md "특수 이벤트와 스킬"의 표를 따른다.</summary>
public enum EventAlert { WhipShower, OvenBroken, DoughShower, MouseAppears, OvenRepaired }

/// <summary>
/// 특수 이벤트가 일어났을 때 화면 중앙에 큰 글씨를 잠깐 띄웠다 지우고, 효과음(<see cref="Announced"/>를 SoundPlayer가 듣는다)과
/// 선택적으로 카메라 흔들림을 낸다 (#89). 이벤트 쪽은 <see cref="Announce"/> 한 줄만 부르면 된다.
/// HUD 캔버스에 두고, 글자(<see cref="label"/>)와 그 뒤 그림자(<see cref="shadow"/>)는 씬에 미리 만들어 둔다.
/// </summary>
/// <remarks>
/// 글씨는 판 없이 월드 위에 뜨므로 굵게 + 그림자로 읽히게 한다 (docs/art-style-guide.md "배경"의 떠오르는 글자 규칙).
/// 연출은 실제 시간(unscaledDeltaTime)으로 흘러 시간이 멈춰 있어도(판매·드래그) 끝까지 보이고, 일시정지 때만 멈춘다.
/// 판이 끝나거나(다시 시작·타이틀·모드 선택) 새 알림이 오면 지금 알림을 지운다.
/// </remarks>
public class EventAnnouncer : MonoBehaviour
{
    [Serializable]
    public class Entry
    {
        public EventAlert alert;
        [Tooltip("화면 중앙에 뜨는 글씨")]
        public string text;
        [Tooltip("글씨 색")]
        public Color color = Color.white;
        [Tooltip("카메라 흔들림 (조각 도트 수, 0이면 흔들지 않음)")]
        [Min(0f)] public float shakeDots;
        [Tooltip("카메라 흔들림 시간 (초)")]
        [Min(0f)] public float shakeSeconds = 0.3f;
    }

    [SerializeField] private GameManager game;
    [SerializeField] private CameraShake cameraShake;
    [Tooltip("중앙 큰 글씨 (TMP, 굵게). 평소에는 꺼 둔다")]
    [SerializeField] private TMP_Text label;
    [Tooltip("글씨 뒤 그림자 (같은 글자를 #3B3030으로 오른쪽 아래 한 도트 옮겨 둔 TMP). 없어도 된다")]
    [SerializeField] private TMP_Text shadow;
    [SerializeField] private Entry[] entries = new Entry[0];

    [Header("연출 (초)")]
    [Tooltip("나타날 때 커졌다 제 크기로 돌아오는 시간")]
    [SerializeField, Min(0.01f)] private float popTime = 0.18f;
    [Tooltip("나타날 때 글씨 배율의 시작 값")]
    [SerializeField, Min(1f)] private float popScale = 1.5f;
    [Tooltip("제 크기로 머무는 시간")]
    [SerializeField, Min(0f)] private float holdTime = 1.1f;
    [Tooltip("사라지는 시간")]
    [SerializeField, Min(0.01f)] private float fadeTime = 0.35f;

    private EventAlert current;
    private float elapsed = -1f;  // 0 미만이면 보이지 않는 중
    private Color shadowBase;

    /// <summary>알림이 뜬 순간 (종류). 효과음용.</summary>
    public event Action<EventAlert> Announced;

    /// <summary>알림이 지금 떠 있는 중인지.</summary>
    public bool IsShowing => elapsed >= 0f;
    /// <summary>지금 뜬(또는 마지막으로 뜬) 알림.</summary>
    public EventAlert Current => current;
    /// <summary>지금 화면 중앙에 보이는 글씨. 떠 있지 않으면 빈 문자열.</summary>
    public string ShownText => IsShowing && label != null ? label.text : string.Empty;

    private void Awake()
    {
        if (shadow != null) shadowBase = shadow.color;
        Hide();
    }

    private void OnEnable()
    {
        if (game == null) return;
        game.Restarted += Hide;
        game.StateChanged += OnStateChanged;
    }

    private void OnDisable()
    {
        if (game != null)
        {
            game.Restarted -= Hide;
            game.StateChanged -= OnStateChanged;
        }
        Hide();
    }

    /// <summary>
    /// 알림을 띄운다: 중앙 큰 글씨, 효과음(<see cref="Announced"/>), 항목이 켜 두었으면 카메라 흔들림.
    /// 항목이 없는 종류면 false. 이미 떠 있는 알림은 바로 바뀐다.
    /// </summary>
    public bool Announce(EventAlert alert)
    {
        var entry = Find(alert);
        if (entry == null || label == null) return false;

        current = alert;
        elapsed = 0f;
        label.text = entry.text;
        label.color = entry.color;
        label.gameObject.SetActive(true);
        if (shadow != null)
        {
            shadow.text = entry.text;
            shadow.gameObject.SetActive(true);
        }
        Apply(0f);

        if (entry.shakeDots > 0f && cameraShake != null) cameraShake.ShakeDots(entry.shakeDots, entry.shakeSeconds);
        Announced?.Invoke(alert);
        return true;
    }

    /// <summary>알림을 지운다 (판이 끝날 때, 새 판이 시작될 때).</summary>
    public void Hide()
    {
        elapsed = -1f;
        if (label != null) label.gameObject.SetActive(false);
        if (shadow != null) shadow.gameObject.SetActive(false);
    }

    private Entry Find(EventAlert alert)
    {
        foreach (var e in entries) if (e != null && e.alert == alert) return e;
        return null;
    }

    private void OnStateChanged(GameManager.GameState state)
    {
        if (state == GameManager.GameState.Title || state == GameManager.GameState.Ready || state == GameManager.GameState.GameOver) Hide();
    }

    private void LateUpdate()
    {
        if (!IsShowing || game.IsPaused) return;

        elapsed += Time.unscaledDeltaTime;
        if (elapsed >= popTime + holdTime + fadeTime)
        {
            Hide();
            return;
        }
        Apply(elapsed);
    }

    // t초 지난 모습: 커졌다 제 크기(popTime) → 머묾(holdTime) → 흐려지며 사라짐(fadeTime).
    private void Apply(float t)
    {
        float scale = 1f;
        float alpha = 1f;
        if (t < popTime)
        {
            float u = t / popTime;
            scale = Mathf.Lerp(popScale, 1f, 1f - (1f - u) * (1f - u));
        }
        else if (t > popTime + holdTime)
        {
            alpha = 1f - Mathf.Clamp01((t - popTime - holdTime) / fadeTime);
        }

        label.transform.localScale = Vector3.one * scale;
        var c = label.color;
        label.color = new Color(c.r, c.g, c.b, alpha);
        if (shadow == null) return;
        shadow.transform.localScale = Vector3.one * scale;
        shadow.color = new Color(shadowBase.r, shadowBase.g, shadowBase.b, shadowBase.a * alpha);
    }
}

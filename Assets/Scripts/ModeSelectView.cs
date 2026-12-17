using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// 모드 선택 화면: 모드 버튼(클래식·영업)을 보여 주고, 누르면 전환 효과를 거쳐 그 모드의 규칙 세트로 한 판을 시작한다.
/// 왼쪽 위 뒤로 가기 버튼(또는 Esc, ScreenFlow)으로 타이틀 화면으로 돌아간다.
/// GameManager가 Ready(모드 선택 대기)일 때만 보인다.
/// </summary>
/// <remarks>
/// 버튼 글자는 규칙 세트의 모드 이름과 켜진 변형 규칙, 그 모드의 최고 점수로 채운다. 화면 사이 이동은 ScreenFlow가 한다.
/// </remarks>
public class ModeSelectView : MonoBehaviour
{
    [Serializable]
    private struct ModeButton
    {
        public RuleSet rules;
        public Button button;
        public TMP_Text label;
    }

    [SerializeField] private GameManager game;
    [SerializeField] private ScreenFlow flow;
    [Tooltip("모드 선택 화면 전체. Ready일 때만 켠다")]
    [SerializeField] private GameObject panel;
    [SerializeField] private ModeButton[] modes;
    [Tooltip("왼쪽 위 뒤로 가기: 타이틀 화면으로")]
    [SerializeField] private Button backButton;

    private void Awake()
    {
        backButton.onClick.AddListener(OnBackClicked);
        foreach (var mode in modes)
        {
            var rules = mode.rules;
            mode.button.onClick.AddListener(() => flow.StartMode(rules));
        }
    }

    private void OnDestroy() => backButton.onClick.RemoveListener(OnBackClicked);

    private void OnBackClicked() => flow.ToTitle();

    // 버튼 글자: 모드 이름, 켜진 변형 규칙, 그 모드의 최고 점수. 모드 선택 화면이 켜질 때마다 기록을 다시 읽는다.
    private void RefreshLabels()
    {
        foreach (var mode in modes)
        {
            // 둘째·셋째 줄은 절반 크기 (Ramche는 12px 격자라 12의 배수 크기에서 도트가 고르다).
            int small = Mathf.RoundToInt(mode.label.fontSize / 2f);
            mode.label.text = $"{mode.rules.ModeName}\n<size={small}>{DescribeRules(mode.rules)}\n"
                + $"최고 {mode.rules.ScoreName} {game.BestScoreOf(mode.rules)}</size>";
        }
    }

    private void OnEnable()
    {
        game.StateChanged += OnStateChanged;
        OnStateChanged(game.State);
    }

    private void OnDisable() => game.StateChanged -= OnStateChanged;

    private void OnStateChanged(GameManager.GameState state)
    {
        bool on = state == GameManager.GameState.Ready;
        if (on) RefreshLabels();
        if (panel.activeSelf != on) panel.SetActive(on);
    }

    private static string DescribeRules(RuleSet rules)
    {
        var names = new List<string>();
        if (rules.WhipCream) names.Add("휘핑크림");
        if (rules.CustomerOrders) names.Add("손님 주문");
        if (rules.OvenBaking) names.Add("오븐 굽기");
        return names.Count > 0 ? string.Join(" · ", names) : "기본 규칙";
    }
}

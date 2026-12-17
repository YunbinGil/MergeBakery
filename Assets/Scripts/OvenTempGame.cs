using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 오븐 수리의 "온도 맞추기" 미니게임 (#90): 막대 위를 바늘이 좌우로 왕복하고, 초록 구간에서 클릭하면 성공한다.
/// 시간이 멈춘 채(<see cref="GameManager.BeginMinigame"/>) 도는 화면이라 실제 시간(unscaledDeltaTime)으로 흐른다.
/// 시작과 끝의 시간 정지·재개, 성공했을 때 하는 일은 <see cref="OvenBreakdown"/>이 맡고, 여기서는 막대·바늘·판정만 한다.
/// </summary>
/// <remarks>
/// HUD 캔버스에 두고 막대(<see cref="track"/>)·초록 구간·바늘·글자는 씬에 미리 만들어 둔다. 평소에는 <see cref="root"/>를 꺼 둔다.
/// 바늘 위치는 막대 앵커(0~1)로 옮기므로 해상도와 관계없다. 초록 구간은 시도마다 막대 안에서 무작위로 옮긴다.
/// 클릭 직후 결과(성공·실패)를 잠깐 보여 준 뒤 닫고 <see cref="Begin"/>에 넘긴 콜백을 부른다.
/// 시간이 멈춘 화면 밖으로 나가면(다시 시작·판이 끝남) 콜백 없이 접는다.
/// </remarks>
public class OvenTempGame : MonoBehaviour
{
    private enum Phase { Idle, Running, Result }

    [SerializeField] private GameManager game;
    [Tooltip("Gameplay/Drop (눌렀을 때 바늘을 세운다)")]
    [SerializeField] private InputActionReference clickAction;
    [Tooltip("미니게임 전체 (평소에는 꺼 둔다)")]
    [SerializeField] private GameObject root;
    [Tooltip("막대 (바늘·초록 구간의 앵커 기준)")]
    [SerializeField] private RectTransform track;
    [Tooltip("초록 구간 (막대 안에서 앵커 가로 범위로 옮긴다)")]
    [SerializeField] private RectTransform greenZone;
    [Tooltip("바늘 (앵커 가로로 옮긴다)")]
    [SerializeField] private RectTransform needle;
    [SerializeField] private TMP_Text title;
    [Tooltip("결과 글자 (성공·실패)")]
    [SerializeField] private TMP_Text result;

    [Header("글자·색")]
    [SerializeField] private string titleText = "온도 맞추기";
    [SerializeField] private string successText = "딱 좋아요!";
    [SerializeField] private string failText = "쿠키가 탔어요!";
    [SerializeField] private Color successColor = new Color32(0x6E, 0x9C, 0x8F, 0xFF);
    [SerializeField] private Color failColor = new Color32(0xC8, 0x55, 0x3D, 0xFF);
    [Tooltip("클릭 뒤 결과를 보여 주는 시간 (초, 실제 시간)")]
    [SerializeField, Min(0f)] private float resultTime = 0.6f;

    private Phase phase = Phase.Idle;
    private float period = 1f;
    private float greenMin;
    private float greenMax;
    private float elapsed;
    private float resultElapsed;
    private bool succeeded;
    private Action<bool> done;

    /// <summary>미니게임이 보이는 중인지 (바늘이 도는 중이거나 결과를 보여 주는 중).</summary>
    public bool IsOpen => phase != Phase.Idle;
    /// <summary>바늘이 도는 중이고 클릭을 기다리는지.</summary>
    public bool IsRunning => phase == Phase.Running;
    /// <summary>바늘 위치 (0 = 왼쪽 끝, 1 = 오른쪽 끝).</summary>
    public float NeedleValue => Mathf.PingPong(elapsed / period * 2f, 1f);
    /// <summary>초록 구간의 왼쪽·오른쪽 끝 (0~1).</summary>
    public Vector2 GreenRange => new Vector2(greenMin, greenMax);
    /// <summary>화면에 보이는 결과 글자. 결과를 보여 주는 중이 아니면 빈 문자열.</summary>
    public string ResultText => phase == Phase.Result && result != null ? result.text : string.Empty;

    private void Awake()
    {
        if (root != null) root.SetActive(false);
    }

    private void OnEnable()
    {
        clickAction.action.performed += OnClick;
        if (game == null) return;
        game.Restarted += Cancel;
        game.StateChanged += OnStateChanged;
    }

    private void OnDisable()
    {
        clickAction.action.performed -= OnClick;
        if (game != null)
        {
            game.Restarted -= Cancel;
            game.StateChanged -= OnStateChanged;
        }
        Cancel();
    }

    /// <summary>
    /// 미니게임을 시작한다. period는 바늘이 한쪽 끝에서 반대쪽 끝까지 갔다 돌아오는 시간(초), greenRatio는 초록 구간의 비율.
    /// 바늘은 왼쪽 끝에서 출발하고, 초록 구간은 막대 안에서 무작위로 놓인다. 끝나면 done(성공 여부)을 부른다.
    /// </summary>
    public void Begin(float period, float greenRatio, Action<bool> done)
    {
        this.period = Mathf.Max(period, 0.05f);
        greenRatio = Mathf.Clamp(greenRatio, 0.02f, 0.98f);
        greenMin = UnityEngine.Random.Range(0f, 1f - greenRatio);
        greenMax = greenMin + greenRatio;
        elapsed = 0f;
        resultElapsed = 0f;
        this.done = done;
        phase = Phase.Running;
        if (root != null) root.SetActive(true);
        if (title != null) title.text = titleText;
        if (result != null) result.gameObject.SetActive(false);
        Apply();
    }

    /// <summary>
    /// 바늘을 세운다 (클릭 입력, 테스트·스크립트용으로도 쓴다). 초록 구간 안이면 성공. 도는 중이 아니면 false를 돌려주고 아무것도 하지 않는다.
    /// 성공 여부는 <see cref="LastSucceeded"/>.
    /// </summary>
    public bool Stop()
    {
        if (phase != Phase.Running) return false;
        float v = NeedleValue;
        succeeded = v >= greenMin && v <= greenMax;
        phase = Phase.Result;
        resultElapsed = 0f;
        if (result != null)
        {
            result.text = succeeded ? successText : failText;
            result.color = succeeded ? successColor : failColor;
            result.gameObject.SetActive(true);
        }
        return true;
    }

    /// <summary>방금 바늘을 세운 결과가 성공이었는지.</summary>
    public bool LastSucceeded => succeeded;

    /// <summary>콜백 없이 접는다 (판이 끝나거나 다시 시작할 때).</summary>
    public void Cancel()
    {
        if (phase == Phase.Idle) return;
        Close();
        done = null;
    }

    private void OnClick(InputAction.CallbackContext _) => Stop();

    private void OnStateChanged(GameManager.GameState state)
    {
        if (IsOpen && state != GameManager.GameState.Minigame) Cancel();
    }

    private void Close()
    {
        phase = Phase.Idle;
        if (root != null) root.SetActive(false);
    }

    private void Update()
    {
        if (phase == Phase.Running)
        {
            elapsed += Time.unscaledDeltaTime;
            Apply();
        }
        else if (phase == Phase.Result)
        {
            resultElapsed += Time.unscaledDeltaTime;
            if (resultElapsed < resultTime) return;
            var callback = done;
            bool ok = succeeded;
            Close();
            done = null;
            callback?.Invoke(ok);
        }
    }

    private void Apply()
    {
        if (greenZone != null)
        {
            greenZone.anchorMin = new Vector2(greenMin, greenZone.anchorMin.y);
            greenZone.anchorMax = new Vector2(greenMax, greenZone.anchorMax.y);
        }
        if (needle != null)
        {
            float v = NeedleValue;
            needle.anchorMin = new Vector2(v, needle.anchorMin.y);
            needle.anchorMax = new Vector2(v, needle.anchorMax.y);
        }
    }
}

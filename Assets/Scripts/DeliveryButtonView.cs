using System;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// 영업 모드 웨딩케이크 배달 버튼 (HUD 캔버스). 판에 웨딩케이크가 있을 때만 누를 수 있고,
/// 지금 누르면 받을 보상("매출 +315 + 하트 1" / "매출 +315", 숫자는 배달 점수, 이름은 모드의 점수 이름)을 보여 준다.
/// 글자 위에는 배달원 그림(icon)을 두고, 누를 수 없을 때는 흐리게 칠한다.
/// 가게 평판이 꺼져 있으면(클래식, 시작 화면) 숨긴다. 규칙은 docs/game-design.md "영업 모드: 가게 평판".
/// </summary>
/// <remarks>
/// 버튼·글자·앞발은 씬에 미리 만들어 둔다. 판 위 조각은 머지·삭제로 매 프레임 바뀔 수 있어 LateUpdate에서 읽고,
/// 바뀔 때만 다시 칠한다.
/// 배달 연출 (#46): 누르면 GameManager.BeginDelivery로 케이크를 판에서 빼고, 화면 오른쪽 아래 밖에서
/// 커다란 흰 강아지 앞발이 쑥 뻗어 와 케이크를 탁 잡고(화면 흔들림) 버튼까지 끌고 간다. 버튼에 닿으면
/// CompleteDelivery(보상)와 함께 케이크가 사라지고 앞발은 빠지며, 버튼 안의 배달원이 오른쪽으로 슝 나갔다가 돌아온다.
/// 앞발은 팔이 늘어나는 9-slice 그림이라, 길이와 기울기를 매 프레임 "화면 밖 고정점 → 잡은 곳"에 맞춘다.
/// 연출이 끝날 때까지 버튼을 누를 수 없다. 시간은 일시정지 때만 멈춘다 (판매 중 시간 정지와는 상관없음).
/// 그사이 판이 끝나면(게임오버·다시 시작·판 나가기) GameManager가 케이크를 버리고, 이 뷰는 연출을 접는다.
/// </remarks>
public class DeliveryButtonView : MonoBehaviour
{
    private enum Phase { Idle, Reach, Grab, Drag, Retract, CourierOut, CourierIn }

    [SerializeField] private GameManager game;
    [Tooltip("배달 버튼 (보이기·누를 수 있음을 이 뷰가 정한다)")]
    [SerializeField] private Button button;
    [Tooltip("버튼 글자: 제목과 받을 보상")]
    [SerializeField] private TMP_Text label;
    [SerializeField] private string title = "웨딩케이크 배달";
    [Tooltip("하트가 최대보다 적을 때의 보상 글자. {0}은 배달 점수, {1}은 모드의 점수 이름")]
    [SerializeField] private string rewardWithHeart = "{1} +{0} + 하트 1";
    [Tooltip("하트가 꽉 찼을 때의 보상 글자. {0}은 배달 점수, {1}은 모드의 점수 이름")]
    [SerializeField] private string rewardScoreOnly = "{1} +{0}";
    [Tooltip("글자 위 배달원 그림. 누를 수 없을 때 disabledIconColor로 칠한다. 배달하면 오른쪽으로 빠져나갔다 돌아온다 (버튼에 RectMask2D)")]
    [SerializeField] private Image icon;
    [SerializeField] private Color disabledIconColor = new Color(1f, 1f, 1f, 0.45f);
    [Tooltip("보상 줄의 글자 크기")]
    [SerializeField, Min(1)] private int rewardSize = 24;

    [Header("배달 연출: 앞발")]
    [Tooltip("앞발 이미지 (ui_paw, Sliced, 피벗 위 가운데). 평소에는 꺼 둔다")]
    [SerializeField] private RectTransform paw;
    [SerializeField] private Camera worldCamera;
    [Tooltip("팔이 뻗어 나오는 화면 밖 고정점 (뷰포트 좌표, 0~1 밖)")]
    [SerializeField] private Vector2 pawAnchorViewport = new Vector2(1.12f, -0.4f);
    [Tooltip("앞발 그림 끝(발톱)이 잡은 곳(케이크 가운데)보다 얼마나 더 나가는지 (캔버스 단위). 음수면 못 미친다. 클수록 케이크를 깊이 덮는다")]
    [SerializeField] private float gripReach = -20f;
    [SerializeField, Min(0.01f)] private float reachDuration = 0.22f;
    [Tooltip("탁 잡을 때 눌림·화면 흔들림 시간")]
    [SerializeField, Min(0.01f)] private float grabDuration = 0.2f;
    [SerializeField, Min(0.01f)] private float dragDuration = 0.7f;
    [SerializeField, Min(0.01f)] private float retractDuration = 0.18f;
    [Tooltip("탁 잡을 때 화면 흔들림 세기 (월드 단위, 0이면 흔들지 않음)")]
    [SerializeField, Min(0f)] private float shakeStrength = 0.12f;

    [Header("배달 연출: 배달원")]
    [SerializeField, Min(0.01f)] private float courierOutDuration = 0.3f;
    [SerializeField, Min(0.01f)] private float courierInDuration = 0.3f;

    private bool shown;
    private bool interactable;
    private bool givesHeart;
    private int score;
    private bool painted;

    private Phase phase = Phase.Idle;
    private float phaseTime;
    private Piece cake;
    private Vector2 gripStart;    // 끌기 시작한 곳 (캔버스 좌표)
    private Vector2 grip;         // 지금 잡은 곳 (캔버스 좌표)
    private Vector2 pawBaseSize;
    private Vector2 iconHome;
    private Vector3 cameraHome;
    private bool shaking;

    /// <summary>배달 연출에서 앞발이 케이크를 탁 잡은 순간 (소리용).</summary>
    public event Action PawGrabbed;

    private bool Busy => phase != Phase.Idle;
    private RectTransform CanvasRect => (RectTransform)paw.parent;

    private void Awake()
    {
        button.onClick.AddListener(OnClicked);
        if (paw != null)
        {
            pawBaseSize = paw.sizeDelta;
            paw.gameObject.SetActive(false);
        }
        if (icon != null) iconHome = icon.rectTransform.anchoredPosition;
    }

    private void OnDestroy() => button.onClick.RemoveListener(OnClicked);

    private void OnEnable()
    {
        game.Restarted += StopDelivery;
        painted = false;
        Refresh();
    }

    private void OnDisable()
    {
        game.Restarted -= StopDelivery;
        StopDelivery();
    }

    private void LateUpdate()
    {
        Animate(game.IsPaused ? 0f : Time.unscaledDeltaTime);
        Refresh();
    }

    private void OnClicked()
    {
        if (Busy) return;
        if (paw == null || worldCamera == null)
        {
            game.Deliver(); // 연출 오브젝트가 없으면 바로 배달
            return;
        }
        cake = game.BeginDelivery();
        if (cake == null) return;
        grip = ToCanvas(worldCamera.WorldToScreenPoint(cake.transform.position));
        SetPhase(Phase.Reach);
        paw.gameObject.SetActive(true);
        Animate(0f);
    }

    private void Refresh()
    {
        bool show = game.ReputationEnabled;
        bool canDeliver = show && game.CanDeliver && !Busy;
        bool heart = show && game.DeliveryGivesHeart;
        int deliveryScore = show ? game.DeliveryScore : 0;
        if (painted && show == shown && canDeliver == interactable && heart == givesHeart && deliveryScore == score) return;

        painted = true;
        shown = show;
        interactable = canDeliver;
        givesHeart = heart;
        score = deliveryScore;

        if (button.gameObject.activeSelf != show) button.gameObject.SetActive(show);
        if (!show) return;
        button.interactable = canDeliver;
        // 배달하는 동안에는 배달원을 흐리게 하지 않는다 (출발하는 모습을 보여 준다).
        if (icon != null) icon.color = canDeliver || Busy ? Color.white : disabledIconColor;
        string reward = string.Format(heart ? rewardWithHeart : rewardScoreOnly, deliveryScore, game.ScoreName);
        label.text = $"{title}\n<size={rewardSize}>{reward}</size>";
    }

    // ---- 배달 연출 ----

    private void SetPhase(Phase next)
    {
        phase = next;
        phaseTime = 0f;
        painted = false; // 버튼 잠금·배달원 색을 다시 칠한다
    }

    private void Animate(float dt)
    {
        if (!Busy) return;

        // 판이 끝나 케이크가 버려졌으면(게임오버 등) 접는다.
        bool holding = phase == Phase.Reach || phase == Phase.Grab || phase == Phase.Drag;
        if (holding && (cake == null || game.DeliveringPiece != cake))
        {
            StopDelivery();
            return;
        }

        phaseTime += dt;
        switch (phase)
        {
            case Phase.Reach:
            {
                // 화면 밖 고정점에서 케이크까지 쑥 뻗어 온다 (살짝 지나쳤다 돌아옴).
                float k = Mathf.Clamp01(phaseTime / reachDuration);
                Vector2 target = CakeOnCanvas();
                PlacePaw(target, Mathf.LerpUnclamped(-0.9f, 0f, EaseOutBack(k)), 1f);
                if (k >= 1f)
                {
                    SetPhase(Phase.Grab);
                    StartShake();
                    PawGrabbed?.Invoke();
                }
                break;
            }
            case Phase.Grab:
            {
                // 탁: 앞발이 잠깐 눌렸다 펴지고 화면이 흔들린다.
                float k = Mathf.Clamp01(phaseTime / grabDuration);
                float squash = Mathf.Sin(k * Mathf.PI) * 0.1f;
                PlacePaw(CakeOnCanvas(), 0f, 1f - squash, 1f + squash);
                Shake(1f - k);
                if (k >= 1f)
                {
                    StopShake();
                    gripStart = CakeOnCanvas();
                    SetPhase(Phase.Drag);
                }
                break;
            }
            case Phase.Drag:
            {
                // 잡은 케이크를 버튼까지 끌고 간다 (처음엔 버티다 점점 빠르게).
                float k = Mathf.Clamp01(phaseTime / dragDuration);
                Vector2 target = ToCanvas(RectTransformUtility.WorldToScreenPoint(null, button.transform.position));
                grip = Vector2.LerpUnclamped(gripStart, target, EaseInBack(k));
                MoveCake(grip);
                PlacePaw(grip, 0f, 1f);
                if (k >= 1f)
                {
                    // 버튼에 닿음: 케이크와 함께 사라지고 보상, 앞발은 빠지고 배달원 출발.
                    game.CompleteDelivery(cake);
                    cake = null;
                    SetPhase(Phase.Retract);
                }
                break;
            }
            case Phase.Retract:
            {
                float k = Mathf.Clamp01(phaseTime / retractDuration);
                PlacePaw(grip, -EaseInCubic(k) * 1.1f, 1f);
                // 배달원은 앞발이 빠지는 동안 바로 출발한다.
                MoveCourier(EaseInCubic(Mathf.Clamp01(phaseTime / courierOutDuration)));
                if (k >= 1f)
                {
                    paw.gameObject.SetActive(false);
                    float carried = phaseTime;
                    SetPhase(Phase.CourierOut);
                    phaseTime = carried;
                }
                break;
            }
            case Phase.CourierOut:
            {
                float k = Mathf.Clamp01(phaseTime / courierOutDuration);
                MoveCourier(EaseInCubic(k));
                if (k >= 1f) SetPhase(Phase.CourierIn);
                break;
            }
            case Phase.CourierIn:
            {
                // 왼쪽에서 들어와 제자리로.
                float k = Mathf.Clamp01(phaseTime / courierInDuration);
                MoveCourier(-1f + EaseOutBack(k));
                if (k >= 1f)
                {
                    MoveCourier(0f);
                    SetPhase(Phase.Idle);
                }
                break;
            }
        }
    }

    /// <summary>
    /// 앞발을 놓는다. 잡은 곳 target, 고정점 쪽으로 물러난 정도 back (0 = 잡은 곳, -1 = 고정점까지 다 물러남),
    /// 눌림(가로·세로 배율).
    /// </summary>
    private void PlacePaw(Vector2 target, float back, float scaleY, float scaleX = 1f)
    {
        Vector2 anchor = ToCanvas(new Vector2(pawAnchorViewport.x * Screen.width, pawAnchorViewport.y * Screen.height));
        Vector2 toTarget = target - anchor;
        Vector2 dir = toTarget.sqrMagnitude > 1f ? toTarget.normalized : Vector2.up;
        Vector2 grabAt = target + toTarget * back;
        Vector2 tip = grabAt + dir * gripReach;
        float length = Mathf.Max(pawBaseSize.y, Vector2.Distance(anchor, tip));

        paw.anchoredPosition = tip;
        paw.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
        paw.sizeDelta = new Vector2(pawBaseSize.x, length);
        paw.localScale = new Vector3(scaleX, scaleY, 1f);
    }

    private void MoveCake(Vector2 canvasPoint)
    {
        if (cake == null) return;
        Vector2 screen = FromCanvas(canvasPoint);
        float depth = worldCamera.WorldToScreenPoint(cake.transform.position).z;
        var world = worldCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
        world.z = cake.transform.position.z;
        cake.transform.position = world;
    }

    // 배달원 가로 위치: 0 = 제자리, 1 = 버튼 오른쪽 밖, -1 = 버튼 왼쪽 밖.
    private void MoveCourier(float t)
    {
        if (icon == null) return;
        float width = ((RectTransform)button.transform).rect.width;
        icon.rectTransform.anchoredPosition = iconHome + new Vector2(t * width, 0f);
    }

    private Vector2 CakeOnCanvas() => cake != null ? ToCanvas(worldCamera.WorldToScreenPoint(cake.transform.position)) : grip;

    private Vector2 ToCanvas(Vector2 screen)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(CanvasRect, screen, null, out var local);
        // 앞발의 앵커가 캔버스 가운데이므로 로컬 좌표가 곧 anchoredPosition이다.
        return local;
    }

    private Vector2 FromCanvas(Vector2 local) => RectTransformUtility.WorldToScreenPoint(null, CanvasRect.TransformPoint(local));

    private void StartShake()
    {
        if (shakeStrength <= 0f || worldCamera == null) return;
        cameraHome = worldCamera.transform.localPosition;
        shaking = true;
    }

    private void Shake(float strength)
    {
        if (!shaking) return;
        var offset = UnityEngine.Random.insideUnitCircle * (shakeStrength * strength);
        worldCamera.transform.localPosition = cameraHome + new Vector3(offset.x, offset.y, 0f);
    }

    private void StopShake()
    {
        if (!shaking) return;
        worldCamera.transform.localPosition = cameraHome;
        shaking = false;
    }

    // 연출을 모두 접는다 (다시 시작·판이 끝남·꺼짐). 끌려가던 케이크는 GameManager가 버린다.
    private void StopDelivery()
    {
        StopShake();
        cake = null;
        if (paw != null) paw.gameObject.SetActive(false);
        MoveCourier(0f);
        if (phase != Phase.Idle) SetPhase(Phase.Idle);
    }

    private static float EaseInCubic(float k) => k * k * k;

    private static float EaseOutBack(float k)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float x = k - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }

    private static float EaseInBack(float k)
    {
        const float c1 = 0.6f, c3 = c1 + 1f;
        return c3 * k * k * k - c1 * k * k;
    }
}

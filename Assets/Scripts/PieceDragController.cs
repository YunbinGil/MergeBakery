using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 강아지 앞발 드래그 (#89): 판의 조각을 집어 오븐에 넣는 공통 조작. 무엇을 집을 수 있는지는 호출하는 쪽이
/// <see cref="GameManager.SetDragFilter"/>로 정하고, 집을 수 있는 조각은 외곽선이 은은하게 빛난다.
/// 집을 수 있는 조각을 누르면 오븐 둘레도 조각과 같은 빨간 글로우로 깜빡여 놓을 자리를 알린다 (#103).
/// 집을 수 있는 조각을 누르면 배달 연출의 흰 강아지 앞발이 뻗어 와 조각을 잡고, 버튼을 누른 채 포인터를 따라간다.
/// 오븐 위에서 놓으면 앞발이 조각을 오븐에 넣고 사라지며 <see cref="GameManager.PieceDragEnded"/>로 결과를 알리고,
/// 다른 곳에서 놓거나 Esc를 누르면 조각은 집었던 자리로 돌아간다.
/// </summary>
/// <remarks>
/// HUD 캔버스에 둔다. 앞발(ui_paw, 9-slice)은 씬에 미리 만들어 두고 평소에는 꺼 둔다 (DeliveryButtonView의 앞발과 같은 방식:
/// 길이와 기울기를 매 프레임 "화면 밖 고정점 → 잡은 곳"에 맞춘다).
/// 집는 순간 <see cref="GameManager.BeginPieceDrag"/>로 시간이 멈추고(드롭·머지·판정·굽기·주문·이벤트 시간) 조각이 판 물리에서
/// 빠진다. 연출은 실제 시간(unscaledDeltaTime)으로 흐른다. 오븐에 넣거나 되돌리는 연출이 끝나면 시간이 다시 흐른다.
/// 앞발이 빠지는 짧은 연출은 시간이 다시 흐른 뒤에 이어 간다. 판이 끝나면 연출을 접는다.
/// 이 클릭으로는 드롭하지 않는다 (<see cref="IsGrabbableAt"/>을 Dropper가 본다).
/// </remarks>
public class PieceDragController : MonoBehaviour
{
    private enum Phase { Idle, Reach, Follow, Insert, Return, Retract }

    [SerializeField] private GameManager game;
    [SerializeField] private OvenView oven;
    [SerializeField] private Camera worldCamera;
    [Tooltip("Gameplay/Aim (포인터 위치)")]
    [SerializeField] private InputActionReference pointAction;
    [Tooltip("Gameplay/Drop (눌렀을 때 집고, 뗐을 때 놓는다)")]
    [SerializeField] private InputActionReference clickAction;
    [Tooltip("생쥐를 누른 클릭은 조각을 집지 않는다 (#91). 비워 두면 항상 집는다")]
    [SerializeField] private MouseRaid mouseRaid;

    [Header("앞발")]
    [Tooltip("앞발 이미지 (ui_paw, Sliced, 피벗 위 가운데). 평소에는 꺼 둔다")]
    [SerializeField] private RectTransform paw;
    [Tooltip("팔이 뻗어 나오는 화면 밖 고정점 (뷰포트 좌표, 0~1 밖)")]
    [SerializeField] private Vector2 pawAnchorViewport = new Vector2(1.12f, -0.4f);
    [Tooltip("앞발 그림 끝(발톱)이 잡은 곳(조각 가운데)보다 얼마나 더 나가는지 (캔버스 단위). 음수면 못 미친다")]
    [SerializeField] private float gripReach = -20f;

    [Header("연출 시간 (초)")]
    [SerializeField, Min(0.01f)] private float reachDuration = 0.14f;
    [SerializeField, Min(0.01f)] private float insertDuration = 0.28f;
    [SerializeField, Min(0.01f)] private float returnDuration = 0.2f;
    [SerializeField, Min(0.01f)] private float retractDuration = 0.16f;
    [Tooltip("오븐에 넣을 때 조각 그림이 줄어드는 배율")]
    [SerializeField, Range(0.1f, 1f)] private float insertEndScale = 0.5f;

    private readonly InputAction cancelAction = new InputAction("CancelDrag", InputActionType.Button, "<Keyboard>/escape");
    private readonly Collider2D[] hits = new Collider2D[16];
    private Phase phase = Phase.Idle;
    private float phaseTime;
    private Piece piece;
    private Vector2 grabOffset;     // 조각 가운데 - 집은 때의 포인터 (월드)
    private Vector2 moveFrom;       // 넣기·되돌리기 연출의 시작 자리 (월드)
    private Vector2 moveTo;
    private Vector2 pawGrip;        // 앞발이 잡은 곳 (캔버스)
    private Vector2 pawBaseSize;

    /// <summary>앞발이 조각을 잡은 순간 (소리용).</summary>
    public event Action PawGrabbed;
    /// <summary>앞발 연출이 도는 중인지 (집기 ~ 앞발이 빠질 때까지).</summary>
    public bool IsBusy => phase != Phase.Idle;

    private RectTransform CanvasRect => (RectTransform)paw.parent;

    private void Awake()
    {
        if (paw == null) return;
        pawBaseSize = paw.sizeDelta;
        paw.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        clickAction.action.performed += OnPressed;
        clickAction.action.canceled += OnReleased;
        cancelAction.performed += OnCancelPerformed;
        cancelAction.Enable();
        game.Restarted += StopAll;
        game.StateChanged += OnStateChanged;
    }

    private void OnDisable()
    {
        clickAction.action.performed -= OnPressed;
        clickAction.action.canceled -= OnReleased;
        cancelAction.performed -= OnCancelPerformed;
        cancelAction.Disable();
        game.Restarted -= StopAll;
        game.StateChanged -= OnStateChanged;
        StopAll();
    }

    private void OnDestroy() => cancelAction.Dispose();

    // 포인터가 집을 수 있는 조각 위에 있을 때만 그 조각이 빛난다.
    private void Update()
    {
        if (pointAction == null) return;
        Piece hover = phase == Phase.Idle && !UiPointer.IsOverUi(pointAction.action.ReadValue<Vector2>())
            ? GrabbableAt(pointAction.action.ReadValue<Vector2>())
            : null;
        game.SetGrabHover(hover);
    }

    /// <summary>화면 위치에 지금 앞발로 집을 수 있는 조각이 있으면 돌려준다. 없으면 null.</summary>
    public Piece GrabbableAt(Vector2 screenPosition)
    {
        if (!game.IsPlaying || worldCamera == null) return null;
        Vector2 world = worldCamera.ScreenToWorldPoint(screenPosition);
        int count = Physics2D.OverlapPointNonAlloc(world, hits);
        for (int i = 0; i < count; i++)
            if (hits[i].TryGetComponent(out Piece p) && game.CanGrab(p)) return p;
        return null;
    }

    /// <summary>화면 위치가 집을 수 있는 조각 위인지. Dropper가 이 클릭을 드롭으로 쓰지 않으려고 본다.</summary>
    public bool IsGrabbableAt(Vector2 screenPosition) => !UiPointer.IsOverUi(screenPosition) && GrabbableAt(screenPosition) != null;

    /// <summary>
    /// 조각을 집는 연출을 시작한다 (테스트·스크립트용으로도 쓴다). pointerWorld는 지금 포인터의 월드 좌표.
    /// 집을 수 없거나 연출 중이면 false.
    /// </summary>
    public bool Grab(Piece target, Vector2 pointerWorld)
    {
        if (phase != Phase.Idle || paw == null || !game.BeginPieceDrag(target)) return false;

        piece = target;
        grabOffset = (Vector2)piece.transform.position - pointerWorld;
        pawGrip = CanvasOf(piece.transform.position);
        SetPhase(Phase.Reach);
        if (oven != null) oven.SetDropGlow(true);
        paw.gameObject.SetActive(true);
        Animate(0f);
        return true;
    }

    /// <summary>
    /// 조각을 놓는다 (테스트·스크립트용으로도 쓴다). 오븐 위(inOven)면 넣는 연출, 아니면 되돌리는 연출.
    /// 끌고 있지 않으면 false.
    /// </summary>
    public bool Release(bool inOven)
    {
        if (phase != Phase.Reach && phase != Phase.Follow) return false;
        moveFrom = piece.transform.position;
        moveTo = inOven ? oven.InsertPoint : game.DraggedHome;
        SetPhase(inOven ? Phase.Insert : Phase.Return);
        return true;
    }

    private void OnPressed(InputAction.CallbackContext _)
    {
        if (phase != Phase.Idle || !game.IsPlaying) return;
        Vector2 screen = pointAction.action.ReadValue<Vector2>();
        if (UiPointer.IsOverUi(screen)) return;
        if (mouseRaid != null && mouseRaid.IsMouseAt(screen)) return;
        var target = GrabbableAt(screen);
        if (target == null) return;
        Grab(target, worldCamera.ScreenToWorldPoint(screen));
    }

    private void OnReleased(InputAction.CallbackContext _)
    {
        if (phase != Phase.Reach && phase != Phase.Follow) return;
        Release(oven != null && oven.Contains(PointerWorld()));
    }

    private void OnCancelPerformed(InputAction.CallbackContext _) => Release(false);

    private void OnStateChanged(GameManager.GameState state)
    {
        // 끌던 중 판이 끝나거나 화면이 바뀌면(드래그 상태에서 나갔는데 우리가 끝낸 것이 아니면) 접는다.
        bool holding = phase == Phase.Reach || phase == Phase.Follow || phase == Phase.Insert || phase == Phase.Return;
        if (holding && !game.IsDragging) StopAll();
    }

    private Vector2 PointerWorld() => worldCamera.ScreenToWorldPoint(pointAction.action.ReadValue<Vector2>());

    private void LateUpdate()
    {
        Animate(game.IsPaused ? 0f : Time.unscaledDeltaTime);
    }

    private void SetPhase(Phase next)
    {
        phase = next;
        phaseTime = 0f;
    }

    private void Animate(float dt)
    {
        if (phase == Phase.Idle) return;
        phaseTime += dt;

        switch (phase)
        {
            case Phase.Reach:
            {
                // 화면 밖 고정점에서 조각까지 쑥 뻗어 와 탁 잡는다.
                float k = Mathf.Clamp01(phaseTime / reachDuration);
                PlacePaw(CanvasOf(piece.transform.position), -(1f - EaseOutCubic(k)) * 0.9f, 1f);
                if (k >= 1f)
                {
                    SetPhase(Phase.Follow);
                    PawGrabbed?.Invoke();
                }
                break;
            }
            case Phase.Follow:
            {
                // 포인터를 따라간다. 오븐 위에서는 오븐이 밝아진다.
                Vector2 pointer = PointerWorld();
                game.MoveDraggedPiece(pointer + grabOffset);
                PlacePaw(CanvasOf(piece.transform.position), 0f, 1f);
                if (oven != null) oven.SetHover(oven.Contains(pointer));
                break;
            }
            case Phase.Insert:
            {
                // 오븐 입구로 끌고 가며 조각이 작아진다. 다 들어가면 결과를 알리고 시간이 다시 흐른다.
                float k = Mathf.Clamp01(phaseTime / insertDuration);
                float e = k * k * (3f - 2f * k);
                game.MoveDraggedPiece(Vector2.Lerp(moveFrom, moveTo, e));
                piece.Visual.localScale = Vector3.one * Mathf.Lerp(1f, insertEndScale, e);
                PlacePaw(CanvasOf(piece.transform.position), 0f, 1f);
                if (k >= 1f) Finish(true);
                break;
            }
            case Phase.Return:
            {
                float k = Mathf.Clamp01(phaseTime / returnDuration);
                float e = 1f - (1f - k) * (1f - k);
                game.MoveDraggedPiece(Vector2.Lerp(moveFrom, moveTo, e));
                PlacePaw(CanvasOf(piece.transform.position), 0f, 1f);
                if (k >= 1f) Finish(false);
                break;
            }
            case Phase.Retract:
            {
                // 조각을 놓은 앞발이 화면 밖으로 빠진다 (시간은 이미 흐르는 중).
                float k = Mathf.Clamp01(phaseTime / retractDuration);
                PlacePaw(pawGrip, -EaseInCubic(k) * 1.1f, 1f);
                if (k >= 1f) StopAll();
                break;
            }
        }
    }

    // 조각을 놓는 연출이 끝났다: 결과를 알리고(시간이 다시 흐름) 앞발을 뺀다.
    private void Finish(bool inOven)
    {
        pawGrip = CanvasOf(piece.transform.position);
        if (oven != null)
        {
            oven.SetHover(false);
            oven.SetDropGlow(false);
        }
        SetPhase(Phase.Retract); // 상태 변경 알림(OnStateChanged)이 연출을 접지 않게 먼저 바꾼다
        piece = null;
        game.EndPieceDrag(inOven);
    }

    // 연출을 모두 접는다 (다시 시작·판이 끝남·꺼짐·연출 끝).
    private void StopAll()
    {
        if (oven != null)
        {
            oven.SetHover(false);
            oven.SetDropGlow(false);
        }
        piece = null;
        if (paw != null) paw.gameObject.SetActive(false);
        phase = Phase.Idle;
        phaseTime = 0f;
    }

    /// <summary>
    /// 앞발을 놓는다. 잡은 곳 target, 고정점 쪽으로 물러난 정도 back (0 = 잡은 곳, -1 = 고정점까지 다 물러남), 세로 눌림 배율.
    /// </summary>
    private void PlacePaw(Vector2 target, float back, float scaleY)
    {
        pawGrip = target;
        Vector2 anchor = CanvasFromScreen(new Vector2(pawAnchorViewport.x * Screen.width, pawAnchorViewport.y * Screen.height));
        Vector2 toTarget = target - anchor;
        Vector2 dir = toTarget.sqrMagnitude > 1f ? toTarget.normalized : Vector2.up;
        Vector2 grabAt = target + toTarget * back;
        Vector2 tip = grabAt + dir * gripReach;
        float length = Mathf.Max(pawBaseSize.y, Vector2.Distance(anchor, tip));

        paw.anchoredPosition = tip;
        paw.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
        paw.sizeDelta = new Vector2(pawBaseSize.x, length);
        paw.localScale = new Vector3(1f, scaleY, 1f);
    }

    private Vector2 CanvasOf(Vector3 world) => CanvasFromScreen(worldCamera.WorldToScreenPoint(world));

    private Vector2 CanvasFromScreen(Vector2 screen)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(CanvasRect, screen, null, out var local);
        // 앞발의 앵커가 캔버스 가운데이므로 로컬 좌표가 곧 anchoredPosition이다.
        return local;
    }

    private static float EaseOutCubic(float k) => 1f - (1f - k) * (1f - k) * (1f - k);
    private static float EaseInCubic(float k) => k * k * k;
}

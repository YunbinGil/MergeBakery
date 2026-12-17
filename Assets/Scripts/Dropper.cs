using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 포인터 좌우 위치로 드롭 위치를 옮기고, 드롭 입력에 조각을 떨어뜨린다. 다음 조각을 미리 보여 준다.
/// 어떤 조각(종류 + 단계)이 나올지는 DropPicker가 GameManager의 규칙 세트에 따라 정한다.
/// </summary>
public class Dropper : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private InputActionReference aimAction;
    [SerializeField] private InputActionReference dropAction;
    [SerializeField] private SpriteRenderer currentPreview;
    [SerializeField] private SpriteRenderer nextPreview;
    [Tooltip("앞발로 집을 수 있는 조각을 누른 클릭은 드롭하지 않는다 (#89). 비워 두면 항상 드롭")]
    [SerializeField] private PieceDragController pieceDrag;
    [Tooltip("예열 중 풀무를 누른 클릭은 드롭하지 않는다 (#93). 비워 두면 항상 드롭")]
    [SerializeField] private OvenPreheat preheat;
    [Tooltip("생쥐를 누른 클릭은 드롭하지 않는다 (#91). 비워 두면 항상 드롭")]
    [SerializeField] private MouseRaid mouseRaid;

    [Header("드롭 범위 (월드 좌표, 컨테이너 안쪽)")]
    [SerializeField] private float minX = -3.5f;
    [SerializeField] private float maxX = 3.5f;
    [SerializeField] private float dropY = 4.3f;
    [SerializeField] private float cooldown = 0.5f;

    private DropSpec current;
    private DropSpec next;
    private float readyTime;
    private float aimX;
    // 플레이 중 스크립트가 다시 컴파일되면 picker(직렬화되지 않음)는 null이 되고 Awake는 다시 불리지 않는다.
    // pickerRules는 살아남으므로 규칙 비교만으로는 모른다. EnsurePicker가 둘 다 본다.
    private DropPicker picker;
    private RuleSet pickerRules;

    public DropSpec Current => current;
    public DropSpec Next => next;
    /// <summary>현재 조각의 단계. 특수 조각이면 -1.</summary>
    public int CurrentTier => current.Tier;
    /// <summary>다음 조각의 단계. 특수 조각이면 -1.</summary>
    public int NextTier => next.Tier;
    /// <summary>현재·다음 조각이 한 번이라도 채워졌으면 true (Start 이후).</summary>
    public bool IsQueueReady { get; private set; }
    /// <summary>현재 조각 미리보기가 보이는지 (플레이 중, 쿨다운이 끝났고, 드롭 자리가 비었을 때). 가이드선용.</summary>
    public bool IsPreviewVisible => currentPreview.enabled;
    /// <summary>현재 조각이 떨어질 자리 (미리보기 중심, 월드 좌표). 가이드선용.</summary>
    public Vector2 PreviewPosition => currentPreview.transform.position;
    /// <summary>현재 조각의 반지름 (월드 단위). 가이드선용.</summary>
    public float CurrentRadius => game.Config.RadiusOf(current);

    /// <summary>다음 조각이 바뀌었을 때 (드롭, 재시작, 처음 채울 때). 인자는 새 다음 조각.</summary>
    public event Action<DropSpec> NextChanged;
    /// <summary>조각을 떨어뜨렸을 때 (떨어뜨린 조각). 소리용.</summary>
    public event Action<DropSpec> Dropped;

    private void Awake()
    {
        EnsurePicker();
    }

    // 오븐이 고장 난 동안은 반죽이 나올 확률이 줄어든다 (#90).
    private DropSpec PickNext()
    {
        picker.DoughChanceScale = game.BakingHalted ? game.Rules.BrokenDoughChanceScale : 1f;
        return picker.Pick();
    }

    // 지금 규칙 세트로 뽑는 DropPicker가 없으면(처음, 모드를 바꿈, 플레이 중 재컴파일) 새로 만든다.
    private void EnsurePicker()
    {
        if (picker != null && pickerRules == game.Rules) return;
        pickerRules = game.Rules;
        picker = new DropPicker(game.Config, pickerRules);
    }

    private void OnEnable()
    {
        EnsurePicker();
        aimAction.action.Enable();
        dropAction.action.Enable();
        dropAction.action.performed += OnDropPerformed;
        game.Restarted += ResetQueue;
    }

    private void OnDisable()
    {
        dropAction.action.performed -= OnDropPerformed;
        aimAction.action.Disable();
        dropAction.action.Disable();
        game.Restarted -= ResetQueue;
    }

    private void Start()
    {
        ResetQueue();
    }

    private void Update()
    {
        aimX = ReadAimX();

        float x = ClampX(aimX, current);
        currentPreview.transform.position = new Vector3(x, dropY, 0f);
        currentPreview.enabled = game.IsPlaying && Time.time >= readyTime && !IsSpawnBlocked(x, current);
        // 모드를 고르기 전(타이틀·모드 선택)에는 다음 조각을 보여 주지 않는다 (모드를 고르면 그 규칙으로 큐를 다시 채운다).
        nextPreview.enabled = game.HasStarted;
    }

    // performed는 이번 프레임 Update보다 먼저 불리므로, 지난 프레임의 aimX 대신 지금 포인터 위치를 읽는다.
    // 주문 카드 같은 UI를 누른 클릭은 드롭하지 않는다.
    private void OnDropPerformed(InputAction.CallbackContext _)
    {
        Vector2 screen = aimAction.action.ReadValue<Vector2>();
        if (UiPointer.IsOverUi(screen)) return;
        if (pieceDrag != null && pieceDrag.IsGrabbableAt(screen)) return;
        if (preheat != null && preheat.IsBellowsAt(screen)) return;
        if (mouseRaid != null && mouseRaid.IsMouseAt(screen)) return;
        DropAt(ReadAimX());
    }

    private float ReadAimX()
    {
        Vector2 screen = aimAction.action.ReadValue<Vector2>();
        return worldCamera.ScreenToWorldPoint(screen).x;
    }

    /// <summary>주어진 월드 X에 현재 조각을 떨어뜨린다. 쿨다운 중, 게임오버, 드롭 자리에 다른 조각이 있으면 false.</summary>
    public bool DropAt(float worldX)
    {
        if (!game.IsPlaying || Time.time < readyTime) return false;

        float x = ClampX(worldX, current);
        if (IsSpawnBlocked(x, current)) return false;

        game.SpawnPiece(current, new Vector2(x, dropY));
        Dropped?.Invoke(current);
        current = next;
        next = PickNext();
        readyTime = Time.time + cooldown;
        RefreshPreviews();
        return true;
    }

    /// <summary>드롭 자리에 이미 조각이 있으면 true. 겹친 채로 생기면 서로 튕겨 나간다.</summary>
    private bool IsSpawnBlocked(float x, DropSpec spec)
    {
        float r = game.Config.RadiusOf(spec);
        foreach (var hit in Physics2D.OverlapCircleAll(new Vector2(x, dropY), r))
        {
            if (hit.TryGetComponent(out Piece _)) return true;
        }
        return false;
    }

    private float ClampX(float x, DropSpec spec)
    {
        float r = game.Config.RadiusOf(spec);
        return Mathf.Clamp(x, minX + r, maxX - r);
    }

    // 재시작마다 부른다. 모드를 골라 규칙 세트가 바뀌었으면 그 규칙으로 뽑는 DropPicker를 새로 만든다.
    private void ResetQueue()
    {
        EnsurePicker();
        picker.Reset();
        current = PickNext();
        next = PickNext();
        readyTime = 0f;
        IsQueueReady = true;
        RefreshPreviews();
    }

    private void RefreshPreviews()
    {
        game.Config.ApplyLook(currentPreview, current);
        game.Config.ApplyLook(nextPreview, next);
        NextChanged?.Invoke(next);
    }
}

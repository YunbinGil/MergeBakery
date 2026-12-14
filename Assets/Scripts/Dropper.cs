using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 포인터 좌우 위치로 드롭 위치를 옮기고, 드롭 입력에 조각을 떨어뜨린다. 다음 조각을 미리 보여 준다.
/// </summary>
public class Dropper : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private InputActionReference aimAction;
    [SerializeField] private InputActionReference dropAction;
    [SerializeField] private SpriteRenderer currentPreview;
    [SerializeField] private SpriteRenderer nextPreview;

    [Header("드롭 범위 (월드 좌표, 컨테이너 안쪽)")]
    [SerializeField] private float minX = -3.5f;
    [SerializeField] private float maxX = 3.5f;
    [SerializeField] private float dropY = 4.3f;
    [SerializeField] private float cooldown = 0.5f;

    private int currentTier;
    private int nextTier;
    private float readyTime;
    private float aimX;

    public int CurrentTier => currentTier;
    public int NextTier => nextTier;

    private void OnEnable()
    {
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
        Vector2 screen = aimAction.action.ReadValue<Vector2>();
        aimX = worldCamera.ScreenToWorldPoint(screen).x;

        float x = ClampX(aimX, currentTier);
        currentPreview.transform.position = new Vector3(x, dropY, 0f);
        currentPreview.enabled = game.IsPlaying && Time.time >= readyTime;
    }

    private void OnDropPerformed(InputAction.CallbackContext _) => DropAt(aimX);

    /// <summary>주어진 월드 X에 현재 조각을 떨어뜨린다. 쿨다운 중이거나 게임오버면 false.</summary>
    public bool DropAt(float worldX)
    {
        if (!game.IsPlaying || Time.time < readyTime) return false;

        game.SpawnPiece(currentTier, new Vector2(ClampX(worldX, currentTier), dropY));
        currentTier = nextTier;
        nextTier = game.Config.RandomDropTier();
        readyTime = Time.time + cooldown;
        RefreshPreviews();
        return true;
    }

    private float ClampX(float x, int tier)
    {
        float r = game.Config.Get(tier).radius;
        return Mathf.Clamp(x, minX + r, maxX - r);
    }

    private void ResetQueue()
    {
        currentTier = game.Config.RandomDropTier();
        nextTier = game.Config.RandomDropTier();
        readyTime = 0f;
        RefreshPreviews();
    }

    private void RefreshPreviews()
    {
        game.Config.ApplyLook(currentPreview, currentTier);
        game.Config.ApplyLook(nextPreview, nextTier);
    }
}

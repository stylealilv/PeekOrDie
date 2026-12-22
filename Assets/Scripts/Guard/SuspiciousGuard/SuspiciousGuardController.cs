
using UnityEngine;

[RequireComponent(typeof(SuspiciousGuardMovement))]
[RequireComponent(typeof(SuspiciousGuardDetection))]
[RequireComponent(typeof(GuardHearing))]
[RequireComponent(typeof(GuardAlertUI))]
public class SuspiciousGuardController : MonoBehaviour
{
    private enum GuardState
    {
        Idle,
        Investigate,
        Search,
        Chase,
        LostSightSearch,
        Return
    }

    [Header("References")]
    [SerializeField] private Transform player;

    [Header("Lost Sight Settings")]
    [SerializeField] private float lostSightSearchDuration = 0.35f;

    private SuspiciousGuardMovement guardMovement;
    private SuspiciousGuardDetection guardDetection;
    private GuardHearing guardHearing;
    private GuardAlertUI guardAlertUI;
    private GuardVision guardVision;

    private GuardState currentState = GuardState.Idle;

    private float lostSightSearchTimer;

    private void Awake()
    {
        guardMovement = GetComponent<SuspiciousGuardMovement>();
        guardDetection = GetComponent<SuspiciousGuardDetection>();
        guardHearing = GetComponent<GuardHearing>();
        guardAlertUI = GetComponent<GuardAlertUI>();

        guardVision =
            GetComponentInChildren<GuardVision>(true);
    }

    private void Start()
    {
        if (player == null)
        {
            Debug.LogError(
                "SuspiciousGuardController: Chưa gán Player!",
                this
            );

            enabled = false;
            return;
        }

        if (guardVision == null)
        {
            Debug.LogError(
                "SuspiciousGuardController: Không tìm thấy GuardVision trong các object con!",
                this
            );

            enabled = false;
            return;
        }

        UpdateAlert();

        Debug.Log($"SuspiciousGuard State: {currentState}");
    }

    private void Update()
    {
        // Phát hiện Player ở mọi trạng thái, ngoại trừ Chase.
        if (currentState != GuardState.Chase &&
            currentState != GuardState.LostSightSearch &&
            guardDetection.IsPlayerDetected)
        {
            lostSightSearchTimer = 0f;

            guardMovement.StartChasing(player);

            ChangeState(GuardState.Chase);
            return;
        }

        switch (currentState)
        {
            case GuardState.Idle:
                HandleIdleState();
                break;

            case GuardState.Investigate:
                HandleInvestigateState();
                break;

            case GuardState.Search:
                HandleSearchState();
                break;

            case GuardState.Chase:
                HandleChaseState();
                break;

            case GuardState.LostSightSearch:
                HandleLostSightSearchState();
                break;

            case GuardState.Return:
                HandleReturnState();
                break;
        }
    }

    // ==========================================
    // IDLE
    // ==========================================

    private void HandleIdleState()
    {
        if (guardHearing.TryGetHeardNoise(out Vector2 noisePosition))
        {
            guardMovement.StartInvestigation(noisePosition);
            ChangeState(GuardState.Investigate);
        }
    }

    // ==========================================
    // INVESTIGATE
    // ==========================================

    private void HandleInvestigateState()
    {
        if (guardHearing.TryGetHeardNoise(out Vector2 noisePosition))
        {
            guardMovement.StartInvestigation(noisePosition);
        }

        if (guardMovement.IsSearching)
        {
            ChangeState(GuardState.Search);
        }
    }

    // ==========================================
    // SEARCH
    // ==========================================

    private void HandleSearchState()
    {
        if (guardHearing.TryGetHeardNoise(out Vector2 noisePosition))
        {
            guardMovement.StartInvestigation(noisePosition);
            ChangeState(GuardState.Investigate);
            return;
        }

        if (guardMovement.HasFinishedSearch)
        {
            guardMovement.BeginReturnToOrigin();
            ChangeState(GuardState.Return);
        }
    }

    // ==========================================
    // CHASE
    // ==========================================

    private void HandleChaseState()
    {
        // Bỏ qua tiếng động trong lúc Chase.
        guardHearing.TryGetHeardNoise(out _);

        if (guardMovement.IsReturning)
        {
            ChangeState(GuardState.Return);
            return;
        }

        // Player bị tường che khuất.
        if (guardDetection.IsVisionBlocked)
        {
            BeginLostSightSearch();
        }
    }

    // ==========================================
    // LOST SIGHT SEARCH
    // ==========================================

    private void BeginLostSightSearch()
    {
        lostSightSearchTimer = 0f;

        guardMovement.BeginLostSightSearch();

        guardVision.BeginLostSightSweep();

        ChangeState(GuardState.LostSightSearch);

        Debug.Log("[SuspiciousGuard] Mất dấu Player. SEARCH!");
    }

    private void HandleLostSightSearchState()
    {
        // Player xuất hiện lại trong tầm nhìn.
        if (guardDetection.IsPlayerVisible)
        {
            EndLostSightSearch();

            guardMovement.StartChasing(player);

            ChangeState(GuardState.Chase);
            return;
        }

        lostSightSearchTimer += Time.deltaTime;

        if (lostSightSearchTimer >= lostSightSearchDuration)
        {
            EndLostSightSearch();

            guardMovement.BeginReturnToOrigin();

            ChangeState(GuardState.Return);

            Debug.Log("[SuspiciousGuard] Không tìm thấy Player. RETURN!");
        }
    }

    private void EndLostSightSearch()
    {
        guardVision.EndLostSightSweep();

        guardMovement.EndLostSightSearch();

        lostSightSearchTimer = 0f;
    }

    // ==========================================
    // RETURN
    // ==========================================

    private void HandleReturnState()
    {
        guardHearing.TryGetHeardNoise(out _);

        if (!guardMovement.IsReturning)
        {
            ChangeState(GuardState.Idle);
        }
    }

    // ==========================================
    // STATE MANAGEMENT
    // ==========================================

    private void ChangeState(GuardState newState)
    {
        if (currentState == newState)
            return;

        currentState = newState;

        UpdateAlert();

        Debug.Log($"SuspiciousGuard State: {currentState}");
    }

    private void UpdateAlert()
    {
        if (guardAlertUI == null)
            return;

        switch (currentState)
        {
            case GuardState.Idle:
            case GuardState.Return:
                guardAlertUI.SetAlertState(GuardAlertState.None);
                break;

            case GuardState.Investigate:
            case GuardState.Search:
            case GuardState.LostSightSearch:
                guardAlertUI.SetAlertState(GuardAlertState.Suspicious);
                break;

            case GuardState.Chase:
                guardAlertUI.SetAlertState(GuardAlertState.Chase);
                break;
        }
    }

    // ==========================================
    // SAVE / RESTORE
    // ==========================================

    public void CaptureSaveState(SaveableEntityData data)
    {
        if (data == null)
            return;

        data.hasSuspiciousGuardControllerState = true;

        data.suspiciousGuardControllerState =
            (int)currentState;

        data.suspiciousGuardLostSightTimer =
            lostSightSearchTimer;
    }

    public void RestoreSaveState(SaveableEntityData data)
    {
        if (data == null ||
            !data.hasSuspiciousGuardControllerState)
        {
            return;
        }

        // Enum hợp lệ từ Idle (0) đến Return (5).
        int savedState = data.suspiciousGuardControllerState;

        if (savedState < (int)GuardState.Idle ||
            savedState > (int)GuardState.Return)
        {
            Debug.LogWarning(
                $"[{name}] Saved SuspiciousGuard state không hợp lệ: {savedState}. Chuyển về Idle."
            );

            currentState = GuardState.Idle;
        }
        else
        {
            // Gán trực tiếp, không gọi ChangeState.
            // Tránh phát sinh thay đổi trạng thái ngoài ý muốn.
            currentState = (GuardState)savedState;
        }

        lostSightSearchTimer = Mathf.Max(
            0f,
            data.suspiciousGuardLostSightTimer
        );

        // Kết nối lại Player nếu Guard đang Chase.
        if (currentState == GuardState.Chase &&
            guardMovement != null)
        {
            guardMovement.SetRestoredChaseTarget(player);
        }

        // Cập nhật UI theo trạng thái đã khôi phục.
        UpdateAlert();

        Debug.Log(
            $"[{name}] RESTORE SuspiciousGuard State: {currentState} | " +
            $"LostSightTimer: {lostSightSearchTimer}"
        );
    }

    private void OnDisable()
    {
        if (guardVision != null)
            guardVision.EndLostSightSweep();

        if (guardMovement != null)
            guardMovement.EndLostSightSearch();
    }
}

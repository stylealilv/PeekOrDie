
using UnityEngine;

[RequireComponent(typeof(GuardMovement))]
[RequireComponent(typeof(GuardDetection))]
[RequireComponent(typeof(GuardAlertUI))]
public class GuardController : MonoBehaviour
{
    private enum GuardState
    {
        Patrol,
        Chase,
        Search,
        Return
    }

    [Header("References")]
    [SerializeField] private Transform player;

    [Header("Lost Sight Settings")]
    [SerializeField] private float lostSightSearchDuration = 0.35f;

    private GuardMovement guardMovement;
    private GuardDetection guardDetection;
    private GuardAlertUI guardAlertUI;

    private GuardState currentState = GuardState.Patrol;

    private bool waitForPlayerToLeaveVision;
    private float lostSightSearchTimer;

    private void Awake()
    {
        guardMovement = GetComponent<GuardMovement>();
        guardDetection = GetComponent<GuardDetection>();
        guardAlertUI = GetComponent<GuardAlertUI>();
    }

    private void Start()
    {
        if (player == null)
        {
            Debug.LogError("GuardController: Chưa gán Player!", this);
            enabled = false;
            return;
        }

        currentState = GuardState.Patrol;

        guardMovement.SetChasing(false, null);
        guardMovement.SetSearching(false);

        UpdateAlert();
    }

    private void Update()
    {
        switch (currentState)
        {
            case GuardState.Patrol:
                HandlePatrolState();
                break;

            case GuardState.Chase:
                HandleChaseState();
                break;

            case GuardState.Search:
                HandleSearchState();
                break;

            case GuardState.Return:
                HandleReturnState();
                break;
        }

        UpdateAlert();
    }

    private void HandlePatrolState()
    {
        if (waitForPlayerToLeaveVision)
        {
            if (!guardDetection.IsPlayerVisible)
            {
                waitForPlayerToLeaveVision = false;
            }

            return;
        }

        if (guardDetection.IsPlayerDetected)
        {
            ChangeState(GuardState.Chase);
        }
    }

    private void HandleChaseState()
    {
        if (guardMovement.IsReturning)
        {
            ChangeState(GuardState.Return);
            return;
        }

        // Mất tầm nhìn dù do tường che hay Player đi ra ngoài
        // detection area đều phải bắt đầu Search.
        if (!guardDetection.IsPlayerVisible)
        {
            BeginLostSightSearch();
        }
    }

    private void BeginLostSightSearch()
    {
        lostSightSearchTimer = 0f;

        guardMovement.SetChasing(false, null);
        guardMovement.SetSearching(true);

        guardDetection.BeginSearchSweep();

        ChangeState(GuardState.Search);
    }

    private void HandleSearchState()
    {
        // Nếu nhìn thấy Player trở lại thì Chase.
        if (guardDetection.IsPlayerVisible)
        {
            EndLostSightSearch();
            ChangeState(GuardState.Chase);
            return;
        }

        lostSightSearchTimer += Time.deltaTime;

        if (lostSightSearchTimer >= lostSightSearchDuration)
        {
            EndLostSightSearch();

            guardMovement.BeginReturnToNearestWaypoint();

            ChangeState(GuardState.Return);
        }
    }

    private void EndLostSightSearch()
    {
        guardDetection.EndSearchSweep();

        guardMovement.SetSearching(false);

        lostSightSearchTimer = 0f;
    }

    private void HandleReturnState()
    {
        if (!guardMovement.IsReturning)
        {
            waitForPlayerToLeaveVision =
                guardDetection.IsPlayerVisible;

            ChangeState(GuardState.Patrol);
        }
    }

    private void ChangeState(GuardState newState)
    {
        if (currentState == newState)
            return;

        currentState = newState;

        switch (currentState)
        {
            case GuardState.Patrol:
                guardMovement.SetChasing(false, null);
                guardMovement.SetSearching(false);
                break;

            case GuardState.Chase:
                guardMovement.SetSearching(false);
                guardMovement.SetChasing(true, player);
                break;

            case GuardState.Search:
                break;

            case GuardState.Return:
                break;
        }

        UpdateAlert();
    }

    private void UpdateAlert()
    {
        switch (currentState)
        {
            case GuardState.Patrol:
                guardAlertUI.SetAlertState(
                    guardDetection.IsConfirmingPlayer
                        ? GuardAlertState.Suspicious
                        : GuardAlertState.None
                );
                break;

            case GuardState.Chase:
                guardAlertUI.SetAlertState(GuardAlertState.Chase);
                break;

            case GuardState.Search:
                guardAlertUI.SetAlertState(GuardAlertState.Suspicious);
                break;

            case GuardState.Return:
                guardAlertUI.SetAlertState(GuardAlertState.None);
                break;
        }
    }

    private void OnDisable()
    {
        if (guardDetection != null)
            guardDetection.EndSearchSweep();

        if (guardMovement != null)
            guardMovement.SetSearching(false);
    }

    public void CaptureSaveState(SaveableEntityData data)
    {
        data.hasGuardControllerState = true;

        data.guardControllerState = (int)currentState;

        data.guardWaitForPlayerToLeaveVision =
            waitForPlayerToLeaveVision;

        data.guardLostSightSearchTimer =
            lostSightSearchTimer;
    }

    public void RestoreSaveState(SaveableEntityData data)
    {
        if (data == null)
            return;

        // GuardState:
        // 0 = Patrol
        // 1 = Chase
        // 2 = Search
        // 3 = Return

        if (data.guardControllerState < 0 ||
            data.guardControllerState > 3)
        {
            Debug.LogError(
                $"[{name}] Guard State trong Save không hợp lệ!"
            );

            return;
        }

        currentState = (GuardState)data.guardControllerState;

        waitForPlayerToLeaveVision =
            data.guardWaitForPlayerToLeaveVision;

        lostSightSearchTimer =
            data.guardLostSightSearchTimer;

        // Đồng bộ Movement với Controller.
        switch (currentState)
        {
            case GuardState.Patrol:

                guardMovement.SetChasing(false, null);
                guardMovement.SetSearching(false);

                break;

            case GuardState.Chase:

                guardMovement.SetSearching(false);
                guardMovement.SetChasing(true, player);

                break;

            case GuardState.Search:

                guardMovement.SetChasing(false, null);
                guardMovement.SetSearching(true);

                break;

            case GuardState.Return:

                // IsReturning đã được khôi phục bởi GuardMovement.
                break;
        }

        UpdateAlert();

        Debug.Log(
            $"[{name}] Guard Restore: {currentState}"
        );
    }

}

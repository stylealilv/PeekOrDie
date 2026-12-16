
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

        UpdateAlert();

        Debug.Log("Guard State: PATROL");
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
            if (!guardDetection.IsPlayerDetected)
            {
                waitForPlayerToLeaveVision = false;
                Debug.Log("Guard: Player đã rời tầm nhìn!");
            }

            return;
        }

        if (guardDetection.IsPlayerDetected)
            ChangeState(GuardState.Chase);
    }

    private void HandleChaseState()
    {
        if (guardMovement.IsReturning)
        {
            ChangeState(GuardState.Return);
            return;
        }

        if (guardDetection.IsVisionBlocked)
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

        Debug.Log("Guard: Mất dấu Player, bắt đầu tìm kiếm!");
    }

    private void HandleSearchState()
    {
        // Player xuất hiện lại: Chase ngay.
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

            Debug.Log("Guard: Không tìm thấy Player. RETURN!");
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
                guardDetection.IsPlayerDetected;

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
                Debug.Log("Guard State: PATROL");
                break;

            case GuardState.Chase:
                guardMovement.SetSearching(false);
                guardMovement.SetChasing(true, player);
                Debug.Log("Guard State: CHASE");
                break;

            case GuardState.Search:
                Debug.Log("Guard State: SEARCH");
                break;

            case GuardState.Return:
                Debug.Log("Guard State: RETURN");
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
}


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
        Return
    }

    [Header("References")]
    [SerializeField] private Transform player;

    private GuardMovement guardMovement;
    private GuardDetection guardDetection;
    private GuardAlertUI guardAlertUI;

    private GuardState currentState = GuardState.Patrol;

    private bool waitForPlayerToLeaveVision;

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
            Debug.LogError(
                "GuardController: Chưa gán Player!",
                this
            );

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

            case GuardState.Return:
                HandleReturnState();
                break;
        }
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
        {
            ChangeState(GuardState.Chase);
        }
    }

    private void HandleChaseState()
    {
        // Chỉ chuyển sang RETURN khi chạm ReturnZone.
        if (guardMovement.IsReturning)
        {
            ChangeState(GuardState.Return);
        }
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
                guardMovement.SetChasing(true, player);

                Debug.Log("Guard State: CHASE");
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
            case GuardState.Return:
                guardAlertUI.SetAlertState(
                    GuardAlertState.None
                );
                break;

            case GuardState.Chase:
                guardAlertUI.SetAlertState(
                    GuardAlertState.Chase
                );
                break;
        }
    }
}

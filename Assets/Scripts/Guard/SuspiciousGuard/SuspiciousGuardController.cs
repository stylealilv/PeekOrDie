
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
        Return
    }

    [Header("References")]
    [SerializeField] private Transform player;

    [Header("Lost Sight Settings")]
    [SerializeField] private float lostSightReturnDelay = 3f;

    private SuspiciousGuardMovement guardMovement;
    private SuspiciousGuardDetection guardDetection;
    private GuardHearing guardHearing;
    private GuardAlertUI guardAlertUI;

    private GuardState currentState = GuardState.Idle;

    private float lostSightTimer;

    private void Awake()
    {
        guardMovement =
            GetComponent<SuspiciousGuardMovement>();

        guardDetection =
            GetComponent<SuspiciousGuardDetection>();

        guardHearing =
            GetComponent<GuardHearing>();

        guardAlertUI =
            GetComponent<GuardAlertUI>();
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

        UpdateAlert();

        Debug.Log("SuspiciousGuard State: IDLE");
    }

    private void Update()
    {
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

            case GuardState.Return:
                HandleReturnState();
                break;
        }
    }

    private void HandleIdleState()
    {
        if (guardHearing.TryGetHeardNoise(out Vector2 noisePosition))
        {
            guardMovement.StartInvestigation(noisePosition);
            ChangeState(GuardState.Investigate);
        }
    }

    private void HandleInvestigateState()
    {
        if (guardDetection.IsPlayerDetected)
        {
            guardMovement.StartChasing(player);
            ChangeState(GuardState.Chase);
            return;
        }

        if (guardHearing.TryGetHeardNoise(out Vector2 noisePosition))
        {
            guardMovement.StartInvestigation(noisePosition);
        }

        if (guardMovement.IsSearching)
        {
            ChangeState(GuardState.Search);
        }
    }

    private void HandleSearchState()
    {
        if (guardDetection.IsPlayerDetected)
        {
            guardMovement.StartChasing(player);
            ChangeState(GuardState.Chase);
            return;
        }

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

    private void HandleChaseState()
    {
        // Bỏ qua tiếng động trong lúc Chase.
        guardHearing.TryGetHeardNoise(out _);

        // Player ra ngoài góc hoặc khoảng cách quét.
        if (!guardDetection.IsPlayerInsideDetectionArea)
        {
            ReturnToOrigin();
            return;
        }

        // Player bị vật cản che khuất.
        if (guardDetection.IsVisionBlocked)
        {
            lostSightTimer += Time.deltaTime;

            if (lostSightTimer >= lostSightReturnDelay)
            {
                Debug.Log(
                    "SuspiciousGuard: Mất dấu Player quá lâu. RETURN!"
                );

                ReturnToOrigin();
            }

            return;
        }

        // Không bị che nữa: hủy bộ đếm.
        lostSightTimer = 0f;
    }

    private void ReturnToOrigin()
    {
        lostSightTimer = 0f;

        guardMovement.BeginReturnToOrigin();
        ChangeState(GuardState.Return);
    }

    private void HandleReturnState()
    {
        // Bỏ qua tiếng động trong lúc Return.
        guardHearing.TryGetHeardNoise(out _);

        if (!guardMovement.IsReturning)
        {
            lostSightTimer = 0f;
            ChangeState(GuardState.Idle);
        }
    }

    private void ChangeState(GuardState newState)
    {
        if (currentState == newState)
            return;

        currentState = newState;

        UpdateAlert();

        Debug.Log(
            $"SuspiciousGuard State: {currentState}"
        );
    }

    private void UpdateAlert()
    {
        switch (currentState)
        {
            case GuardState.Idle:
            case GuardState.Return:
                guardAlertUI.SetAlertState(
                    GuardAlertState.None
                );
                break;

            case GuardState.Investigate:
            case GuardState.Search:
                guardAlertUI.SetAlertState(
                    GuardAlertState.Suspicious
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

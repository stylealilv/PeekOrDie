using UnityEngine;

public class NetworkGuardVisionSync : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private NetworkMissionState mission;
    [SerializeField] private GuardVision guardVision;

    [Header("Base Vision")]
    [SerializeField] private float baseDistance = 1.2f;
    [SerializeField] private float baseAngle = 60f;

    [Header("Artifact Bonus")]
    [SerializeField] private float distanceBonus = 1f;
    [SerializeField] private float angleBonus = 20f;

    private bool initialized;
    private bool lastBoosted;

    private void LateUpdate()
    {
        if (mission == null || guardVision == null)
            return;

        SecurityPuzzleState state = mission.CurrentState;

        bool boosted =
            state == SecurityPuzzleState.ArtifactAcquired ||
            state == SecurityPuzzleState.Escape ||
            state == SecurityPuzzleState.Completed;

        if (initialized && boosted == lastBoosted)
            return;

        initialized = true;
        lastBoosted = boosted;

        float distance = Mathf.Max(
            0f,
            baseDistance + (boosted ? distanceBonus : 0f)
        );

        float angle = Mathf.Clamp(
            baseAngle + (boosted ? angleBonus : 0f),
            0f,
            360f
        );

        guardVision.UpdateVision(distance, angle);
    }
}
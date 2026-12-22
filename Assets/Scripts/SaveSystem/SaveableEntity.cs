
using UnityEngine;

[DisallowMultipleComponent]
public class SaveableEntity : MonoBehaviour
{
    [Header("Save Settings")]
    [SerializeField] private string saveID;

    private Rigidbody2D rb;

    public string SaveID => saveID;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (string.IsNullOrWhiteSpace(saveID))
        {
            Debug.LogError(
                $"SaveableEntity: {gameObject.name} chưa có Save ID!",
                this
            );
        }
    }

    public SaveableEntityData Capture()
    {
        SaveableEntityData data = new SaveableEntityData();

        data.id = saveID;
        data.active = gameObject.activeSelf;

        Vector3 position = transform.position;

        data.positionX = position.x;
        data.positionY = position.y;
        data.positionZ = position.z;
        data.rotationZ = transform.eulerAngles.z;

        if (rb != null)
        {
            data.hasRigidbody = true;
            data.velocityX = rb.linearVelocity.x;
            data.velocityY = rb.linearVelocity.y;
        }

        // LEVEL TIMER
        LevelTimer levelTimer = GetComponent<LevelTimer>();

        if (levelTimer != null)
        {
            data.hasLevelTimerState = true;
            data.levelTimerElapsedSeconds =
                levelTimer.ElapsedSeconds;
        }

        // PLAYER MOVEMENT
        PlayerMovement playerMovement =
            GetComponent<PlayerMovement>();

        if (playerMovement != null)
        {
            data.hasPlayerMovementState = true;
            data.playerIsCrouching = playerMovement.IsCrouching;
        }

        // ARTIFACT
        Artifact artifact = GetComponent<Artifact>();

        if (artifact != null)
        {
            data.hasArtifactState = true;
            data.artifactCollected = artifact.IsCollected;
        }

        // SECURITY PUZZLE
        SecurityPuzzleManager puzzle =
            GetComponent<SecurityPuzzleManager>();

        if (puzzle != null)
        {
            data.hasPuzzleState = true;
            data.puzzleState = (int)puzzle.CurrentState;
        }

        // LASER DOOR
        LaserDoor laserDoor = GetComponent<LaserDoor>();

        if (laserDoor != null)
        {
            data.hasLaserDoorState = true;
            data.laserIsActive = laserDoor.IsActive;
        }

        // EXTRACTION POINT
        ExtractionPoint extraction =
            GetComponent<ExtractionPoint>();

        if (extraction != null)
        {
            data.hasExtractionState = true;
            data.extractionCompleted = extraction.IsCompleted;
        }

        // NORMAL GUARD
        GuardMovement guardMovement =
            GetComponent<GuardMovement>();

        if (guardMovement != null)
            guardMovement.CaptureSaveState(data);

        GuardDetection guardDetection =
            GetComponent<GuardDetection>();

        if (guardDetection != null)
            guardDetection.CaptureSaveState(data);

        GuardController guardController =
            GetComponent<GuardController>();

        if (guardController != null)
            guardController.CaptureSaveState(data);

        // SUSPICIOUS GUARD
        SuspiciousGuardMovement suspiciousMovement =
            GetComponent<SuspiciousGuardMovement>();

        if (suspiciousMovement != null)
        {
            suspiciousMovement.CaptureSaveState(data);

            SuspiciousGuardDetection suspiciousDetection =
                GetComponent<SuspiciousGuardDetection>();

            if (suspiciousDetection != null)
                suspiciousDetection.CaptureSaveState(data);

            GuardHearing guardHearing =
                GetComponent<GuardHearing>();

            if (guardHearing != null)
                guardHearing.CaptureSaveState(data);

            GuardVision suspiciousVision =
                GetComponentInChildren<GuardVision>(true);

            if (suspiciousVision != null)
                suspiciousVision.CaptureSaveState(data);

            SuspiciousGuardController suspiciousController =
                GetComponent<SuspiciousGuardController>();

            if (suspiciousController != null)
                suspiciousController.CaptureSaveState(data);
        }

        return data;
    }

    public void Restore(SaveableEntityData data)
    {
        if (data == null)
            return;

        gameObject.SetActive(data.active);

        Vector3 position = new Vector3(
            data.positionX,
            data.positionY,
            data.positionZ
        );

        transform.position = position;

        transform.rotation = Quaternion.Euler(
            0f,
            0f,
            data.rotationZ
        );

        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (rb != null && data.hasRigidbody)
        {
            rb.position = new Vector2(
                data.positionX,
                data.positionY
            );

            rb.linearVelocity = new Vector2(
                data.velocityX,
                data.velocityY
            );
        }

        // LEVEL TIMER
        if (data.hasLevelTimerState)
        {
            LevelTimer levelTimer =
                GetComponent<LevelTimer>();

            if (levelTimer != null)
            {
                levelTimer.RestoreElapsedTime(
                    data.levelTimerElapsedSeconds
                );
            }
        }

        // PLAYER MOVEMENT
        if (data.hasPlayerMovementState)
        {
            PlayerMovement playerMovement =
                GetComponent<PlayerMovement>();

            if (playerMovement != null)
            {
                playerMovement.RestoreCrouchState(
                    data.playerIsCrouching
                );
            }
        }

        // ARTIFACT
        if (data.hasArtifactState)
        {
            Artifact artifact = GetComponent<Artifact>();

            if (artifact != null)
            {
                artifact.RestoreCollectedState(
                    data.artifactCollected
                );
            }
        }

        // SECURITY PUZZLE
        if (data.hasPuzzleState)
        {
            SecurityPuzzleManager puzzle =
                GetComponent<SecurityPuzzleManager>();

            if (puzzle != null)
                puzzle.RestoreState(data.puzzleState);
        }

        // LASER DOOR
        if (data.hasLaserDoorState)
        {
            LaserDoor laserDoor =
                GetComponent<LaserDoor>();

            if (laserDoor != null)
                laserDoor.RestoreState(data.laserIsActive);
        }

        // EXTRACTION POINT
        if (data.hasExtractionState)
        {
            ExtractionPoint extraction =
                GetComponent<ExtractionPoint>();

            if (extraction != null)
            {
                extraction.RestoreCompletedState(
                    data.extractionCompleted
                );
            }
        }

        // NORMAL GUARD
        GuardMovement guardMovement =
            GetComponent<GuardMovement>();

        if (data.hasGuardMovementState &&
            guardMovement != null)
        {
            guardMovement.RestoreSaveState(data);
        }

        GuardDetection guardDetection =
            GetComponent<GuardDetection>();

        if (data.hasGuardDetectionState &&
            guardDetection != null)
        {
            guardDetection.RestoreSaveState(data);
        }

        GuardController guardController =
            GetComponent<GuardController>();

        if (data.hasGuardControllerState &&
            guardController != null)
        {
            guardController.RestoreSaveState(data);
        }

        // SUSPICIOUS GUARD
        SuspiciousGuardMovement suspiciousMovement =
            GetComponent<SuspiciousGuardMovement>();

        if (suspiciousMovement != null)
        {
            if (data.hasSuspiciousGuardMovementState)
                suspiciousMovement.RestoreSaveState(data);

            SuspiciousGuardDetection suspiciousDetection =
                GetComponent<SuspiciousGuardDetection>();

            if (data.hasSuspiciousGuardDetectionState &&
                suspiciousDetection != null)
            {
                suspiciousDetection.RestoreSaveState(data);
            }

            GuardHearing guardHearing =
                GetComponent<GuardHearing>();

            if (data.hasSuspiciousGuardHearingState &&
                guardHearing != null)
            {
                guardHearing.RestoreSaveState(data);
            }

            GuardVision suspiciousVision =
                GetComponentInChildren<GuardVision>(true);

            if (data.hasSuspiciousGuardVisionState &&
                suspiciousVision != null)
            {
                suspiciousVision.RestoreSaveState(data);
            }

            SuspiciousGuardController suspiciousController =
                GetComponent<SuspiciousGuardController>();

            if (data.hasSuspiciousGuardControllerState &&
                suspiciousController != null)
            {
                suspiciousController.RestoreSaveState(data);
            }
        }
    }

    public void SetSaveID(string newID)
    {
        saveID = newID;
    }
}

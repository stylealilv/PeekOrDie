
using System;
using System.Collections.Generic;

[Serializable]
public class GameSaveData
{
    public int version = 1;
    public string currentSceneName;
    public bool hasActiveRun;

    public List<string> completedLevels = new List<string>();
    public List<SaveableEntityData> entities = new List<SaveableEntityData>();
}

[Serializable]
public class SaveableEntityData
{
    public string id;

    public bool active;

    public float positionX;
    public float positionY;
    public float positionZ;
    public float rotationZ;

    public bool hasRigidbody;
    public float velocityX;
    public float velocityY;

    // PLAYER
    public bool hasPlayerMovementState;
    public bool playerIsCrouching;

    // ARTIFACT
    public bool hasArtifactState;
    public bool artifactCollected;

    // SECURITY PUZZLE
    public bool hasPuzzleState;
    public int puzzleState;

    // LASER DOOR
    public bool hasLaserDoorState;
    public bool laserIsActive;

    // EXTRACTION POINT
    public bool hasExtractionState;
    public bool extractionCompleted;

    // LEVEL TIMER
    public bool hasLevelTimerState;
    public float levelTimerElapsedSeconds;

    // NORMAL GUARD - CONTROLLER
    public bool hasGuardControllerState;
    public int guardControllerState;
    public bool guardWaitForPlayerToLeaveVision;
    public float guardLostSightSearchTimer;

    // NORMAL GUARD - MOVEMENT
    public bool hasGuardMovementState;
    public int guardCurrentWaypointIndex;
    public int guardReturnWaypointIndex;
    public float guardMoveDirectionX;
    public float guardMoveDirectionY;
    public bool guardIsChasing;
    public bool guardIsReturning;
    public bool guardIsSearching;
    public bool guardMovementArtifactBoostApplied;

    // NORMAL GUARD - DETECTION
    public bool hasGuardDetectionState;
    public float guardDetectionTimer;
    public bool guardIsPlayerDetected;
    public bool guardIsPlayerInsideDetectionArea;
    public bool guardIsVisionBlocked;
    public bool guardIsConfirmingPlayer;
    public bool guardDetectionIsSweeping;
    public float guardSweepTimer;
    public float guardOriginalVisionRotationZ;
    public bool guardDetectionArtifactBoostApplied;

    // SUSPICIOUS GUARD - CONTROLLER
    public bool hasSuspiciousGuardControllerState;
    public int suspiciousGuardControllerState;
    public float suspiciousGuardLostSightTimer;

    // SUSPICIOUS GUARD - MOVEMENT
    public bool hasSuspiciousGuardMovementState;
    public float suspiciousGuardInitialPositionX;
    public float suspiciousGuardInitialPositionY;
    public float suspiciousGuardInvestigationPositionX;
    public float suspiciousGuardInvestigationPositionY;
    public float suspiciousGuardSearchPointAX;
    public float suspiciousGuardSearchPointAY;
    public float suspiciousGuardSearchPointBX;
    public float suspiciousGuardSearchPointBY;
    public float suspiciousGuardCurrentSearchTargetX;
    public float suspiciousGuardCurrentSearchTargetY;
    public float suspiciousGuardSearchTimer;
    public float suspiciousGuardMoveDirectionX;
    public float suspiciousGuardMoveDirectionY;
    public bool suspiciousGuardMovingToPointB;
    public bool suspiciousGuardIsInvestigating;
    public bool suspiciousGuardIsSearching;
    public bool suspiciousGuardIsChasing;
    public bool suspiciousGuardIsReturning;
    public bool suspiciousGuardIsLostSightSearching;
    public bool suspiciousGuardHasFinishedSearch;
    public bool suspiciousGuardMovementArtifactBoostApplied;

    // SUSPICIOUS GUARD - DETECTION
    public bool hasSuspiciousGuardDetectionState;
    public float suspiciousGuardDetectionTimer;
    public bool suspiciousGuardIsPlayerDetected;
    public bool suspiciousGuardIsPlayerInsideDetectionArea;
    public bool suspiciousGuardIsVisionBlocked;
    public bool suspiciousGuardDetectionArtifactBoostApplied;

    // SUSPICIOUS GUARD - HEARING
    public bool hasSuspiciousGuardHearingState;
    public bool suspiciousGuardHasHeardNoise;
    public float suspiciousGuardLastNoisePositionX;
    public float suspiciousGuardLastNoisePositionY;

    // SUSPICIOUS GUARD - VISION
    public bool hasSuspiciousGuardVisionState;
    public float suspiciousGuardVisionLastDirectionX;
    public float suspiciousGuardVisionLastDirectionY;
    public float suspiciousGuardVisionLostSightBaseDirectionX;
    public float suspiciousGuardVisionLostSightBaseDirectionY;
    public bool suspiciousGuardVisionIsLostSightSweeping;
    public float suspiciousGuardVisionSweepTimer;
}

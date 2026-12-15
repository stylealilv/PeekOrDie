
using UnityEngine;

public class VisionObstacle : MonoBehaviour
{
    [Header("Vision Settings")]
    [SerializeField] private bool blocksVision = true;

    public bool BlocksVision => blocksVision;
}

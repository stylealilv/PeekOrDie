
using UnityEngine;

public class GuardHearing : MonoBehaviour
{
    private bool hasHeardNoise;
    private Vector2 lastNoisePosition;

    private void OnEnable()
    {
        PlayerNoise.OnNoiseEmitted += HandleNoiseEmitted;
    }

    private void OnDisable()
    {
        PlayerNoise.OnNoiseEmitted -= HandleNoiseEmitted;
    }

    private void HandleNoiseEmitted(Vector2 noisePosition, float noiseRadius)
    {
        float distance = Vector2.Distance(
            transform.position,
            noisePosition
        );

        if (distance > noiseRadius)
            return;

        hasHeardNoise = true;
        lastNoisePosition = noisePosition;

        Debug.Log(
            $"{gameObject.name}: Nghe thấy tiếng động! " +
            $"Khoảng cách: {distance:F2}"
        );
    }

    public bool TryGetHeardNoise(out Vector2 noisePosition)
    {
        noisePosition = lastNoisePosition;

        if (!hasHeardNoise)
            return false;

        hasHeardNoise = false;
        return true;
    }
}

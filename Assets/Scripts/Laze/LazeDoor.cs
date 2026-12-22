
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Collider2D))]
public class LaserDoor : MonoBehaviour
{
    [Header("Laser Settings")]
    [SerializeField] private bool startsActive = true;

    private SpriteRenderer laserRenderer;
    private Collider2D laserCollider;

    public bool IsActive { get; private set; }

    private void Awake()
    {
        laserRenderer = GetComponent<SpriteRenderer>();
        laserCollider = GetComponent<Collider2D>();

        laserCollider.isTrigger = false;

        SetLaserActive(startsActive);
    }

    public void SetLaserActive(bool active)
    {
        IsActive = active;

        laserRenderer.enabled = active;
        laserCollider.enabled = active;

        Debug.Log(
            $"{gameObject.name}: Laser {(active ? "ON" : "OFF")}"
        );
    }

    public void RestoreState(bool active)
    {
        SetLaserActive(active);

        CircuitBreaker[] breakers =
            FindObjectsByType<CircuitBreaker>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

    }

}

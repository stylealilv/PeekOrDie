
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class ReturnZone : MonoBehaviour
{
    private void Awake()
    {
        BoxCollider2D zoneCollider =
            GetComponent<BoxCollider2D>();

        zoneCollider.isTrigger = true;
    }

    private void Start()
    {
        // Giữ nguyên vị trí World Space,
        // tách khỏi Guard để vùng không di chuyển theo.
        transform.SetParent(null, true);

        Debug.Log("ReturnZone: Đã cố định tại cửa phòng!");
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        GuardMovement patrolMovement =
            other.GetComponentInParent<GuardMovement>();

        if (patrolMovement != null)
        {
            patrolMovement.OnReturnZoneReached();
            return;
        }

        SuspiciousGuardMovement suspiciousMovement =
            other.GetComponentInParent<SuspiciousGuardMovement>();

        if (suspiciousMovement != null)
        {
            suspiciousMovement.OnReturnZoneReached();
        }
    }
}

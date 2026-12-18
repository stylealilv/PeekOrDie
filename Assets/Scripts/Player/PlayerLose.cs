
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PlayerLose : MonoBehaviour
{
    private void OnCollisionEnter2D(Collision2D collision)
    {
        CheckGuard(collision.gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        CheckGuard(other.gameObject);
    }

    private void CheckGuard(GameObject other)
    {
        if (GameOverManager.Instance == null)
            return;

        if (GameOverManager.Instance.IsGameEnded)
            return;

        Transform guardRoot = other.transform.root;

        if (other.CompareTag("Guard") ||
            guardRoot.CompareTag("Guard"))
        {
            GameOverManager.Instance.GameOver();
        }
    }
}

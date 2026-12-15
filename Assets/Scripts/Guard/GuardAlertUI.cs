
using UnityEngine;

public enum GuardAlertState
{
    None,
    Suspicious,
    Chase
}

public class GuardAlertUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer alertRenderer;

    [Header("Alert Sprites")]
    [SerializeField] private Sprite suspiciousSprite;
    [SerializeField] private Sprite chaseSprite;

    private void Awake()
    {
        if (alertRenderer == null)
        {
            Debug.LogError(
                $"{gameObject.name}: Chưa gán Alert Renderer!",
                this
            );

            enabled = false;
            return;
        }

        HideAlert();
    }

    public void SetAlertState(GuardAlertState state)
    {
        if (!enabled)
            return;

        switch (state)
        {
            case GuardAlertState.None:
                HideAlert();
                break;

            case GuardAlertState.Suspicious:
                ShowAlert(suspiciousSprite);
                break;

            case GuardAlertState.Chase:
                ShowAlert(chaseSprite);
                break;
        }
    }

    private void ShowAlert(Sprite sprite)
    {
        if (sprite == null)
        {
            HideAlert();

            Debug.LogWarning(
                $"{gameObject.name}: Chưa gán Sprite cảnh báo!",
                this
            );

            return;
        }

        alertRenderer.sprite = sprite;
        alertRenderer.enabled = true;
    }

    private void HideAlert()
    {
        if (alertRenderer != null)
        {
            alertRenderer.enabled = false;
        }
    }
}

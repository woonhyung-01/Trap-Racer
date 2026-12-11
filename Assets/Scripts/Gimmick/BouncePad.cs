using UnityEngine;

public class BouncePad : MonoBehaviour
{
    [SerializeField] private float bounceForce = 20f;
    [SerializeField] private float horizontalControlLock = 0.15f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentPhase != GamePhase.Play) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        Vector2 launchDir = transform.up.normalized;
        player.ApplyExternalLaunch(launchDir * bounceForce, horizontalControlLock);
    }
}
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class Projectile : MonoBehaviour
{
    [SerializeField] private LayerMask hitStopLayers;
    [SerializeField] private float maxLifeTime = 6f;

    private Rigidbody2D rb;
    private Collider2D projectileCollider;
    private int ownerPlayerId = -1;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        projectileCollider = GetComponent<Collider2D>();
    }

    public void Launch(Vector2 direction, float speed, int ownerId, Collider2D[] launcherColliders = null)
    {
        ownerPlayerId = ownerId;
        IgnoreLauncherColliders(launcherColliders);

        rb.linearVelocity = direction.normalized * speed;
        Destroy(gameObject, maxLifeTime);
    }

    private void IgnoreLauncherColliders(Collider2D[] launcherColliders)
    {
        if (projectileCollider == null || launcherColliders == null) return;

        for (int i = 0; i < launcherColliders.Length; i++)
        {
            if (launcherColliders[i] != null)
            {
                Physics2D.IgnoreCollision(projectileCollider, launcherColliders[i], true);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentPhase != GamePhase.Play)
        {
            Destroy(gameObject);
            return;
        }

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player != null)
        {
            GameManager.Instance?.NotifyPlayerDied(player, ownerPlayerId);
            Destroy(gameObject);
            return;
        }

        if (((1 << other.gameObject.layer) & hitStopLayers) != 0)
        {
            Destroy(gameObject);
        }
    }
}
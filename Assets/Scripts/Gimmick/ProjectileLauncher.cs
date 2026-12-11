using UnityEngine;

public class ProjectileLauncher : MonoBehaviour
{
    [Header("발사 설정")]
    [SerializeField] private Projectile projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float fireInterval = 2.0f;
    [SerializeField] private float projectileSpeed = 12f;

    private PlacedItem placedItem;
    private Collider2D[] ownColliders;
    private float fireTimer;
    private bool isFiring;

    private void Awake()
    {
        placedItem = GetComponentInParent<PlacedItem>();
        ownColliders = GetComponentsInChildren<Collider2D>(true);
    }

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged += HandlePhaseChanged;
            HandlePhaseChanged(GameManager.Instance.CurrentPhase);
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
        }
    }

    private void Update()
    {
        if (!isFiring || projectilePrefab == null) return;

        fireTimer -= Time.deltaTime;
        if (fireTimer <= 0f)
        {
            Fire();
            fireTimer = fireInterval;
        }
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        isFiring = (phase == GamePhase.Play);
        if (isFiring)
        {
            fireTimer = 0.5f;
        }
    }

    private void Fire()
    {
        Transform origin = firePoint != null ? firePoint : transform;
        int ownerId = placedItem != null ? placedItem.OwnerPlayerId : -1;

        Projectile proj = Instantiate(projectilePrefab, origin.position, origin.rotation);
        proj.Launch(origin.right, projectileSpeed, ownerId, ownColliders);
    }

    private void OnDrawGizmosSelected()
    {
        Transform origin = firePoint != null ? firePoint : transform;
        Gizmos.color = Color.red;
        Gizmos.DrawLine(origin.position, origin.position + origin.right * 1.2f);
    }
}
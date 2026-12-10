using UnityEngine;

public class HazardZone : MonoBehaviour
{
    [SerializeField] private int ownerPlayerId = -1;

    public void SetOwner(int ownerId)
    {
        ownerPlayerId = ownerId;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.Play) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player != null)
        {
            GameManager.Instance.NotifyPlayerDied(player, ownerPlayerId);
        }
    }
}
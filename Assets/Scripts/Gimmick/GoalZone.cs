using UnityEngine;

public class GoalZone : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.Play) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player != null)
        {
            GameManager.Instance.NotifyPlayerReachedGoal(player);
        }
    }
}
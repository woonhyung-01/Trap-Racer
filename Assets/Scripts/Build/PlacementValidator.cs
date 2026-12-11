using UnityEngine;

public class PlacementValidator : MonoBehaviour
{
    [Header("설치 불가 레이어 (Ground, Trap, Goal, NoBuildZone)")]
    [SerializeField] private LayerMask blockedLayers;
    [SerializeField] private float overlapShrinkFactor = 0.9f;

    public bool CanPlace(Vector2 center, Vector2 footprintSize, float angleZ)
    {
        Vector2 checkSize = footprintSize * overlapShrinkFactor;
        Collider2D hit = Physics2D.OverlapBox(center, checkSize, angleZ, blockedLayers);
        return hit == null;
    }

    public PlacedItem FindRemovableItem(Vector2 worldPos)
    {
        Collider2D[] hits = Physics2D.OverlapPointAll(worldPos);
        for (int i = 0; i < hits.Length; i++)
        {
            PlacedItem item = hits[i].GetComponentInParent<PlacedItem>();
            if (item != null)
            {
                return item;
            }
        }
        return null;
    }
}
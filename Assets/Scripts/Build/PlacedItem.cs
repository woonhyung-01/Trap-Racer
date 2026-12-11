using UnityEngine;

public class PlacedItem : MonoBehaviour
{
    public string ItemId { get; private set; }
    public int OwnerPlayerId { get; private set; } = -1;

    public void Initialize(string itemId, int ownerPlayerId)
    {
        ItemId = itemId;
        OwnerPlayerId = ownerPlayerId;

        // 설치된 함정 프리팹 내부의 모든 HazardZone에 설치자 ID 기록 (6순위 킬 점수용)
        HazardZone[] hazards = GetComponentsInChildren<HazardZone>(true);
        for (int i = 0; i < hazards.Length; i++)
        {
            hazards[i].SetOwner(ownerPlayerId);
        }
    }
}
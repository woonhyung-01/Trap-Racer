using UnityEngine;

[CreateAssetMenu(fileName = "NewBuildItem", menuName = "TrapRacer/Build Item")]
public class BuildItemData : ScriptableObject
{
    [Header("기본 정보")]
    public string itemId;
    public string itemName;
    public Sprite icon;

    [Header("설치 설정")]
    public GameObject prefab;
    public Vector2 footprintSize = Vector2.one;
    public bool canRotate = true;
    public bool isRemover = false; // 폭탄처럼 플레이어 설치물만 제거할 때 체크
}
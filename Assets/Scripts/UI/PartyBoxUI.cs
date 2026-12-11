using System.Collections.Generic;
using UnityEngine;

public class PartyBoxUI : MonoBehaviour
{
    [Header("참조")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private BuildController buildController;
    [SerializeField] private List<PartyBoxSlot> slots = new List<PartyBoxSlot>();

    [Header("파티 박스 등장 풀")]
    [SerializeField] private List<BuildItemData> itemPool = new List<BuildItemData>();

    private int activePlayerId = 0;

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

    private void HandlePhaseChanged(GamePhase phase)
    {
        if (phase == GamePhase.Select)
        {
            OpenBox();
        }
        else
        {
            CloseBox();
        }
    }

    private void OpenBox()
    {
        if (panelRoot != null) panelRoot.SetActive(true);
        if (itemPool.Count == 0) return;

        List<BuildItemData> candidates = new List<BuildItemData>(itemPool);
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] == null) continue;

            if (candidates.Count == 0)
            {
                candidates.AddRange(itemPool);
            }

            int pickIndex = Random.Range(0, candidates.Count);
            BuildItemData picked = candidates[pickIndex];
            candidates.RemoveAt(pickIndex);

            slots[i].Setup(picked, OnItemSelected);
        }
    }

    private void CloseBox()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    private void OnItemSelected(BuildItemData selectedItem)
    {
        if (GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.Select) return;

        CloseBox();
        GameManager.Instance.CompleteSelectPhase();
        buildController?.BeginPlacement(selectedItem, activePlayerId);
    }
}
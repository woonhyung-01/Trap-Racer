using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PartyBoxSlot : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text nameText;

    private BuildItemData assignedItem;
    private Action<BuildItemData> onSelected;

    private void Awake()
    {
        if (button == null) button = GetComponent<Button>();
        button.onClick.AddListener(HandleClick);
    }

    public void Setup(BuildItemData item, Action<BuildItemData> onClickCallback)
    {
        assignedItem = item;
        onSelected = onClickCallback;

        if (iconImage != null)
        {
            iconImage.sprite = item != null ? item.icon : null;
            iconImage.enabled = item != null && item.icon != null;
        }

        if (nameText != null)
        {
            nameText.text = item != null ? item.itemName : string.Empty;
        }

        gameObject.SetActive(item != null);
    }

    private void HandleClick()
    {
        if (assignedItem != null)
        {
            onSelected?.Invoke(assignedItem);
        }
    }
}
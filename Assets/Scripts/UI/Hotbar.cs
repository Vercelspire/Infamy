using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Hotbar : MonoBehaviour
{
    [Header("Hotbar Settings")]
    [SerializeField] private int hotbarSlots = 9;
    [SerializeField] private Transform hotbarParent;

    [Header("Visual Settings")]
    [SerializeField] private Color normalSlotColor = new Color(0.2f, 0.2f, 0.2f, 0.8f);
    [SerializeField] private Color selectedSlotColor = new Color(0.1f, 0.1f, 0.1f, 0.6f);
    [SerializeField] private float slotSize = 80f;

    [Header("Item Icons")]
    [SerializeField] private Sprite rockIcon;
    [SerializeField] private Sprite diamondIcon;

    [Header("First Person Display")]
    [SerializeField] private DisplayController itemDisplay;

    private List<InventorySlot> slots = new List<InventorySlot>();
    private Dictionary<string, int> itemSlotMap = new Dictionary<string, int>();
    private Dictionary<int, string> slotItemMap = new Dictionary<int, string>();
    private Dictionary<string, int> itemCounts = new Dictionary<string, int>();
    private int selectedSlotIndex = 0;
    private int nextAvailableSlot = 0;

    void Start()
    {
        CreateHotbar();
        GameManager.OnRockCountChanged += OnRockCountChanged;
        GameManager.OnDiamondCountChanged += OnDiamondCountChanged;
        UpdateAllSlots();
        Invoke("UpdateItemDisplay", 0.1f);
    }

    void OnDestroy()
    {
        GameManager.OnRockCountChanged -= OnRockCountChanged;
        GameManager.OnDiamondCountChanged -= OnDiamondCountChanged;
    }

    void Update()
    {
        HandleInput();
    }

    // initalize hotbar
    void CreateHotbar()
    {
        foreach (Transform child in hotbarParent)
        {
            Destroy(child.gameObject);
        }
        slots.Clear();

        for (int i = 0; i < hotbarSlots; i++)
        {
            GameObject slotObj = CreateDefaultSlot(i);
            slotObj.name = $"Slot_{i}";
            InventorySlot slot = slotObj.AddComponent<InventorySlot>();
            slot.Initialize(i, normalSlotColor);
            slots.Add(slot);
        }

        SelectSlot(0);
    }

    // we create the slots
    GameObject CreateDefaultSlot(int index)
    {
        GameObject slotObj = new GameObject($"Slot_{index}");
        slotObj.transform.SetParent(hotbarParent);
        RectTransform rectTransform = slotObj.AddComponent<RectTransform>();
        rectTransform.sizeDelta = new Vector2(slotSize, slotSize);

        // stupid ahh image thing
        Image background = slotObj.AddComponent<Image>();
        background.sprite = UnityEngine.Resources.GetBuiltinResource<Sprite>("UI/Skin/Background.psd");
        background.type = Image.Type.Sliced;
        background.color = normalSlotColor;

        // icon ui
        GameObject iconObj = new GameObject("Icon");
        iconObj.transform.SetParent(slotObj.transform);
        RectTransform iconRect = iconObj.AddComponent<RectTransform>();
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.sizeDelta = Vector2.zero;
        iconRect.anchoredPosition = Vector2.zero;
        Image icon = iconObj.AddComponent<Image>();
        icon.preserveAspect = true;
        icon.enabled = false;

        // item count ui
        GameObject textObj = new GameObject("Count");
        textObj.transform.SetParent(slotObj.transform);
        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = new Vector2(1, 0);
        textRect.anchorMax = new Vector2(1, 0);
        textRect.pivot = new Vector2(1, 0);
        textRect.anchoredPosition = new Vector2(-5, 5);
        textRect.sizeDelta = new Vector2(50, 30);
        TextMeshProUGUI text = textObj.AddComponent<TextMeshProUGUI>();
        text.fontSize = 16;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.BottomRight;
        text.color = Color.white;
        text.outlineWidth = 0.2f;
        text.outlineColor = Color.black;
        text.enabled = false;

        // label 1,2,3,4
        GameObject labelObj = new GameObject("Label");
        labelObj.transform.SetParent(slotObj.transform);
        RectTransform labelRect = labelObj.AddComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0, 0);
        labelRect.anchorMax = new Vector2(0, 0);
        labelRect.pivot = new Vector2(0, 0);
        labelRect.anchoredPosition = new Vector2(5, 5);
        labelRect.sizeDelta = new Vector2(30, 30);
        TextMeshProUGUI label = labelObj.AddComponent<TextMeshProUGUI>();
        label.text = (index + 1).ToString();
        label.fontSize = 14;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.BottomLeft;
        label.color = new Color(1f, 1f, 1f, 0.5f);

        return slotObj;
    }

    // handle inpit
    void HandleInput()
    {
        for (int i = 0; i < Mathf.Min(hotbarSlots, 9); i++)
        {
            // if we press then
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                SelectSlot(i);
            }
        }

        // scroll wheel for inventory ig
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll > 0f)
        {
            SelectSlot((selectedSlotIndex - 1 + hotbarSlots) % hotbarSlots);
        }
        else if (scroll < 0f)
        {
            SelectSlot((selectedSlotIndex + 1) % hotbarSlots);
        }
    }

    // select slot
    void SelectSlot(int index)
    {
        // we loop slots
        if (index < 0 || index >= slots.Count) return;

        if (selectedSlotIndex >= 0 && selectedSlotIndex < slots.Count)
        {
            slots[selectedSlotIndex].SetSelected(false, normalSlotColor);
        }

        selectedSlotIndex = index;
        slots[selectedSlotIndex].SetSelected(true, selectedSlotColor);

        Debug.Log($"Hotbar: Selected slot {selectedSlotIndex}");
        UpdateItemDisplay();
    }

    // displays item
    void UpdateItemDisplay()
    {
        Debug.Log($"=== Hotbar.UpdateItemDisplay called, selected slot: {selectedSlotIndex} ===");

        if (itemDisplay == null)
        {
            Debug.LogError("Hotbar: itemDisplay is NULL! Drag Player into 'Item Display' field in Inspector!");
            return;
        }

        if (slotItemMap.ContainsKey(selectedSlotIndex))
        {
            string itemType = slotItemMap[selectedSlotIndex];
            int count = itemCounts.ContainsKey(itemType) ? itemCounts[itemType] : 0;
            Debug.Log($"Hotbar: Slot {selectedSlotIndex} has {itemType} x{count}");
            itemDisplay.ShowItem(itemType, count);
        }
        else
        {
            Debug.Log($"Hotbar: Slot {selectedSlotIndex} is EMPTY");
            itemDisplay.HideItem();
        }
    }

    // Get currently selected item type
    public string GetSelectedItemType()
    {
        if (slotItemMap.ContainsKey(selectedSlotIndex))
        {
            return slotItemMap[selectedSlotIndex];
        }
        return "";
    }

    // Check if specific item is selected
    public bool IsItemSelected(string itemType)
    {
        return GetSelectedItemType() == itemType;
    }

    void OnRockCountChanged()
    {
        UpdateItem("rock", rockIcon, GameManager.Instance.GetRockCollected());
    }

    void OnDiamondCountChanged()
    {
        UpdateItem("diamond", diamondIcon, GameManager.Instance.GetDiamondsCollected());
    }

    void UpdateItem(string itemType, Sprite icon, int count)
    {
        if (GameManager.Instance == null) return;

        itemCounts[itemType] = count;

        if (count <= 0)
        {
            if (itemSlotMap.ContainsKey(itemType))
            {
                int slotIndex = itemSlotMap[itemType];
                slots[slotIndex].SetItem(null, 0);
                itemSlotMap.Remove(itemType);
                slotItemMap.Remove(slotIndex);
                RecalculateNextAvailableSlot();

                if (slotIndex == selectedSlotIndex)
                {
                    UpdateItemDisplay();
                }
            }
            return;
        }

        if (itemSlotMap.ContainsKey(itemType))
        {
            int slotIndex = itemSlotMap[itemType];
            slots[slotIndex].SetItem(icon, count);

            if (slotIndex == selectedSlotIndex)
            {
                UpdateItemDisplay();
            }
        }
        else
        {
            if (nextAvailableSlot < hotbarSlots)
            {
                itemSlotMap[itemType] = nextAvailableSlot;
                slotItemMap[nextAvailableSlot] = itemType;
                slots[nextAvailableSlot].SetItem(icon, count);

                if (nextAvailableSlot == selectedSlotIndex)
                {
                    UpdateItemDisplay();
                }

                nextAvailableSlot++;
            }
        }
    }

    void RecalculateNextAvailableSlot()
    {
        for (int i = 0; i < hotbarSlots; i++)
        {
            bool slotOccupied = false;
            foreach (var kvp in itemSlotMap)
            {
                if (kvp.Value == i)
                {
                    slotOccupied = true;
                    break;
                }
            }

            if (!slotOccupied)
            {
                nextAvailableSlot = i;
                return;
            }
        }

        nextAvailableSlot = hotbarSlots;
    }

    void UpdateAllSlots()
    {
        OnRockCountChanged();
        OnDiamondCountChanged();
    }
}

public class InventorySlot : MonoBehaviour
{
    private Image background;
    private Image icon;
    private TextMeshProUGUI countText;
    private int slotIndex;

    public void Initialize(int index, Color normalColor)
    {
        slotIndex = index;
        background = GetComponent<Image>();
        if (background == null)
        {
            background = gameObject.AddComponent<Image>();
        }
        background.color = normalColor;

        Transform iconTransform = transform.Find("Icon");
        if (iconTransform != null)
        {
            icon = iconTransform.GetComponent<Image>();
        }

        Transform countTransform = transform.Find("Count");
        if (countTransform != null)
        {
            countText = countTransform.GetComponent<TextMeshProUGUI>();
        }
    }

    // sets selected color
    public void SetSelected(bool selected, Color color)
    {
        if (background != null)
        {
            background.color = color;
        }
    }

    // sets item
    public void SetItem(Sprite itemIcon, int count)
    {
        if (icon != null)
        {
            if (itemIcon != null && count > 0)
            {
                icon.sprite = itemIcon;
                icon.enabled = true;
            }
            else
            {
                icon.enabled = false;
            }
        }

        if (countText != null)
        {
            if (count > 0)
            {
                // updates count
                countText.text = count.ToString();
                countText.enabled = true;
            }
            else
            {
                countText.enabled = false;
            }
        }
    }
}
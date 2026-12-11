/// Novo inv
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ItemContextMenu : MonoBehaviour
{
    public static ItemContextMenu Instance { get; private set; }

    private RectTransform menuRect;
    private Button actionButton;
    private TextMeshProUGUI actionLabel;
    private Button dropButton;
    private TextMeshProUGUI dropLabel;

    private InventoryUI ownerUI;
    private PlayerInventory playerInventory;
    private InventorySlotView targetSlot;

    public bool IsOpen => menuRect != null && menuRect.gameObject.activeSelf;

    public void Initialize(Transform parentCanvas, InventoryUI ui, PlayerInventory inventory)
    {
        Instance = this;
        ownerUI = ui;
        playerInventory = inventory;

        GameObject panelGO = new GameObject("ItemContextMenu", typeof(RectTransform));
        panelGO.transform.SetParent(parentCanvas, false);
        menuRect = panelGO.GetComponent<RectTransform>();
        menuRect.pivot = new Vector2(0f, 1f);
        menuRect.sizeDelta = new Vector2(190f, 104f);

        Image bg = panelGO.AddComponent<Image>();
        Sprite boxSprite = Resources.Load<Sprite>("UI/HUD/hud_dialog_box");
        if (boxSprite != null) bg.sprite = boxSprite;
        bg.color = new Color(0.08f, 0.08f, 0.09f, 0.96f);

        VerticalLayoutGroup layout = panelGO.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(10, 10, 10, 10);
        layout.spacing = 6f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;

        actionButton = CreateOptionButton(panelGO.transform, "ActionButton", "Usar", out actionLabel);
        dropButton = CreateOptionButton(panelGO.transform, "DropButton", "Dropar", out dropLabel);

        actionButton.onClick.AddListener(OnActionClicked);
        dropButton.onClick.AddListener(OnDropClicked);

        Hide();
    }

    private Button CreateOptionButton(Transform parent, string name, string defaultText, out TextMeshProUGUI label)
    {
        GameObject btnGO = new GameObject(name, typeof(RectTransform));
        btnGO.transform.SetParent(parent, false);

        Image img = btnGO.AddComponent<Image>();
        img.color = new Color(0.18f, 0.18f, 0.2f, 0.9f);

        Button btn = btnGO.AddComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.highlightedColor = new Color(0.82f, 0.18f, 0.16f, 1f);
        colors.pressedColor = new Color(0.55f, 0.12f, 0.1f, 1f);
        btn.colors = colors;

        GameObject txtGO = new GameObject("Label", typeof(RectTransform));
        txtGO.transform.SetParent(btnGO.transform, false);
        RectTransform txtRT = txtGO.GetComponent<RectTransform>();
        txtRT.anchorMin = Vector2.zero;
        txtRT.anchorMax = Vector2.one;
        txtRT.offsetMin = Vector2.zero;
        txtRT.offsetMax = Vector2.zero;

        label = txtGO.AddComponent<TextMeshProUGUI>();
        label.text = defaultText;
        label.fontSize = 16;
        label.fontStyle = FontStyles.Bold;
        label.color = new Color(0.93f, 0.91f, 0.86f, 1f);
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;

        return btn;
    }

    private void Update()
    {
        if (!IsOpen) return;

        if (!InventoryUI.IsOpen)
        {
            Hide();
            return;
        }

        if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(menuRect, Input.mousePosition, null))
            {
                Hide();
            }
        }
    }

    public void Show(InventorySlotView slot, Vector2 screenPosition)
    {
        if (slot == null || !slot.HasItem || menuRect == null) return;

        targetSlot = slot;
        ItemType item = slot.Item;

        if (slot.IsEquipmentSlot)
        {
            actionButton.gameObject.SetActive(true);
            actionLabel.text = "Desequipar";
        }
        else if (IsConsumableItem(item))
        {
            actionButton.gameObject.SetActive(true);
            actionLabel.text = "Consumir";
        }
        else if (item != ItemType.Key)
        {
            actionButton.gameObject.SetActive(true);
            actionLabel.text = "Equipar";
        }
        else
        {
            actionButton.gameObject.SetActive(false);
        }

        dropButton.gameObject.SetActive(item != ItemType.Key);
        dropLabel.text = Input.GetKey(KeyCode.LeftShift) ? "Dropar Tudo" : "Dropar (1)";

        menuRect.gameObject.SetActive(true);
        menuRect.SetAsLastSibling();
        menuRect.position = screenPosition + new Vector2(6f, -6f);
    }

    public void Hide()
    {
        if (menuRect != null) menuRect.gameObject.SetActive(false);
        targetSlot = null;
    }

    private bool IsConsumableItem(ItemType item)
    {
        return item == ItemType.MedicalKit ||
               item == ItemType.Battery ||
               item == ItemType.WarmDrink ||
               item == ItemType.OxygenTank ||
               item == ItemType.SopaDeCogumelo ||
               item == ItemType.CarneCozida ||
               item == ItemType.SopaDeCogumeloComCarne ||
               item == ItemType.SubistanciaCalmante ||
               item == ItemType.SubistanciaLuminosa ||
               item == ItemType.CilindroDeOxigenio;
    }

    private void OnActionClicked()
    {
        if (targetSlot == null || !targetSlot.HasItem || playerInventory == null) { Hide(); return; }

        ItemType item = targetSlot.Item;

        if (targetSlot.IsEquipmentSlot)
        {
            playerInventory.TrySetEquippedItem(targetSlot.SlotIndex, null);
        }
        else if (IsConsumableItem(item))
        {
            if (ownerUI != null) ownerUI.ConsumeItemFromContext(item);
        }
        else
        {
            playerInventory.EquipFromBackpackToFirstFreeSlot(item);
        }

        Hide();
        if (ownerUI != null) ownerUI.UpdateUI();
    }

    private void OnDropClicked()
    {
        if (targetSlot == null || !targetSlot.HasItem || playerInventory == null) { Hide(); return; }

        ItemType item = targetSlot.Item;
        bool dropAll = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        if (targetSlot.IsEquipmentSlot)
        {
            int qty = dropAll ? playerInventory.GetEquippedQuantity(targetSlot.SlotIndex) : 1;
            playerInventory.DropItemFromEquipment(targetSlot.SlotIndex, qty);
        }
        else
        {
            int qty = dropAll ? playerInventory.GetItemCount(item) : 1;
            playerInventory.DropItemFromBackpack(item, qty);
        }

        Hide();
        if (ownerUI != null) ownerUI.UpdateUI();
    }
}
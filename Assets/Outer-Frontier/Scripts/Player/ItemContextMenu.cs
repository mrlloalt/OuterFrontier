using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ItemContextMenu : MonoBehaviour
{
    public static ItemContextMenu Instance { get; private set; }

    [Header("Referências Visuais (Opcional - preenche automático pelo Prefab)")]
    public RectTransform menuRect;
    public Button actionButton;
    public TextMeshProUGUI actionLabel;
    public Button dropButton;
    public TextMeshProUGUI dropLabel;

    [Header("Ajuste de Posição")]
    public Vector2 cursorOffset = new Vector2(6f, -6f);

    private InventoryUI ownerUI;
    private PlayerInventory playerInventory;
    private InventorySlotView targetSlot;

    public bool IsOpen => menuRect != null && menuRect.gameObject.activeSelf;

    public void Initialize(Transform parentCanvas, InventoryUI ui, PlayerInventory inventory)
    {
        Instance = this;
        ownerUI = ui;
        playerInventory = inventory;

        if (menuRect == null && parentCanvas != null)
        {
            Transform foundMenu = parentCanvas.Find("ItemContextMenu");
            if (foundMenu != null)
                menuRect = foundMenu.GetComponent<RectTransform>();
        }

        if (menuRect != null)
        {
            if (actionButton == null)
                actionButton = menuRect.Find("ActionButton")?.GetComponent<Button>();
            if (actionLabel == null && actionButton != null)
                actionLabel = actionButton.GetComponentInChildren<TextMeshProUGUI>(true);

            if (dropButton == null)
                dropButton = menuRect.Find("DropButton")?.GetComponent<Button>();
            if (dropLabel == null && dropButton != null)
                dropLabel = dropButton.GetComponentInChildren<TextMeshProUGUI>(true);
        }
        else
        {
            Debug.LogError("[ItemContextMenu] Objeto 'ItemContextMenu' não encontrado dentro do Prefab InventoryUI!");
            return;
        }

        if (actionButton != null)
        {
            actionButton.onClick.RemoveListener(OnActionClicked);
            actionButton.onClick.AddListener(OnActionClicked);
        }

        if (dropButton != null)
        {
            dropButton.onClick.RemoveListener(OnDropClicked);
            dropButton.onClick.AddListener(OnDropClicked);
        }

        Hide();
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

        if (actionButton != null)
        {
            if (slot.IsEquipmentSlot)
            {
                actionButton.gameObject.SetActive(true);
                if (actionLabel != null) actionLabel.text = "Desequipar";
            }
            else if (IsConsumableItem(item))
            {
                actionButton.gameObject.SetActive(true);
                if (actionLabel != null) actionLabel.text = "Consumir";
            }
            else if (item != ItemType.Key)
            {
                actionButton.gameObject.SetActive(true);
                if (actionLabel != null) actionLabel.text = "Equipar";
            }
            else
            {
                actionButton.gameObject.SetActive(false);
            }
        }

        if (dropButton != null)
        {
            dropButton.gameObject.SetActive(item != ItemType.Key);
            if (dropLabel != null)
                dropLabel.text = Input.GetKey(KeyCode.LeftShift) ? "Dropar Tudo" : "Dropar (1)";
        }

        menuRect.gameObject.SetActive(true);
        menuRect.SetAsLastSibling();
        menuRect.position = screenPosition + cursorOffset;
    }

    public void Hide()
    {
        if (menuRect != null) menuRect.gameObject.SetActive(false);
        targetSlot = null;
    }

    private bool IsConsumableItem(ItemType item)
    {
        return item == ItemType.FungoComum ||
               item == ItemType.FungoLunaSonos ||
               item == ItemType.LuminousFungus ||
               item == ItemType.CarneCrua ||
               item == ItemType.SopaDeCogumelo ||
               item == ItemType.CarneCozida ||
               item == ItemType.SopaDeCogumeloComCarne ||
               item == ItemType.SubistanciaLuminosa ||
               item == ItemType.SubistanciaCalmante ||
               item == ItemType.AguaPotavel ||
               item == ItemType.GarrafaTermica ||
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
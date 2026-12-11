using UnityEngine;
using System.Collections.Generic;

public class HotbarController : MonoBehaviour
{
    [Header("Referências")]
    public GameplayHUD hud;
    public PlayerInventory inventory;
    public Flashlight flashlight;

    [Header("Configuração")]
    public float selectedScale = 1.15f;
    public float scaleLerpSpeed = 12f;
    public float medicalKitHealAmount = 50f;
    public float dropCooldown = 0.3f;

    public List<ItemType?> slots = new List<ItemType?>();
    public RectTransform[] slotRects = new RectTransform[5];

    [Header("Ícones por tipo de item (Opcional)")]
    public ItemType[] iconTypes;
    public Sprite[] iconSprites;

    int selectedIndex = -1;
    float nextDropTime;

    // Item do slot selecionado (null se a mão estiver vazia)
    public ItemType? SelectedItem =>
        selectedIndex >= 0 && selectedIndex < slots.Count ? slots[selectedIndex] : null;
    PlayerSanity playerSanity;
    PlayerWarmth playerWarmth;
    private PlayerOxygen playerOxygen;   // NOVO campo da classe

    void Awake()
    {
        if (inventory == null) inventory = GetComponent<PlayerInventory>();
        if (flashlight == null) flashlight = GetComponent<Flashlight>();
        if (hud == null) hud = FindFirstObjectByType<GameplayHUD>();
        playerSanity = GetComponent<PlayerSanity>();
        playerWarmth = GetComponent<PlayerWarmth>();
        playerOxygen = GetComponent<PlayerOxygen>();   // NOVO

        while (slots.Count < PlayerInventory.EquipmentSlotCount) slots.Add(null);
        SelectSlot(0);
    }

    void OnEnable()
    {
        if (inventory != null)
        {
            inventory.OnInventoryChanged += SyncFromInventory;
            inventory.OnItemAutoEquipped += HandleItemAutoEquipped; // NOVO
        }
    }

    void OnDisable()
    {
        if (inventory != null)
        {
            inventory.OnInventoryChanged -= SyncFromInventory;
            inventory.OnItemAutoEquipped -= HandleItemAutoEquipped; // NOVO
        }
    }

    void Start() { SyncFromInventory(); }

    // NOVO: Muda a seleção quando um item é equipado automaticamente
    void HandleItemAutoEquipped(int slotIndex)
    {
        SelectSlot(slotIndex);
    }

    void Update()
    {
        if (GameOverManager.IsGameOver || PauseManager.IsPaused || InventoryUI.IsOpen || CraftingNpc.IsMenuOpen)
            return;

        HandleSlotKeys();
        HandleScroll();
        HandleUse();
        HandleDrop();
        AnimateSlotScales();
    }

    void HandleSlotKeys()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) SelectSlot(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) SelectSlot(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) SelectSlot(2);
        if (Input.GetKeyDown(KeyCode.Alpha4)) SelectSlot(3);
        if (Input.GetKeyDown(KeyCode.Alpha5)) SelectSlot(4);
    }

    void HandleScroll()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) < 0.01f) return;

        int dir = scroll > 0f ? -1 : 1;
        int next = selectedIndex + dir;
        if (next < 0) next = slots.Count - 1;
        if (next >= slots.Count) next = 0;
        SelectSlot(next);
    }

    void HandleUse()
    {
        if (KeyBindings.GetDown(GameAction.HotbarUse)) UseSelected();
    }

    void HandleDrop()
    {
        if (KeyBindings.GetDown(GameAction.HotbarDrop)) DropSelected();
    }

    // Q dropa 1 unidade; Ctrl + Q dropa a pilha inteira
    public void DropSelected()
    {
        if (inventory == null) return;
        if (selectedIndex < 0 || selectedIndex >= slots.Count || !slots[selectedIndex].HasValue) return;

        if (Time.time < nextDropTime) return;
        nextDropTime = Time.time + dropCooldown;

        bool dropAll = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        int amount = dropAll ? inventory.GetEquippedQuantity(selectedIndex) : 1;

        inventory.DropItemFromEquipment(selectedIndex, amount);
    }

    public void SelectSlot(int index)
    {
        if (index < 0 || index >= slots.Count) return;
        selectedIndex = index;
        if (hud != null) hud.SelectSlot(index);
        UpdateItemNameDisplay();
    }

    void AnimateSlotScales()
    {
        for (int i = 0; i < slotRects.Length; i++)
        {
            if (slotRects[i] == null) continue;
            float target = (i == selectedIndex) ? selectedScale : 1f;
            slotRects[i].localScale = Vector3.Lerp(slotRects[i].localScale, Vector3.one * target, Time.unscaledDeltaTime * scaleLerpSpeed);
        }
    }

    public void SyncFromInventory()
    {
        if (inventory == null) return;
        for (int i = 0; i < slots.Count; i++)
            slots[i] = inventory.GetEquippedItem(i);

        RefreshViews();
        UpdateItemNameDisplay();
    }

    void UpdateItemNameDisplay()
    {
        if (hud == null) return;

        if (selectedIndex >= 0 && selectedIndex < slots.Count && slots[selectedIndex].HasValue)
        {
            string itemName = slots[selectedIndex].Value.ToString();
            itemName = System.Text.RegularExpressions.Regex.Replace(itemName, "([a-z])([A-Z])", "$1 $2");
            hud.ShowItemName(itemName);
        }
        else
        {
            hud.ShowItemName("");
        }
    }

    public void UseSelected()
    {
        if (selectedIndex < 0 || selectedIndex >= slots.Count || !slots[selectedIndex].HasValue) return;

        ItemType item = slots[selectedIndex].Value;

        switch (item)
        {
            case ItemType.Battery:
                if (flashlight != null && inventory != null)
                {
                    if (inventory.TryConsumeEquippedItem(selectedIndex))
                    {
                        flashlight.Recharge(100f);
                        Debug.Log("[HOTBAR] Bateria usada do slot equipado.");
                    }
                }
                break;

            case ItemType.MedicalKit:
                if (playerSanity != null && inventory != null)
                {
                    if (inventory.TryConsumeEquippedItem(selectedIndex))
                    {
                        playerSanity.RecoverSanity(medicalKitHealAmount);
                        Debug.Log($"[HOTBAR] Kit médico usado. +{medicalKitHealAmount} de sanidade.");
                    }
                }
                break;

            case ItemType.Jacket:
                if (playerWarmth != null && inventory != null)
                {
                    if (inventory.TryConsumeEquippedItem(selectedIndex))
                    {
                        playerWarmth.hasJacket = true;
                        Debug.Log("[HOTBAR] Jaqueta equipada! Perda de calor reduzida.");
                    }
                }
                break;

            // NOVO: Bebida Quente
            case ItemType.WarmDrink:
                if (playerWarmth != null && inventory != null)
                {
                    if (inventory.TryConsumeEquippedItem(selectedIndex))
                    {
                        playerWarmth.currentWarmth = Mathf.Min(playerWarmth.currentWarmth + 50f, playerWarmth.maxWarmth);
                        Debug.Log("[HOTBAR] Bebida quente usada.");
                    }
                }
                break;

            // NOVO: Cilindro de Oxigênio
            case ItemType.OxygenTank:
                var oxygen = GetComponent<PlayerOxygen>();
                if (oxygen != null && inventory != null)
                {
                    if (inventory.TryConsumeEquippedItem(selectedIndex))
                    {
                        oxygen.RestoreOxygen(50f);
                        Debug.Log("[HOTBAR] Oxigênio recarregado.");
                    }
                }
                break;
        }
    }

    void RefreshViews()
    {
        if (hud == null) return;

        for (int i = 0; i < slots.Count; i++)
        {
            Sprite sprite = slots[i].HasValue ? GetIconFor(slots[i].Value) : null;
            hud.SetSlotIcon(i, sprite);

            if (slotRects != null && i < slotRects.Length && slotRects[i] != null)
            {
                var txt = slotRects[i].GetComponentInChildren<TMPro.TMP_Text>(true);
                if (txt != null)
                {
                    int qty = inventory != null ? inventory.GetEquippedQuantity(i) : 0;
                    if (qty > 1) { txt.text = qty.ToString(); txt.enabled = true; }
                    else { txt.enabled = false; }
                }
            }
        }
    }

    Sprite GetIconFor(ItemType type)
    {
        for (int i = 0; i < iconTypes.Length && i < iconSprites.Length; i++)
            if (iconTypes[i] == type) return iconSprites[i];
        return null;
    }
}
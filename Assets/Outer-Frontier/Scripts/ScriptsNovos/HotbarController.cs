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

    public ItemType? SelectedItem =>
        (selectedIndex >= 0 && selectedIndex < slots.Count) ? slots[selectedIndex] : null;

    float nextDropTime;
    PlayerSanity playerSanity;
    PlayerWarmth playerWarmth;
    PlayerOxygen playerOxygen;
    PlayerHunger playerHunger;

    void Awake()
    {
        if (inventory == null) inventory = GetComponent<PlayerInventory>();
        if (flashlight == null) flashlight = GetComponent<Flashlight>();
        if (hud == null) hud = FindFirstObjectByType<GameplayHUD>();
        playerSanity = GetComponent<PlayerSanity>();
        playerWarmth = GetComponent<PlayerWarmth>();
        playerOxygen = GetComponent<PlayerOxygen>();
        playerHunger = GetComponent<PlayerHunger>();

        while (slots.Count < PlayerInventory.EquipmentSlotCount)
            slots.Add(null);

        SelectSlot(0);
    }

    void OnEnable()
    {
        if (inventory != null) inventory.OnInventoryChanged += SyncFromInventory;
    }

    void OnDisable()
    {
        if (inventory != null) inventory.OnInventoryChanged -= SyncFromInventory;
    }

    void Start() { SyncFromInventory(); }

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
            ItemType currentType = slots[selectedIndex].Value;
            string itemName = currentType.ToString();
            itemName = System.Text.RegularExpressions.Regex.Replace(itemName, "([a-z])([A-Z])", "$1 $2");
            itemName += RefillableContainers.GetStatusLabel(inventory, currentType);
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
            case ItemType.SubistanciaLuminosa:
                if (flashlight != null && inventory != null)
                {
                    if (inventory.TryConsumeEquippedItem(selectedIndex))
                    {
                        flashlight.Recharge(100f);
                        Debug.Log("[HOTBAR] Bateria usada do slot equipado.");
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

            case ItemType.AguaPotavel:
                if (inventory != null && RefillableContainers.TryConsumeCharge(inventory, item))
                {
                    if (playerHunger != null) playerHunger.RestoreHunger(10f);
                    UpdateItemNameDisplay();
                }
                break;

            case ItemType.GarrafaTermica:
                if (playerWarmth != null && inventory != null && RefillableContainers.TryConsumeCharge(inventory, item))
                {
                    playerWarmth.RestoreWarmth(40f);
                    UpdateItemNameDisplay();
                }
                break;

            case ItemType.CilindroDeOxigenio:
                if (playerOxygen != null && inventory != null && RefillableContainers.TryConsumeCharge(inventory, item))
                {
                    playerOxygen.RestoreOxygen(40f);
                    UpdateItemNameDisplay();
                }
                break;

            case ItemType.PeDeCabra:
                break;
        }
    }

    void UseCrowbar()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        if (Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit, 2.5f))
        {
            var target = hit.collider.GetComponentInParent<ICrowbarInteractable>();
            if (target != null)
            {
                target.OnCrowbarUse();
                Debug.Log($"[HOTBAR] Pé de cabra usado em: {hit.collider.name}");
            }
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

        var def = ItemDatabase.Get(type);
        return def != null ? def.icon : null;
    }
}
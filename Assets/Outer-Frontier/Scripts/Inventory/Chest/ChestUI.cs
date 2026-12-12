using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChestUI : MonoBehaviour
{
    public static ChestUI Instance { get; private set; }

    [Header("Configuração de Slots Vazios")]
    public int playerGridCapacity = 20;

    private GameObject runtimeUiRoot;
    private GameObject screenRoot;
    private Transform playerGridParent;
    private Transform chestGridParent;
    private GameObject slotTemplate;
    private TextMeshProUGUI chestHeaderText;

    private StorageChest currentChest;
    private PlayerInventory playerInventory;
    private readonly List<GameObject> spawnedSlots = new List<GameObject>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("[ChestUI]");
        DontDestroyOnLoad(go);
        go.AddComponent<ChestUI>();
    }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    private bool BuildInterface()
    {
        if (screenRoot != null) return true;

        GameObject prefab = Resources.Load<GameObject>("UI/ChestUI");
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (prefab == null || canvas == null)
        {
            Debug.LogError("[ChestUI] Prefab 'Resources/UI/ChestUI' ou Canvas não encontrado!");
            return false;
        }

        runtimeUiRoot = Instantiate(prefab, canvas.transform, false);
        runtimeUiRoot.name = "ChestUI_Runtime";

        Transform screen = runtimeUiRoot.transform.Find("ChestScreen");
        screenRoot = screen.gameObject;
        playerGridParent = screen.Find("PlayerWindow/PlayerSlotsPanel");
        chestGridParent = screen.Find("ChestWindow/ChestSlotsPanel");
        slotTemplate = screen.Find("SlotTemplate")?.gameObject;
        chestHeaderText = screen.Find("ChestWindow/ChestHeader")?.GetComponent<TextMeshProUGUI>();

        if (slotTemplate != null)
            slotTemplate.SetActive(false);

        Button closeBtn = screen.Find("CloseButton")?.GetComponent<Button>();
        if (closeBtn != null)
            closeBtn.onClick.AddListener(() => { if (currentChest != null) currentChest.CloseChest(); });

        screenRoot.SetActive(false);
        return true;
    }

    public void Open(StorageChest chest, PlayerInventory inventory)
    {
        if (!BuildInterface()) return;

        currentChest = chest;
        playerInventory = inventory;

        if (chestHeaderText != null)
            chestHeaderText.text = $"ITENS NO BAÚ (Máx. {chest.chestCapacity})";

        screenRoot.SetActive(true);
        screenRoot.transform.SetAsLastSibling();
        RefreshUI();
    }

    public void Close()
    {
        if (screenRoot != null) screenRoot.SetActive(false);

        StorageChest chest = currentChest;
        currentChest = null;
        playerInventory = null;

        if (chest != null && StorageChest.IsChestOpen)
            chest.CloseChest();
    }

    public void RefreshUI()
    {
        foreach (var obj in spawnedSlots) Destroy(obj);
        spawnedSlots.Clear();

        if (currentChest == null || playerInventory == null || slotTemplate == null) return;

        // 1. Preenche slots da Mochila + slots vazios até completar playerGridCapacity
        int pIndex = 0;
        foreach (var kvp in playerInventory.GetItemsSnapshot())
        {
            if (kvp.Key == ItemType.Key) continue;
            CreateFilledSlot(playerGridParent, kvp.Key, kvp.Value, pIndex++, isChestSlot: false);
        }
        while (pIndex < playerGridCapacity)
        {
            CreateEmptySlot(playerGridParent);
            pIndex++;
        }

        // 2. Preenche slots do Baú + slots vazios até completar chestCapacity
        int cIndex = 0;
        foreach (var kvp in ChestStorageManager.GetChestItems(currentChest.chestID))
        {
            CreateFilledSlot(chestGridParent, kvp.Key, kvp.Value, cIndex++, isChestSlot: true);
        }
        while (cIndex < currentChest.chestCapacity)
        {
            CreateEmptySlot(chestGridParent);
            cIndex++;
        }
    }

    private void CreateFilledSlot(Transform parent, ItemType item, int count, int index, bool isChestSlot)
    {
        GameObject go = Instantiate(slotTemplate, parent, false);
        go.SetActive(true);
        spawnedSlots.Add(go);

        InventorySlotView view = go.GetComponent<InventorySlotView>();
        if (view != null)
        {
            view.Configure(null, go.GetComponent<Image>());
            string displayName = Regex.Replace(item.ToString(), "([a-z])([A-Z])", "$1 $2");
            view.SetItem(item, count, displayName, index, false);
        }

        Button btn = go.GetComponent<Button>();
        if (btn == null) btn = go.AddComponent<Button>();
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => TransferItem(item, count, isChestSlot));
    }

    private void CreateEmptySlot(Transform parent)
    {
        GameObject go = Instantiate(slotTemplate, parent, false);
        go.SetActive(true);
        spawnedSlots.Add(go);

        InventorySlotView view = go.GetComponent<InventorySlotView>();
        if (view != null)
            view.Configure(null, go.GetComponent<Image>());

        foreach (var tmp in go.GetComponentsInChildren<TextMeshProUGUI>(true))
            tmp.text = "";

        Transform iconTr = go.transform.Find("ItemIcon");
        if (iconTr != null)
            iconTr.gameObject.SetActive(false);

        Button btn = go.GetComponent<Button>();
        if (btn != null)
            btn.interactable = false;
    }

    private void TransferItem(ItemType item, int totalCount, bool fromChestToPlayer)
    {
        bool transferAll = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        int amount = transferAll ? totalCount : 1;

        if (fromChestToPlayer)
        {
            if (ChestStorageManager.RemoveItemFromChest(currentChest.chestID, item, amount))
                playerInventory.AddItem(item, 0, amount);
        }
        else
        {
            var chestDict = ChestStorageManager.GetChestItems(currentChest.chestID);
            if (!chestDict.ContainsKey(item) && chestDict.Count >= currentChest.chestCapacity)
                return;

            if (playerInventory.TryConsumeItems(new Dictionary<ItemType, int> { { item, amount } }))
                ChestStorageManager.AddItemToChest(currentChest.chestID, item, amount);
        }

        RefreshUI();
    }
}
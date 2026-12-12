using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class RefillStation : MonoBehaviour
{
    [Header("Tipo desta Estação")]
    [Tooltip("Agua = enche AguaPotavel | Calor = enche GarrafaTermica | Oxigenio = enche CilindroDeOxigenio")]
    public RefillableContainers.StationType stationType = RefillableContainers.StationType.Agua;

    [Min(0.2f)] public float holdDuration = 1.5f;

    [Header("Textos na Tela")]
    public string wrongItemText = "Equipe o recipiente vazio correspondente na Hotbar";
    public string alreadyFullText = "Este recipiente já está cheio";
    public string readyPrompt = "Segure [Botão Direito] para reabastecer";
    public string progressText = "Reabastecendo...";

    [Header("Evento Extra (Opcional)")]
    public UnityEvent onRefilled;

    private HotbarController hotbar;
    private PlayerInventory inventory;
    private Transform playerRoot;

    private float holdTimer;
    private bool isPlayerInRange;

    private ItemType RequiredItem
    {
        get
        {
            switch (stationType)
            {
                case RefillableContainers.StationType.Agua: return ItemType.AguaPotavel;
                case RefillableContainers.StationType.Calor: return ItemType.GarrafaTermica;
                default: return ItemType.CilindroDeOxigenio;
            }
        }
    }

    private void Start()
    {
        hotbar = FindFirstObjectByType<HotbarController>();
        if (hotbar != null)
        {
            playerRoot = hotbar.transform.root;
            inventory = hotbar.inventory != null ? hotbar.inventory : hotbar.GetComponentInParent<PlayerInventory>();
        }
        else
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                playerRoot = player.transform.root;
                inventory = player.GetComponentInParent<PlayerInventory>();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (IsPlayerCollider(other))
            isPlayerInRange = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (IsPlayerCollider(other))
        {
            isPlayerInRange = false;
            holdTimer = 0f;
            if (CrowbarPromptUI.Instance != null)
                CrowbarPromptUI.Instance.Hide(this);
        }
    }

    private void OnDisable()
    {
        if (CrowbarPromptUI.Instance != null)
            CrowbarPromptUI.Instance.Hide(this);
    }

    private bool IsPlayerCollider(Collider other)
    {
        if (other == null) return false;
        if (other.CompareTag("Player")) return true;
        if (playerRoot != null && (other.transform == playerRoot || other.transform.IsChildOf(playerRoot)))
            return true;
        return other.GetComponentInParent<HotbarController>() != null;
    }

    private void Update()
    {
        if (!isPlayerInRange || IsAnyMenuOpen() || hotbar == null || inventory == null)
        {
            holdTimer = 0f;
            if (CrowbarPromptUI.Instance != null)
                CrowbarPromptUI.Instance.Hide(this);
            return;
        }

        ItemType required = RequiredItem;

        if (hotbar.SelectedItem != required)
        {
            holdTimer = 0f;
            if (CrowbarPromptUI.Instance != null)
                CrowbarPromptUI.Instance.Show(this, CrowbarPromptUI.PromptState.MissingItem, wrongItemText);
            return;
        }

        if (!RefillableContainers.HasEmptyContainer(inventory, required))
        {
            holdTimer = 0f;
            if (CrowbarPromptUI.Instance != null)
                CrowbarPromptUI.Instance.Show(this, CrowbarPromptUI.PromptState.MissingItem, alreadyFullText);
            return;
        }

        if (Input.GetMouseButton(1))
        {
            holdTimer += Time.deltaTime;
            if (holdTimer >= holdDuration)
            {
                CompleteRefill(required);
                return;
            }
        }
        else if (holdTimer > 0f)
        {
            holdTimer = 0f;
        }

        if (CrowbarPromptUI.Instance != null)
        {
            if (holdTimer > 0f)
                CrowbarPromptUI.Instance.Show(this, CrowbarPromptUI.PromptState.InProgress, progressText, holdTimer / holdDuration);
            else
                CrowbarPromptUI.Instance.Show(this, CrowbarPromptUI.PromptState.Ready, readyPrompt);
        }
    }

    private void CompleteRefill(ItemType item)
    {
        holdTimer = 0f;

        if (RefillableContainers.TryRefillOne(inventory, item))
        {
            hotbar.SyncFromInventory();
            onRefilled?.Invoke();
        }
    }

    private static bool IsAnyMenuOpen()
    {
        return GameOverManager.IsGameOver ||
               PauseManager.IsPaused ||
               InventoryUI.IsOpen ||
               CraftingNpc.IsMenuOpen ||
               StorageChest.IsChestOpen;
    }
}
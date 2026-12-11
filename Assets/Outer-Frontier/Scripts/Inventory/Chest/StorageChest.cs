using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider))]
public class StorageChest : MonoBehaviour, IInteractable
{
    [Header("Identificação Única do Baú")]
    public string chestID = "Bau_Cabana_01";

    [Header("Configuração")]
    public int chestCapacity = 20;

    public static bool IsChestOpen { get; private set; }
    private static StorageChest activeChest;

    private bool playerInRange;

    // O baú fica bloqueado somente na primeira passagem pela cabana.
    private bool IsBlockedByIntro =>
        SceneManager.GetActiveScene().name == "InHouse" && !StoryIntroManager.CabinExited;
    private PlayerInventory playerInventory;
    private PlayerMovement playerMovement;
    private bool movementWasEnabled;

    private void Awake()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    public Transform GetInteractionTransform() => transform;

    public string GetInteractionName() => "Abrir Baú";

    // NOVO: Baú não tem delay
    public float GetCooldownProgress() => 1f;

    private void Update()
    {
        if (PauseManager.IsPaused || CraftingNpc.IsMenuOpen || InventoryUI.IsOpen) return;

        if (IsChestOpen && activeChest == this && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseChest();
        }
    }

    public void Interact()
    {
        if (IsBlockedByIntro) return;

        if (playerInRange && !IsChestOpen)
        {
            OpenChest();
        }
    }

    public void OpenChest()
    {
        if (IsBlockedByIntro || playerInventory == null || IsChestOpen) return;

        activeChest = this;
        IsChestOpen = true;

        if (playerMovement != null)
        {
            movementWasEnabled = playerMovement.enabled;
            playerMovement.enabled = false;
        }

        if (InteractionUI.Instance != null) InteractionUI.Instance.HidePrompt();
        if (ChestUI.Instance != null) ChestUI.Instance.Open(this, playerInventory);
    }

    public void CloseChest()
    {
        if (activeChest != this) return;

        IsChestOpen = false;
        activeChest = null;

        if (playerMovement != null) playerMovement.enabled = movementWasEnabled;
        if (ChestUI.Instance != null) ChestUI.Instance.Close();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = true;
        playerInventory = other.GetComponentInParent<PlayerInventory>();
        playerMovement = other.GetComponentInParent<PlayerMovement>();

        if (!IsBlockedByIntro && !IsChestOpen && InteractionUI.Instance != null)
            InteractionUI.Instance.AddNearby(this);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = false;

        if (InteractionUI.Instance != null) InteractionUI.Instance.RemoveNearby(this);

        if (IsChestOpen && activeChest == this) CloseChest();
    }
}
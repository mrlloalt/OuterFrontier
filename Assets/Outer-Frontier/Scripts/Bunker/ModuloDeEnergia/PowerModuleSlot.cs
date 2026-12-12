using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider))]
public class PowerModuleSlot : MonoBehaviour
{
    [Header("Persistência entre Cenas")]
    [Tooltip("ID único deste painel de energia. Deixe vazio para gerar automático pelo nome e posição.")]
    public string slotID;

    [Header("Configuração do Painel")]
    [Tooltip("Portas ou bloqueios que serão abertos (desativados) quando o Módulo de Energia for inserido.")]
    public GameObject[] doorsToUnlock;

    [Tooltip("Opcional: objeto visual do módulo encaixado no painel (começa desativado e acende ao instalar).")]
    public GameObject installedModuleVisual;

    [Min(0.2f)] public float holdDuration = 1.8f;

    [Header("Textos na Tela")]
    public string missingItemText = "Equipe o Módulo de Energia na Hotbar";
    public string readyPrompt = "Segure [Botão Direito] para instalar o Módulo de Energia";
    public string progressText = "Instalando Módulo de Energia...";

    [Header("Evento Extra (Opcional)")]
    public UnityEvent onPowerRestored;

    private static readonly HashSet<string> poweredSlots = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPoweredSlots() => poweredSlots.Clear();

    public static void ResetAllSavedSlots() => poweredSlots.Clear();

    private HotbarController hotbar;
    private PlayerInventory inventory;
    private Transform playerRoot;

    private float holdTimer;
    private bool isPowered;
    private bool isPlayerInRange;

    private string GetUniqueID()
    {
        if (!string.IsNullOrWhiteSpace(slotID))
            return slotID.Trim();

        string sceneName = SceneManager.GetActiveScene().name;
        Vector3 pos = transform.position;
        return $"{sceneName}_{gameObject.name}_{Mathf.RoundToInt(pos.x)}_{Mathf.RoundToInt(pos.y)}_{Mathf.RoundToInt(pos.z)}";
    }

    private void Start()
    {
        if (poweredSlots.Contains(GetUniqueID()))
        {
            isPowered = true;
            ApplyPoweredState();
            return;
        }

        if (installedModuleVisual != null)
            installedModuleVisual.SetActive(false);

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
        if (isPowered) return;

        if (!isPlayerInRange || IsAnyMenuOpen())
        {
            holdTimer = 0f;
            if (CrowbarPromptUI.Instance != null)
                CrowbarPromptUI.Instance.Hide(this);
            return;
        }

        if (!IsPowerModuleSelected())
        {
            holdTimer = 0f;
            if (CrowbarPromptUI.Instance != null)
                CrowbarPromptUI.Instance.Show(this, CrowbarPromptUI.PromptState.MissingItem, missingItemText);
            return;
        }

        if (Input.GetMouseButton(1))
        {
            holdTimer += Time.deltaTime;
            if (holdTimer >= holdDuration)
            {
                InstallPowerModule();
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

    private void InstallPowerModule()
    {
        if (!ConsumeSelectedPowerModule())
        {
            holdTimer = 0f;
            return;
        }

        isPowered = true;
        isPlayerInRange = false;
        holdTimer = holdDuration;

        poweredSlots.Add(GetUniqueID());

        if (CrowbarPromptUI.Instance != null)
            CrowbarPromptUI.Instance.Hide(this);

        ApplyPoweredState();
        onPowerRestored?.Invoke();
    }

    private bool ConsumeSelectedPowerModule()
    {
        if (hotbar == null || inventory == null) return false;

        for (int i = 0; i < hotbar.slots.Count; i++)
        {
            if (hotbar.slots[i] == ItemType.ModuloDeEnergia && hotbar.SelectedItem == ItemType.ModuloDeEnergia)
            {
                if (inventory.GetEquippedItem(i) == ItemType.ModuloDeEnergia)
                    return inventory.TryConsumeEquippedItem(i);
            }
        }

        return false;
    }

    private void ApplyPoweredState()
    {
        if (installedModuleVisual != null)
            installedModuleVisual.SetActive(true);

        if (doorsToUnlock != null)
        {
            foreach (GameObject door in doorsToUnlock)
            {
                if (door != null) door.SetActive(false);
            }
        }
    }

    private bool IsPowerModuleSelected()
    {
        return hotbar != null && hotbar.SelectedItem == ItemType.ModuloDeEnergia;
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
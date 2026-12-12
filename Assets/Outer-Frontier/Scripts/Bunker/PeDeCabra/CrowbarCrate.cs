using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider))]
public class CrowbarCrate : MonoBehaviour
{
    [Header("Persistência entre Cenas")]
    [Tooltip("ID único desta caixa. Deixe vazio para gerar automático pelo nome e posição.")]
    public string crateID;

    [Header("Configuração da Caixa")]
    [Tooltip("Itens no chão que estavam dentro da caixa (começam escondidos e aparecem quando a caixa abre).")]
    public GameObject[] droppedItemsToReveal;
    [Min(0.2f)] public float holdDuration = 1.5f;

    [Header("Textos na Tela")]
    public string missingItemText = "Equipe o Pé de Cabra na Hotbar";
    public string readyPrompt = "Segure [Botão Direito] para abrir a caixa";
    public string progressText = "Abrindo caixa...";

    [Header("Evento Extra (Opcional)")]
    public UnityEvent onCrateOpened;

    private static readonly HashSet<string> openedCrates = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOpenedCrates() => openedCrates.Clear();

    public static void ResetAllSavedCrates() => openedCrates.Clear();

    private HotbarController hotbar;
    private Transform playerRoot;

    private float holdTimer;
    private bool isOpened;
    private bool isPlayerInRange;

    private string GetUniqueID()
    {
        if (!string.IsNullOrWhiteSpace(crateID))
            return crateID.Trim();

        string sceneName = SceneManager.GetActiveScene().name;
        Vector3 pos = transform.position;
        return $"{sceneName}_{gameObject.name}_{Mathf.RoundToInt(pos.x)}_{Mathf.RoundToInt(pos.y)}_{Mathf.RoundToInt(pos.z)}";
    }

    private void Start()
    {
        if (openedCrates.Contains(GetUniqueID()))
        {
            isOpened = true;
            if (droppedItemsToReveal != null)
            {
                foreach (GameObject itemObj in droppedItemsToReveal)
                {
                    if (itemObj != null) itemObj.SetActive(true);
                }
            }
            gameObject.SetActive(false);
            return;
        }

        if (droppedItemsToReveal != null)
        {
            foreach (GameObject itemObj in droppedItemsToReveal)
            {
                if (itemObj != null) itemObj.SetActive(false);
            }
        }

        hotbar = FindFirstObjectByType<HotbarController>();
        if (hotbar != null)
            playerRoot = hotbar.transform.root;
        else
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerRoot = player.transform.root;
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
        if (isOpened) return;

        if (!isPlayerInRange || IsAnyMenuOpen())
        {
            holdTimer = 0f;
            if (CrowbarPromptUI.Instance != null)
                CrowbarPromptUI.Instance.Hide(this);
            return;
        }

        if (!IsCrowbarSelected())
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
                OpenCrate();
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

    private void OpenCrate()
    {
        isOpened = true;
        isPlayerInRange = false;
        holdTimer = holdDuration;

        openedCrates.Add(GetUniqueID());

        if (CrowbarPromptUI.Instance != null)
            CrowbarPromptUI.Instance.Hide(this);

        if (droppedItemsToReveal != null)
        {
            foreach (GameObject itemObj in droppedItemsToReveal)
            {
                if (itemObj != null) itemObj.SetActive(true);
            }
        }

        onCrateOpened?.Invoke();
        gameObject.SetActive(false);
    }

    private bool IsCrowbarSelected()
    {
        return hotbar != null && hotbar.SelectedItem == ItemType.PeDeCabra;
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
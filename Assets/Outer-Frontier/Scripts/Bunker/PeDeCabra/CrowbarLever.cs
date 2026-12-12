using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider))]
public class CrowbarLever : MonoBehaviour
{
    [Header("Persistência entre Cenas")]
    [Tooltip("ID único desta alavanca. Deixe vazio para gerar automático pelo nome e posição.")]
    public string leverID;

    [Header("Configuração da Alavanca")]
    [Tooltip("Portas que serão abertas (desativadas) quando a alavanca for acionada.")]
    public GameObject[] doorsToUnlock;
    [Min(0.2f)] public float holdDuration = 2.2f;

    [Header("Textos na Tela")]
    public string missingItemText = "Equipe o Pé de Cabra na Hotbar";
    public string readyPrompt = "Segure [Botão Direito] para usar o Pé de Cabra como alavanca";
    public string progressText = "Forçando alavanca...";

    [Header("Evento Extra (Opcional)")]
    public UnityEvent onLeverActivated;

    private static readonly HashSet<string> activatedLevers = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetActivatedLevers() => activatedLevers.Clear();

    public static void ResetAllSavedLevers() => activatedLevers.Clear();

    private HotbarController hotbar;
    private Transform playerRoot;

    private float holdTimer;
    private bool isActivated;
    private bool isPlayerInRange;

    private string GetUniqueID()
    {
        if (!string.IsNullOrWhiteSpace(leverID))
            return leverID.Trim();

        string sceneName = SceneManager.GetActiveScene().name;
        Vector3 pos = transform.position;
        return $"{sceneName}_{gameObject.name}_{Mathf.RoundToInt(pos.x)}_{Mathf.RoundToInt(pos.y)}_{Mathf.RoundToInt(pos.z)}";
    }

    private void Start()
    {
        if (activatedLevers.Contains(GetUniqueID()))
        {
            isActivated = true;
            if (doorsToUnlock != null)
            {
                foreach (GameObject door in doorsToUnlock)
                {
                    if (door != null) door.SetActive(false);
                }
            }
            return;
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
        if (isActivated) return;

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
                ActivateLever();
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

    private void ActivateLever()
    {
        isActivated = true;
        isPlayerInRange = false;
        holdTimer = holdDuration;

        activatedLevers.Add(GetUniqueID());

        if (CrowbarPromptUI.Instance != null)
            CrowbarPromptUI.Instance.Hide(this);

        if (doorsToUnlock != null)
        {
            foreach (GameObject door in doorsToUnlock)
            {
                if (door != null) door.SetActive(false);
            }
        }

        onLeverActivated?.Invoke();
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
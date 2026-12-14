using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider))]
public class CrowbarDoor : MonoBehaviour
{
    [Header("Persistência entre Cenas")]
    [Tooltip("Nome/ID único desta porta. Deixe vazio para gerar automático pelo nome e posição.")]
    public string doorID;

    [Header("Configuração da Porta")]
    [Tooltip("Objeto da porta (ou pai com Animator). Se vazio, usa este próprio objeto.")]
    public GameObject doorToOpen;
    [Tooltip("Animator da porta. Se vazio, procura automaticamente neste objeto ou no Door To Open.")]
    public Animator doorAnimator;
    [Tooltip("Nome do parâmetro Trigger no Animator para abrir a porta.")]
    public string openTriggerName = "Open";
    [Tooltip("Colisor sólido da porta (não o Trigger de interação) que será desligado ao abrir.")]
    public Collider blockingCollider;
    [Min(0.2f)] public float holdDuration = 1.8f;

    [Header("Textos na Tela")]
    public string missingItemText = "Equipe o Pé de Cabra na Hotbar";
    public string readyPrompt = "Segure [Botão Direito] para arrombar a porta";
    public string progressText = "Arrombando porta...";

    [Header("Evento Extra (Opcional)")]
    public UnityEvent onDoorOpened;

    private static readonly HashSet<string> openedDoors = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOpenedDoors() => openedDoors.Clear();

    public static void ResetAllSavedDoors() => openedDoors.Clear();

    private HotbarController hotbar;
    private Transform playerRoot;

    private float holdTimer;
    private bool isOpened;
    private bool isPlayerInRange;

    private string GetUniqueID()
    {
        if (!string.IsNullOrWhiteSpace(doorID))
            return doorID.Trim();

        string sceneName = SceneManager.GetActiveScene().name;
        Vector3 pos = transform.position;
        return $"{sceneName}_{gameObject.name}_{Mathf.RoundToInt(pos.x)}_{Mathf.RoundToInt(pos.y)}_{Mathf.RoundToInt(pos.z)}";
    }

    private void Awake()
    {
        if (doorAnimator == null)
        {
            GameObject target = doorToOpen != null ? doorToOpen : gameObject;
            doorAnimator = target.GetComponent<Animator>();
            if (doorAnimator == null)
                doorAnimator = target.GetComponentInChildren<Animator>();
        }
    }

    private void Start()
    {
        if (openedDoors.Contains(GetUniqueID()))
        {
            isOpened = true;
            ApplyOpenedState(instant: true);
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
                OpenDoor();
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

    private void OpenDoor()
    {
        isOpened = true;
        isPlayerInRange = false;
        holdTimer = holdDuration;

        openedDoors.Add(GetUniqueID());

        if (CrowbarPromptUI.Instance != null)
            CrowbarPromptUI.Instance.Hide(this);

        ApplyOpenedState(instant: false);

        onDoorOpened?.Invoke();
    }

    private void ApplyOpenedState(bool instant)
    {
        if (blockingCollider != null)
            blockingCollider.enabled = false;

        if (doorAnimator != null)
        {
            if (instant)
                doorAnimator.Play(openTriggerName, 0, 1f);
            else
                doorAnimator.SetTrigger(openTriggerName);
        }
        else
        {
            // Fallback: se não houver Animator configurado, desativa o objeto como antes
            GameObject target = doorToOpen != null ? doorToOpen : gameObject;
            target.SetActive(false);
        }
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
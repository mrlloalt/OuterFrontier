using UnityEngine;

[RequireComponent(typeof(Collider))]
public class StoryNoteInteractable : MonoBehaviour
{
    [Header("Conteúdo da História")]
    [TextArea(6, 20)]
    public string noteText = "Escreva aqui a parte da história deste bilhete...";

    [Header("Prompt de Interação")]
    public string interactPrompt = "Pressione [E] para ler";
    public KeyCode interactKey = KeyCode.E;

    private Transform playerRoot;
    private bool isPlayerInRange;

    private void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
            playerRoot = player.transform.root;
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
        if (!isPlayerInRange || IsBlockedByMenu())
        {
            if (CrowbarPromptUI.Instance != null)
                CrowbarPromptUI.Instance.Hide(this);
            return;
        }

        if (CrowbarPromptUI.Instance != null)
            CrowbarPromptUI.Instance.Show(this, CrowbarPromptUI.PromptState.Ready, interactPrompt);

        if (Input.GetKeyDown(interactKey))
        {
            if (CrowbarPromptUI.Instance != null)
                CrowbarPromptUI.Instance.Hide(this);

            StoryNoteUI.EnsureExists();
            if (StoryNoteUI.Instance != null)
                StoryNoteUI.Instance.Show(string.Empty, noteText);
        }
    }

    private static bool IsBlockedByMenu()
    {
        return StoryNoteUI.IsOpen ||
               GameOverManager.IsGameOver ||
               PauseManager.IsPaused ||
               InventoryUI.IsOpen ||
               CraftingNpc.IsMenuOpen ||
               StorageChest.IsChestOpen;
    }
}
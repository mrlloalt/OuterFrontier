using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public sealed class ForestBoundaryDialogue : MonoBehaviour, IInteractable
{
    [Header("Diálogo do Adulto")]
    [SerializeField, TextArea(2, 3)]
    private string question = "O caminho à frente leva à floresta. Quer ir agora?";

    [Header("Interação e Cena")]
    [Tooltip("Texto que aparece embaixo do 'E' quando o player chega perto.")]
    [SerializeField] private string interactionName = "Ir para a floresta";

    [Tooltip("Nome exato da cena que vai ser carregada se o jogador aceitar.")]
    [SerializeField] private string targetSceneName = "Forest";

    private bool playerInRange;
    private bool enterForestAfterClosing;
    private bool sessionStarted;
    private CraftingSceneSession session;
    private PlayerMovement playerMovement;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    // --- IInteractable ---
    public Transform GetInteractionTransform() => transform;

    public string GetInteractionName() => interactionName;

    public float GetCooldownProgress() => 1f;

    public void Interact()
    {
        if (session != null)
            return;

        if (PauseManager.IsPaused || GameOverManager.IsGameOver ||
            CraftingNpc.IsMenuOpen || SimpleDialogueUI.IsOpen)
            return;

        if (playerMovement == null)
            playerMovement = FindAnyObjectByType<PlayerMovement>();

        if (playerMovement == null)
        {
            Debug.LogError("[BoundaryDialogue] PlayerMovement não encontrado.", this);
            return;
        }

        enterForestAfterClosing = false;
        sessionStarted = false;

        if (InteractionUI.Instance != null)
            InteractionUI.Instance.HidePrompt();

        session = new GameObject("BoundaryAdultDialogueSession").AddComponent<CraftingSceneSession>();
        session.Begin(this, playerMovement, BindAdultInterface, OnSessionClosed);
    }

    private bool BindAdultInterface(GameObject adultInterface)
    {
        if (adultInterface == null)
            return false;

        CraftingNpcUIReferences ui = adultInterface.GetComponent<CraftingNpcUIReferences>();
        if (ui == null || ui.homePanel == null || ui.conversationText == null ||
            ui.talkButton == null || ui.exitButton == null)
        {
            Debug.LogError("[BoundaryDialogue] A interface real do Adulto está sem as referências necessárias.", this);
            return false;
        }

        ui.homePanel.SetActive(true);
        if (ui.recipesPanel != null) ui.recipesPanel.SetActive(false);
        if (ui.recipeDetailsPanel != null) ui.recipeDetailsPanel.SetActive(false);

        if (ui.messageText != null)
            ui.messageText.text = string.Empty;

        ui.conversationText.text = question;

        SetButtonVisible(ui.shareFoodButton, false);
        SetButtonVisible(ui.craftButton, false);
        SetButtonVisible(ui.questionsButton, false);
        SetButtonVisible(ui.talkButton, true);
        SetButtonVisible(ui.exitButton, true);

        RectTransform yesRect = ui.talkButton.transform as RectTransform;
        RectTransform noRect = ui.exitButton.transform as RectTransform;
        if (yesRect != null) yesRect.anchoredPosition = new Vector2(924f, -58f);
        if (noRect != null) noRect.anchoredPosition = new Vector2(924f, -176f);

        SetButtonLabel(ui.talkButton, "SIM");
        SetButtonLabel(ui.exitButton, "NÃO");

        ui.talkButton.onClick.RemoveListener(ChooseYes);
        ui.exitButton.onClick.RemoveListener(ChooseNo);
        ui.talkButton.onClick.AddListener(ChooseYes);
        ui.exitButton.onClick.AddListener(ChooseNo);

        sessionStarted = true;
        return true;
    }

    private static void SetButtonVisible(Button button, bool visible)
    {
        if (button != null)
            button.gameObject.SetActive(visible);
    }

    private static void SetButtonLabel(Button button, string label)
    {
        if (button == null)
            return;

        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
            text.text = label;
    }

    private void ChooseYes()
    {
        if (session == null)
            return;

        enterForestAfterClosing = true;
        session.RequestClose();
    }

    private void ChooseNo()
    {
        if (session == null)
            return;

        enterForestAfterClosing = false;
        session.RequestClose();
    }

    private void OnSessionClosed()
    {
        session = null;

        bool shouldEnter = enterForestAfterClosing && sessionStarted && !GameOverManager.IsGameOver;
        enterForestAfterClosing = false;
        sessionStarted = false;

        if (shouldEnter)
        {
            if (InteractionUI.Instance != null)
                InteractionUI.Instance.RemoveNearby(this);

            if (SceneLoader.Instance != null)
                SceneLoader.Instance.LoadScene(targetSceneName, "Player");
            else
                SceneManager.LoadScene(targetSceneName);
            return;
        }

        // Se apertou NÃO e continua dentro do trigger, garante que o prompt [E] continue disponível
        if (playerInRange && InteractionUI.Instance != null)
            InteractionUI.Instance.AddNearby(this);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInRange = true;
        playerMovement = other.GetComponentInParent<PlayerMovement>();

        if (InteractionUI.Instance != null)
            InteractionUI.Instance.AddNearby(this);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInRange = false;

        if (InteractionUI.Instance != null)
            InteractionUI.Instance.RemoveNearby(this);
    }

    private void OnDestroy()
    {
        if (session != null)
            session.RequestClose();
    }
}
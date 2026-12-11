using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class WalkieTalkieUI : MonoBehaviour
{
    public static bool CanUseWalkieTalkie;
    public static bool IsOpen { get; private set; }

    [Header("Referências")]
    public CraftingSceneView sceneView;

    private GameObject uiInstance;
    private PlayerMovement playerMovement;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetWalkieState()
    {
        CanUseWalkieTalkie = false;
        IsOpen = false;
    }

    private void Start()
    {
        playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (sceneView == null)
            sceneView = FindAnyObjectByType<CraftingSceneView>();
    }

    private void Update()
    {
        bool insideCabin = SceneManager.GetActiveScene().name == "InHouse";
        bool canUseHere = CanUseWalkieTalkie && StoryIntroManager.CabinExited && !insideCabin;

        // Se a cena mudar para a cabana com o rádio aberto, fecha-o imediatamente.
        if (IsOpen && !canUseHere)
        {
            CloseUI();
            return;
        }

        if (!canUseHere || PauseManager.IsPaused) return;

        if (KeyBindings.GetDown(GameAction.WalkieTalkie))
        {
            if (IsOpen)
            {
                CloseUI();
                return;
            }

            if (SimpleDialogueUI.IsOpen || InventoryUI.IsOpen || CraftingNpc.IsMenuOpen)
                return;

            OpenUI();
        }
    }

    public void ToggleFromHUD()
    {
        bool insideCabin = SceneManager.GetActiveScene().name == "InHouse";
        bool canUseHere = CanUseWalkieTalkie && StoryIntroManager.CabinExited && !insideCabin;
        if (!canUseHere || PauseManager.IsPaused || GameOverManager.IsGameOver ||
            InventoryUI.IsOpen || QuestJournalOverlay.IsOpen || CraftingNpc.IsMenuOpen ||
            StorageChest.IsChestOpen || SimpleDialogueUI.IsOpen) return;

        if (IsOpen) CloseUI();
        else OpenUI();
    }

    private void OpenUI()
    {
        if (sceneView == null)
        {
            Debug.LogError("[WalkieTalkieUI] CraftingSceneView não encontrado.", this);
            return;
        }

        uiInstance = sceneView.CreateInterface();
        if (uiInstance == null)
        {
            Debug.LogError("[WalkieTalkieUI] Não foi possível criar a interface.", this);
            return;
        }

        CraftingNpcUIReferences uiRefs = uiInstance.GetComponent<CraftingNpcUIReferences>();
        if (uiRefs == null || uiRefs.homePanel == null)
        {
            Debug.LogError("[WalkieTalkieUI] A interface não contém homePanel.", this);
            Destroy(uiInstance);
            uiInstance = null;
            return;
        }

        IsOpen = true;
        PlayerMovement.SetControlsLocked(true);
        uiRefs.homePanel.SetActive(true);

        if (uiRefs.conversationText != null)
            uiRefs.conversationText.text = "Estou na escuta, garoto!";

        if (uiRefs.craftButton != null) uiRefs.craftButton.gameObject.SetActive(false);
        if (uiRefs.shareFoodButton != null) uiRefs.shareFoodButton.gameObject.SetActive(false);
        if (uiRefs.talkButton != null) uiRefs.talkButton.gameObject.SetActive(false);

        if (uiRefs.questionsButton != null)
        {
            uiRefs.questionsButton.gameObject.SetActive(true);
            TextMeshProUGUI label = uiRefs.questionsButton.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = "Checar status do adulto";

            uiRefs.questionsButton.onClick.RemoveAllListeners();
            uiRefs.questionsButton.onClick.AddListener(() =>
            {
                if (uiRefs.conversationText != null)
                    uiRefs.conversationText.text = "Estou ferido, mas aguento firme. Como você está aí fora?";
            });
        }

        if (uiRefs.exitButton != null)
        {
            uiRefs.exitButton.gameObject.SetActive(true);
            TextMeshProUGUI label = uiRefs.exitButton.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = "Desligar comunicador";

            uiRefs.exitButton.onClick.RemoveAllListeners();
            uiRefs.exitButton.onClick.AddListener(CloseUI);
        }

        // O layout original é pensado para ocupar quase toda a tela; o rádio usa uma versão menor.
        sceneView.SetInterfaceScale(1f);

        // CraftingSceneView cria o Canvas inativo; só ativar os painéis não o torna visível.
        uiInstance.SetActive(true);
    }

    private void CloseUI()
    {
        IsOpen = false;
        if (sceneView != null) sceneView.SetInterfaceScale(1f);
        PlayerMovement.SetControlsLocked(false);

        if (uiInstance != null)
            Destroy(uiInstance);
        uiInstance = null;
    }

    private void OnDestroy()
    {
        if (IsOpen)
            CloseUI();
    }
}
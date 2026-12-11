using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum AdultStoryMilestone
{
    SouthBunkerDiscovered,
    PowerModuleFound,
    CommunicatorPartsCollected,
    FinalStageApproached
}

public enum AdultQuestionTopic
{
    Planet,
    Creature,
    Survivors,
    Ship,
    Bunkers
}

/// <summary>Persistent hunger, conversation recovery, and story dialogue for the Adult NPC.</summary>
public sealed class AdultStatusManager : MonoBehaviour
{
    public const float MaxHunger = 150f;
    public const float HungerDrainPerMinute = 2f;
    public const float ConversationPeriodSeconds = 20f * 60f;
    public const float ConversationSanityRecovery = 35f;

    private static AdultStatusManager instance;
    private static float hunger = MaxHunger;
    private static float periodElapsed;
    private static int conversationsUsedThisPeriod;
    private static bool hungerDeathTriggered;
    private static bool stateInitialized;
    private static int lastConversationLineIndex = -1;
    private static readonly HashSet<int> usedConversationLines = new HashSet<int>();
    private static readonly HashSet<AdultStoryMilestone> reportedMilestones = new HashSet<AdultStoryMilestone>();
    private static readonly HashSet<AdultStoryMilestone> completedMilestones = new HashSet<AdultStoryMilestone>();
    private static readonly HashSet<AdultQuestionTopic> unlockedTopics = new HashSet<AdultQuestionTopic>();

    private GameObject automaticDialogueCanvas;
    private CanvasGroup automaticDialogueGroup;
    private TextMeshProUGUI automaticDialogueText;
    private Coroutine hideDialogueCoroutine;
    private readonly Queue<string> pendingAutomaticDialogues = new Queue<string>();

    public static float CurrentHunger => hunger;
    public static bool CanRecoverSanityThisPeriod => conversationsUsedThisPeriod == 0;
    public static float SecondsUntilConversationReset => Mathf.Max(0f, ConversationPeriodSeconds - periodElapsed);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeState()
    {
        instance = null;
        hunger = MaxHunger;
        periodElapsed = 0f;
        conversationsUsedThisPeriod = 0;
        hungerDeathTriggered = false;
        stateInitialized = false;
        usedConversationLines.Clear();
        lastConversationLineIndex = -1;
        reportedMilestones.Clear();
        completedMilestones.Clear();
        unlockedTopics.Clear();
        unlockedTopics.Add(AdultQuestionTopic.Planet);
        unlockedTopics.Add(AdultQuestionTopic.Survivors);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreatePersistentManager()
    {
        if (instance != null)
            return;

        GameObject managerObject = new GameObject("AdultStatusManager");
        managerObject.AddComponent<AdultStatusManager>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        InitializeStateIfNeeded();
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name == "MainMenu")
        {
            pendingAutomaticDialogues.Clear();
            HideAutomaticDialogue();
            return;
        }

        if (!stateInitialized || GameOverManager.IsGameOver)
            return;

        // Hunger and cooldowns use gameplay time, which stops while paused.
        float elapsed = Time.deltaTime;
        if (elapsed <= 0f)
            return;

        if (!hungerDeathTriggered)
        {
            hunger = Mathf.Max(0f, hunger - HungerDrainPerMinute * elapsed / 60f);
            if (hunger <= 0f)
                TriggerAdultDeath();
        }

        periodElapsed += elapsed;
        if (periodElapsed >= ConversationPeriodSeconds)
        {
            periodElapsed %= ConversationPeriodSeconds;
            conversationsUsedThisPeriod = 0;
        }

        bool dialogueAlreadyVisible = automaticDialogueCanvas != null && automaticDialogueCanvas.activeSelf;
        if (pendingAutomaticDialogues.Count > 0 && !HasBlockingMenuOpen() && !dialogueAlreadyVisible)
            ShowAutomaticDialogue(pendingAutomaticDialogues.Dequeue());
    }

    private static void InitializeStateIfNeeded()
    {
        if (stateInitialized)
            return;

        hunger = MaxHunger;
        periodElapsed = 0f;
        conversationsUsedThisPeriod = 0;
        hungerDeathTriggered = false;
        usedConversationLines.Clear();
        lastConversationLineIndex = -1;
        reportedMilestones.Clear();
        completedMilestones.Clear();
        unlockedTopics.Clear();
        unlockedTopics.Add(AdultQuestionTopic.Planet);
        unlockedTopics.Add(AdultQuestionTopic.Survivors);
        stateInitialized = true;
    }

    public static void ResetForNewGame()
    {
        InitializeStateIfNeeded();
        hunger = MaxHunger;
        periodElapsed = 0f;
        conversationsUsedThisPeriod = 0;
        hungerDeathTriggered = false;
        usedConversationLines.Clear();
        lastConversationLineIndex = -1;
        reportedMilestones.Clear();
        completedMilestones.Clear();
        unlockedTopics.Clear();
        unlockedTopics.Add(AdultQuestionTopic.Planet);
        unlockedTopics.Add(AdultQuestionTopic.Survivors);
        if (instance != null && instance.automaticDialogueCanvas != null)
            instance.automaticDialogueCanvas.SetActive(false);
        if (instance != null)
            instance.pendingAutomaticDialogues.Clear();
    }

    // ===== Save =====

    public static void ExportToSave(SaveData data)
    {
        InitializeStateIfNeeded();
        data.hasAdultState = true;
        data.adultHunger = hunger;
        data.adultPeriodElapsed = periodElapsed;
        data.adultConversationsUsed = conversationsUsedThisPeriod;
        data.adultReportedMilestones = new List<int>();
        foreach (AdultStoryMilestone m in reportedMilestones) data.adultReportedMilestones.Add((int)m);
        data.adultCompletedMilestones = new List<int>();
        foreach (AdultStoryMilestone m in completedMilestones) data.adultCompletedMilestones.Add((int)m);
        data.adultUnlockedTopics = new List<int>();
        foreach (AdultQuestionTopic t in unlockedTopics) data.adultUnlockedTopics.Add((int)t);
    }

    /// <summary>Saves antigos (sem estado do Adulto) comecam com ele alimentado.</summary>
    public static void ImportFromSave(SaveData data)
    {
        ResetForNewGame();
        if (data == null || !data.hasAdultState) return;

        // Minimo de 1 para nao morrer no instante em que o save carrega
        hunger = Mathf.Clamp(data.adultHunger, 1f, MaxHunger);
        periodElapsed = Mathf.Clamp(data.adultPeriodElapsed, 0f, ConversationPeriodSeconds);
        conversationsUsedThisPeriod = Mathf.Max(0, data.adultConversationsUsed);
        if (data.adultReportedMilestones != null)
            foreach (int m in data.adultReportedMilestones) reportedMilestones.Add((AdultStoryMilestone)m);
        if (data.adultCompletedMilestones != null)
            foreach (int m in data.adultCompletedMilestones) completedMilestones.Add((AdultStoryMilestone)m);
        if (data.adultUnlockedTopics != null)
            foreach (int t in data.adultUnlockedTopics) unlockedTopics.Add((AdultQuestionTopic)t);
    }

    public static float RestoreHunger(float amount)
    {
        InitializeStateIfNeeded();
        float previous = hunger;
        hunger = Mathf.Clamp(hunger + Mathf.Max(0f, amount), 0f, MaxHunger);
        return hunger - previous;
    }

    public static bool TryRecoverSanity(PlayerSanity sanity, out float recovered)
    {
        recovered = 0f;
        if (sanity == null || GameOverManager.IsGameOver || conversationsUsedThisPeriod > 0 ||
            sanity.currentSanity >= sanity.maxSanity)
            return false;

        float previous = sanity.currentSanity;
        sanity.RecoverSanity(ConversationSanityRecovery);
        recovered = sanity.currentSanity - previous;
        if (recovered <= 0f)
            return false;

        conversationsUsedThisPeriod++;
        return true;
    }

    public static string GetNextConversationLine()
    {
        AdultDialogueCatalog catalog = AdultDialogueCatalog.Load();
        if (catalog == null || catalog.conversationLines == null || catalog.conversationLines.Count == 0)
            return string.Empty;

        if (usedConversationLines.Count >= catalog.conversationLines.Count)
            usedConversationLines.Clear();

        // Avoid an unbounded retry when a catalog has only one line.
        List<int> availableIndices = new List<int>();
        for (int i = 0; i < catalog.conversationLines.Count; i++)
        {
            if (!usedConversationLines.Contains(i) &&
                (catalog.conversationLines.Count == 1 || i != lastConversationLineIndex))
                availableIndices.Add(i);
        }

        if (availableIndices.Count == 0)
        {
            usedConversationLines.Clear();
            for (int i = 0; i < catalog.conversationLines.Count; i++)
                if (catalog.conversationLines.Count == 1 || i != lastConversationLineIndex)
                    availableIndices.Add(i);
        }

        int index = availableIndices[Random.Range(0, availableIndices.Count)];

        usedConversationLines.Add(index);
        lastConversationLineIndex = index;
        return catalog.GetConversationLine(index);
    }

    public static bool IsTopicUnlocked(AdultQuestionTopic topic)
    {
        return unlockedTopics.Contains(topic);
    }

    public static void ReportMilestone(AdultStoryMilestone milestone, PlayerInventory inventory = null)
    {
        InitializeStateIfNeeded();
        AdultDialogueCatalog catalog = AdultDialogueCatalog.Load();
        if (catalog == null)
        {
            Debug.LogError("Crie o asset Resources/AdultDialogueCatalog para configurar as falas do Adulto.");
            return;
        }

        string line = string.Empty;
        if (milestone == AdultStoryMilestone.CommunicatorPartsCollected)
        {
            List<string> missing = new List<string>();
            if (inventory == null || inventory.GetTotalItemCount(ItemType.Componentes) < 2) missing.Add("componentes");
            if (inventory == null || inventory.GetTotalItemCount(ItemType.FiosDeCobre) < 1) missing.Add("fios de cobre");
            if (inventory == null || inventory.GetTotalItemCount(ItemType.Battery) < 1) missing.Add("uma bateria");

            bool complete = missing.Count == 0;
            if (complete)
            {
                if (!completedMilestones.Add(milestone))
                    return;
                reportedMilestones.Add(milestone);
            }
            else if (!reportedMilestones.Add(milestone))
                return;

            unlockedTopics.Add(AdultQuestionTopic.Ship);
            line = catalog.GetMilestoneDialogue(milestone, complete, string.Join(", ", missing));
        }
        else if (!reportedMilestones.Add(milestone))
            return;

        switch (milestone)
        {
            case AdultStoryMilestone.SouthBunkerDiscovered:
                unlockedTopics.Add(AdultQuestionTopic.Bunkers);
                break;
            case AdultStoryMilestone.PowerModuleFound:
                unlockedTopics.Add(AdultQuestionTopic.Ship);
                unlockedTopics.Add(AdultQuestionTopic.Bunkers);
                break;
            case AdultStoryMilestone.CommunicatorPartsCollected:
                break;
            default:
                unlockedTopics.Add(AdultQuestionTopic.Creature);
                break;
        }

        if (milestone != AdultStoryMilestone.CommunicatorPartsCollected)
            line = catalog.GetMilestoneDialogue(milestone);

        if (instance != null && !string.IsNullOrWhiteSpace(line))
            instance.ShowAutomaticDialogue(line);
    }

    private void TriggerAdultDeath()
    {
        if (hungerDeathTriggered)
            return;

        hungerDeathTriggered = true;
        hunger = 0f;
        if (GameOverManager.Instance != null)
            GameOverManager.Instance.ShowAdultDeathEnding();
        else
            Debug.LogError("A fome do Adulto chegou a zero, mas GameOverManager não está ativo.");
    }

    private void ShowAutomaticDialogue(string line)
    {
        if (GameOverManager.IsGameOver || SceneManager.GetActiveScene().name == "MainMenu")
            return;

        if (HasBlockingMenuOpen())
        {
            pendingAutomaticDialogues.Enqueue(line);
            return;
        }

        if (automaticDialogueCanvas != null && automaticDialogueCanvas.activeSelf)
        {
            pendingAutomaticDialogues.Enqueue(line);
            return;
        }

        EnsureDialogueCanvas();
        if (automaticDialogueCanvas == null || automaticDialogueGroup == null || automaticDialogueText == null)
            return;

        automaticDialogueText.text = line;
        automaticDialogueCanvas.SetActive(true);
        automaticDialogueGroup.alpha = 1f;
        if (hideDialogueCoroutine != null)
            StopCoroutine(hideDialogueCoroutine);
        hideDialogueCoroutine = StartCoroutine(HideDialogueAfterDelay());
    }

    public static void HideAutomaticDialogue()
    {
        if (instance == null)
            return;

        if (instance.hideDialogueCoroutine != null)
        {
            instance.StopCoroutine(instance.hideDialogueCoroutine);
            instance.hideDialogueCoroutine = null;
        }
        if (instance.automaticDialogueCanvas != null)
            instance.automaticDialogueCanvas.SetActive(false);
    }

    private static bool HasBlockingMenuOpen()
    {
        return CraftingNpc.IsMenuOpen || PauseManager.IsPaused || InventoryUI.IsAnyOpen;
    }

    private IEnumerator HideDialogueAfterDelay()
    {
        yield return new WaitForSecondsRealtime(7f);
        if (automaticDialogueGroup != null)
            automaticDialogueGroup.alpha = 0f;
        if (automaticDialogueCanvas != null)
            automaticDialogueCanvas.SetActive(false);
        hideDialogueCoroutine = null;
    }

    private void EnsureDialogueCanvas()
    {
        if (automaticDialogueCanvas != null)
            return;

        GameObject dialoguePrefab = Resources.Load<GameObject>("UI/AdultAutomaticDialogue");
        if (dialoguePrefab == null)
        {
            Debug.LogError("Prefab editável de diálogo não encontrado em Assets/Resources/UI/AdultAutomaticDialogue.prefab.");
            return;
        }

        automaticDialogueCanvas = Instantiate(dialoguePrefab, transform, false);
        automaticDialogueCanvas.name = "AdultAutomaticDialogue";
        AdultDialogueUIReferences references = automaticDialogueCanvas.GetComponent<AdultDialogueUIReferences>();
        if (references == null || references.canvasGroup == null || references.dialogueText == null)
        {
            Debug.LogError("Preencha AdultDialogueUIReferences no prefab do diálogo automático.");
            Destroy(automaticDialogueCanvas);
            automaticDialogueCanvas = null;
            return;
        }

        automaticDialogueGroup = references.canvasGroup;
        automaticDialogueText = references.dialogueText;
        automaticDialogueText.textWrappingMode = TextWrappingModes.Normal;
        automaticDialogueText.enableAutoSizing = true;
        automaticDialogueText.fontSizeMin = 16f;
        automaticDialogueText.fontSizeMax = 23f;
        automaticDialogueText.overflowMode = TextOverflowModes.Overflow;
        automaticDialogueCanvas.SetActive(false);
    }
}
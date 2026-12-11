using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Serviço da sessão, compartilhado por todas as cenas; o Canvas não é persistente.</summary>
public static class QuestManager
{
    public static event Action OnChanged;
    private static QuestJournal journal;
    public static QuestJournal Journal { get { EnsureInitialized(); return journal; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        journal = null;
        OnChanged = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void EnsureInitialized()
    {
        if (journal != null) return;
        QuestCatalog catalog = Resources.Load<QuestCatalog>("Quests/QuestCatalog");
        journal = new QuestJournal(catalog != null ? catalog.quests : null);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single || scene.name == SaveManager.MenuSceneName) return;
        EvaluateScene(scene.name);
        OnChanged?.Invoke();
    }

    private static void EvaluateScene(string sceneName)
    {
        // Uma visita também satisfaz a próxima missão se ela pedir a cena onde já estamos.
        int limit = Journal.Quests.Count;
        for (int i = 0; i < limit; i++)
            if (!Journal.Record(QuestObjectiveType.VisitScene, default, sceneName, 1)) break;
    }

    private static void Record(QuestObjectiveType type, ItemType item, int amount)
    {
        if (SceneManager.GetActiveScene().name == SaveManager.MenuSceneName || GameOverManager.IsGameOver) return;
        if (!Journal.Record(type, item, null, amount)) return;
        EvaluateScene(SceneManager.GetActiveScene().name);
        OnChanged?.Invoke();
    }

    public static void ReportCollection(ItemType item, int quantity)
    {
        if (quantity <= 0) return;
        Record(QuestObjectiveType.CollectItem, item, quantity);
        // Marcos de primeira aquisição permitem objetivos retrospectivos de uma unidade.
        ReportEvent("collect:" + item);
    }

    public static void ReportCraft(ItemType item, int quantity)
    {
        if (quantity <= 0) return;
        Record(QuestObjectiveType.CraftItem, item, quantity);
        ReportEvent("craft:" + item);
    }

    public static void ReportEvent(string eventId)
    {
        if (!Application.isPlaying || SceneManager.GetActiveScene().name == SaveManager.MenuSceneName || GameOverManager.IsGameOver) return;
        if (!Journal.RecordEvent(eventId)) return;
        EvaluateScene(SceneManager.GetActiveScene().name);
        OnChanged?.Invoke();
    }

    public static void ResetProgress()
    {
        journal = null;
        EnsureInitialized();
        OnChanged?.Invoke();
    }

    public static void ExportToSave(SaveData data)
    {
        data.quests = Journal.Export();
        data.questEvents = Journal.ExportEvents();
    }

    // Chamado ANTES de carregar a cena, para não contar a chegada na sessão anterior.
    public static void ImportFromSave(SaveData data)
    {
        Journal.Import(data.quests, data.questEvents);
        OnChanged?.Invoke();
    }
}

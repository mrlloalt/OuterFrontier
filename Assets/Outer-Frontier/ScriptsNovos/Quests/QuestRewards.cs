using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Entrega as recompensas das missões do PDF quando elas são concluídas.
/// Cada recompensa é entregue uma única vez: o registro fica salvo junto com os eventos da história.
/// Não precisa colocar em cena (cria sozinho ao iniciar o jogo).
/// </summary>
public static class QuestRewards
{
    public struct Reward
    {
        public ItemType item;
        public int amount;
        public Reward(ItemType item, int amount) { this.item = item; this.amount = amount; }
    }

    // ID da missão -> itens
    private static readonly Dictionary<string, Reward[]> Table = new Dictionary<string, Reward[]>
    {
        { "missao_1_1", new[] { new Reward(ItemType.SubistanciaLuminosa, 1) } },
        { "missao_1_2", new[] { new Reward(ItemType.SopaDeCogumelo, 1) } },
        { "missao_1_3", new[] { new Reward(ItemType.RecipienteMetalico, 1) } },
        { "missao_1_4", new[] { new Reward(ItemType.PeDeCabra, 1), new Reward(ItemType.SopaDeCogumeloComCarne, 1) } },
        { "missao_3_1", new[] { new Reward(ItemType.Sucata, 2) } },
        { "missao_3_2", new[] { new Reward(ItemType.Sucata, 2) } },
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Object.FindFirstObjectByType<QuestRewardRunner>() != null) return;
        GameObject go = new GameObject("QuestRewardRunner");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<QuestRewardRunner>();
    }

    internal static string RewardEventId(string questId) => "recompensa:" + questId;

    internal static void Check(PlayerInventory inventory)
    {
        QuestJournal journal = QuestManager.Journal;
        foreach (QuestData quest in journal.Quests)
        {
            if (quest == null || !journal.IsComplete(quest)) continue;
            if (!Table.TryGetValue(quest.questId, out Reward[] rewards)) continue;
            string eventId = RewardEventId(quest.questId);
            if (journal.HasEvent(eventId)) continue;

            // registra primeiro para nunca entregar duas vezes
            QuestManager.ReportEvent(eventId);
            var lines = new List<string>();
            foreach (Reward reward in rewards)
            {
                inventory.AddItem(reward.item, 0, reward.amount);
                lines.Add("+" + reward.amount + " " + ItemLabel(reward.item));
            }
            GameplayHUD hud = Object.FindFirstObjectByType<GameplayHUD>();
            if (hud != null) hud.ShowCenterNotification("Missão concluída!\n" + string.Join("  ", lines));
            return; // uma missão por vez, as outras são entregues nos próximos ciclos
        }
    }

    private static string ItemLabel(ItemType item)
    {
        var def = ItemDatabase.Get(item);
        if (def != null && !string.IsNullOrWhiteSpace(def.displayName)) return def.displayName;
        return Regex.Replace(item.ToString(), "([a-z])([A-Z])", "$1 $2");
    }
}

internal sealed class QuestRewardRunner : MonoBehaviour
{
    private float nextCheck;
    private PlayerInventory inventory;

    private void Update()
    {
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.5f;

        if (SceneManager.GetActiveScene().name == SaveManager.MenuSceneName || GameOverManager.IsGameOver) return;
        if (inventory == null) inventory = FindFirstObjectByType<PlayerInventory>();
        if (inventory == null) return;
        QuestRewards.Check(inventory);
    }
}
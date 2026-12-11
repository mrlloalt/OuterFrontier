using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class QuestObjectiveSave
{
    public string objectiveId;
    public int count;
}

[Serializable]
public sealed class QuestSaveEntry
{
    public string questId;
    public bool completed;
    public List<QuestObjectiveSave> objectives = new List<QuestObjectiveSave>();
}

/// <summary>Progresso da sessão. Nunca modifica os assets de definição das quests.</summary>
public sealed class QuestJournal
{
    private readonly List<QuestData> quests = new List<QuestData>();
    private readonly Dictionary<string, QuestSaveEntry> progress = new Dictionary<string, QuestSaveEntry>();
    private readonly HashSet<string> storyEvents = new HashSet<string>(StringComparer.Ordinal);
    public IReadOnlyList<QuestData> Quests => quests;
    public QuestData ActiveQuest => quests.Find(q => !progress[q.questId].completed);

    public QuestJournal(IEnumerable<QuestData> definitions)
    {
        if (definitions == null) return;
        foreach (QuestData quest in definitions)
        {
            if (quest == null || string.IsNullOrWhiteSpace(quest.questId) || progress.ContainsKey(quest.questId)) continue;
            var ids = new HashSet<string>();
            bool valid = quest.objectives != null && quest.objectives.Count > 0;
            if (valid)
                foreach (var objective in quest.objectives)
                    if (objective == null || string.IsNullOrWhiteSpace(objective.id) || !ids.Add(objective.id) ||
                        (objective.type == QuestObjectiveType.StoryEvent && string.IsNullOrWhiteSpace(objective.eventId))) valid = false;
            if (!valid)
            {
                Debug.LogWarning("[QUEST] Missão ignorada: objetivos vazios ou IDs inválidos em " + quest.name);
                continue;
            }
            quests.Add(quest);
            progress.Add(quest.questId, new QuestSaveEntry { questId = quest.questId });
        }
    }

    public int GetCount(QuestData quest, QuestData.Objective objective)
    {
        if (quest == null || objective == null || !progress.TryGetValue(quest.questId, out var entry)) return 0;
        return entry.objectives.Find(o => o.objectiveId == objective.id)?.count ?? 0;
    }

    public bool IsComplete(QuestData quest) => quest != null && progress.TryGetValue(quest.questId, out var entry) && entry.completed;

    public bool Record(QuestObjectiveType type, ItemType item, string sceneName, int amount)
    {
        if (type == QuestObjectiveType.StoryEvent) return false; // Eventos têm IDs, não são itens.
        QuestData quest = ActiveQuest;
        if (quest == null || amount <= 0) return false;
        bool changed = false;
        foreach (var objective in quest.objectives)
        {
            if (objective.type != type) continue;
            if (type == QuestObjectiveType.VisitScene)
            {
                if (!string.Equals(objective.sceneName, sceneName, StringComparison.Ordinal)) continue;
            }
            else if (objective.item != item) continue;

            int before = GetCount(quest, objective);
            // Visitar é uma condição, não conta novamente ao recarregar a mesma cena/save.
            int after = type == QuestObjectiveType.VisitScene ? objective.RequiredAmount
                : (int)Math.Min(objective.RequiredAmount, (long)before + amount);
            if (after == before) continue;
            SetCount(progress[quest.questId], objective.id, after);
            changed = true;
        }
        if (changed)
        {
            progress[quest.questId].completed = AllObjectivesComplete(quest);
            ApplyRememberedEvents();
        }
        return changed;
    }

    public bool HasEvent(string eventId) => !string.IsNullOrWhiteSpace(eventId) && storyEvents.Contains(eventId);

    public bool RecordEvent(string eventId)
    {
        if (string.IsNullOrWhiteSpace(eventId)) return false;
        bool changed = storyEvents.Add(eventId);
        QuestData quest = ActiveQuest;
        if (quest != null)
        {
            foreach (var objective in quest.objectives)
            {
                if (objective.type != QuestObjectiveType.StoryEvent || objective.eventId != eventId) continue;
                if (GetCount(quest, objective) >= objective.RequiredAmount) continue;
                SetCount(progress[quest.questId], objective.id, objective.RequiredAmount);
                changed = true;
            }
            progress[quest.questId].completed = AllObjectivesComplete(quest);
        }
        // Um evento só se propaga para objetivos futuros explicitamente retrospectivos.
        return ApplyRememberedEvents() || changed;
    }

    private bool ApplyRememberedEvents()
    {
        bool changed = false;
        for (int i = 0; i < quests.Count; i++)
        {
            QuestData quest = ActiveQuest;
            if (quest == null) break;
            foreach (var objective in quest.objectives)
            {
                if (objective.type != QuestObjectiveType.StoryEvent || !objective.trackBeforeActivation ||
                    !storyEvents.Contains(objective.eventId) || GetCount(quest, objective) >= objective.RequiredAmount) continue;
                SetCount(progress[quest.questId], objective.id, objective.RequiredAmount);
                changed = true;
            }
            if (!AllObjectivesComplete(quest)) break;
            progress[quest.questId].completed = true;
            changed = true;
        }
        return changed;
    }

    public List<string> ExportEvents()
    {
        var result = new List<string>(storyEvents);
        result.Sort(StringComparer.Ordinal);
        return result;
    }

    private bool AllObjectivesComplete(QuestData quest)
    {
        foreach (var objective in quest.objectives)
            if (GetCount(quest, objective) < objective.RequiredAmount) return false;
        return true;
    }

    private static void SetCount(QuestSaveEntry entry, string id, int count)
    {
        var objective = entry.objectives.Find(o => o.objectiveId == id);
        if (objective == null) entry.objectives.Add(new QuestObjectiveSave { objectiveId = id, count = count });
        else objective.count = count;
    }

    public List<QuestSaveEntry> Export()
    {
        var result = new List<QuestSaveEntry>();
        foreach (QuestData quest in quests)
        {
            var entry = new QuestSaveEntry { questId = quest.questId, completed = IsComplete(quest) };
            foreach (var objective in quest.objectives)
                entry.objectives.Add(new QuestObjectiveSave { objectiveId = objective.id, count = GetCount(quest, objective) });
            result.Add(entry);
        }
        return result;
    }

    public void Import(List<QuestSaveEntry> saved, List<string> savedEvents = null)
    {
        foreach (var entry in progress.Values) { entry.completed = false; entry.objectives.Clear(); }
        storyEvents.Clear();
        if (savedEvents != null)
            foreach (string id in savedEvents)
                if (!string.IsNullOrWhiteSpace(id)) storyEvents.Add(id);
        if (saved == null) { ApplyRememberedEvents(); return; } // Saves anteriores ao sistema de quests.
        foreach (QuestData quest in quests)
        {
            var source = saved.Find(e => e != null && e.questId == quest.questId);
            if (source == null) continue;
            foreach (var objective in quest.objectives)
            {
                var value = source.objectives?.Find(o => o != null && o.objectiveId == objective.id);
                SetCount(progress[quest.questId], objective.id, Mathf.Clamp(value?.count ?? 0, 0, objective.RequiredAmount));
            }
            progress[quest.questId].completed = source.completed || AllObjectivesComplete(quest);
        }
        ApplyRememberedEvents();
    }
}

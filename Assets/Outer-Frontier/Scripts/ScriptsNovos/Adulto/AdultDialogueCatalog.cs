using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DialogosDoAdulto", menuName = "Adulto/Catálogo de diálogos")]
public sealed class AdultDialogueCatalog : ScriptableObject
{
    [Serializable]
    public sealed class TopicEntry
    {
        public AdultQuestionTopic topic;
        [TextArea(1, 2)] public string title;
        [TextArea(3, 8)] public string dialogue;
    }

    [Serializable]
    public sealed class MilestoneEntry
    {
        public AdultStoryMilestone milestone;
        [TextArea(3, 8)] public string dialogue;
        [TextArea(3, 8)] public string dialogueWhenComplete;
    }

    [Header("Conversas aleatórias")]
    [Tooltip("Adicione uma linha por elemento. O Adulto escolhe uma fala sem repetir até percorrer a lista.")]
    [TextArea(2, 4)] public List<string> conversationLines = new List<string>();

    [Header("Assuntos que o jogador pode perguntar")]
    public List<TopicEntry> topics = new List<TopicEntry>();

    [Header("Falas automáticas ao avançar na história")]
    public List<MilestoneEntry> milestones = new List<MilestoneEntry>();

    public static AdultDialogueCatalog Load()
    {
        return Resources.Load<AdultDialogueCatalog>("AdultDialogueCatalog");
    }

    public string GetConversationLine(int index)
    {
        if (conversationLines == null || conversationLines.Count == 0)
            return string.Empty;
        return conversationLines[Mathf.Abs(index) % conversationLines.Count];
    }

    public string GetTopicTitle(AdultQuestionTopic topic)
    {
        TopicEntry entry = FindTopic(topic);
        return entry != null ? entry.title : topic.ToString();
    }

    public string GetTopicDialogue(AdultQuestionTopic topic)
    {
        TopicEntry entry = FindTopic(topic);
        return entry != null ? entry.dialogue : string.Empty;
    }

    public string GetMilestoneDialogue(AdultStoryMilestone milestone, bool complete = false, string missing = "")
    {
        if (milestones == null) return string.Empty;
        foreach (MilestoneEntry entry in milestones)
            if (entry != null && entry.milestone == milestone)
                return ((complete && !string.IsNullOrEmpty(entry.dialogueWhenComplete)
                    ? entry.dialogueWhenComplete : entry.dialogue) ?? string.Empty).Replace("{missing}", missing);
        return string.Empty;
    }

    private TopicEntry FindTopic(AdultQuestionTopic topic)
    {
        if (topics == null) return null;
        foreach (TopicEntry entry in topics)
            if (entry != null && entry.topic == topic)
                return entry;
        return null;
    }
}

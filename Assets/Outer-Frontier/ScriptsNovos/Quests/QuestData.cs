using System;
using System.Collections.Generic;
using UnityEngine;

// Preserve os valores existentes: eles já estão serializados nos assets.
public enum QuestObjectiveType { CollectItem = 0, CraftItem = 1, VisitScene = 2, StoryEvent = 3 }

[CreateAssetMenu(fileName = "NovaQuest", menuName = "OuterFrontier/Quests/Quest")]
public sealed class QuestData : ScriptableObject
{
    [Serializable]
    public sealed class Objective
    {
        [Tooltip("ID permanente deste objetivo. Não altere depois de distribuir saves.")]
        public string id = "objetivo";
        public string description = "Descrição do objetivo";
        public QuestObjectiveType type;
        public ItemType item;
        [Tooltip("Nome exato da cena, para VisitScene.")]
        public string sceneName;
        [Tooltip("ID enviado por QuestEventRelay ou QuestManager.ReportEvent.")]
        public string eventId;
        [Tooltip("Para StoryEvent: aproveita descobertas/peças registradas antes de esta missão ficar ativa.")]
        public bool trackBeforeActivation;
        [Min(1)] public int requiredAmount = 1;
        public int RequiredAmount => Mathf.Max(1, requiredAmount);
    }

    [Tooltip("ID permanente da missão, usado nos salvamentos.")]
    public string questId = "nova_quest";
    public string title = "Nova missão";
    [Min(0)] public int actNumber;
    public string actTitle;
    [TextArea] public string description;
    public List<Objective> objectives = new List<Objective>();
}

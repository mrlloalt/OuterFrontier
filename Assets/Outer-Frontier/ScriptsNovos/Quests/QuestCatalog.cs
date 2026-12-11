using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "QuestCatalog", menuName = "OuterFrontier/Quests/Catálogo")]
public sealed class QuestCatalog : ScriptableObject
{
    [Tooltip("Ordem das missões. A próxima começa quando todos os objetivos da anterior terminam.")]
    public List<QuestData> quests = new List<QuestData>();
}

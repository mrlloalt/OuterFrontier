using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class QuestSystemValidation
{
    [MenuItem("Tools/Quests/Validar progresso e salvamento")]
    public static void Run()
    {
        var a = ScriptableObject.CreateInstance<QuestData>();
        var b = ScriptableObject.CreateInstance<QuestData>();
        int checks = 0;
        void Check(bool success, string message) { if (!success) throw new Exception("[QUEST TEST] " + message); checks++; }
        try
        {
            a.questId = "abrigo";
            a.objectives = new List<QuestData.Objective>
            {
                new QuestData.Objective { id = "madeira", type = QuestObjectiveType.CollectItem, item = ItemType.Wood, requiredAmount = 3 },
                new QuestData.Objective { id = "casa", type = QuestObjectiveType.VisitScene, sceneName = "InHouse" }
            };
            b.questId = "comida";
            b.objectives = new List<QuestData.Objective>
            {
                new QuestData.Objective { id = "carne", type = QuestObjectiveType.CraftItem, item = ItemType.CarneCozida, requiredAmount = 2 }
            };
            var journal = new QuestJournal(new[] { a, b });
            Check(journal.ActiveQuest == a, "Primeira missão ativa");
            Check(!journal.Record(QuestObjectiveType.CraftItem, ItemType.CarneCozida, null, 1), "Missão futura não recebe eventos");
            Check(!journal.Record(QuestObjectiveType.CollectItem, ItemType.Battery, null, 1), "Item diferente não conta");
            Check(!journal.Record(QuestObjectiveType.CollectItem, ItemType.Wood, null, -1), "Quantidade negativa rejeitada");
            journal.Record(QuestObjectiveType.CollectItem, ItemType.Wood, null, 2);
            var saved = journal.Export();
            journal.Record(QuestObjectiveType.CollectItem, ItemType.Wood, null, int.MaxValue);
            Check(journal.GetCount(a, a.objectives[0]) == 3, "Contagem limitada sem overflow");
            Check(saved[0].objectives[0].count == 2, "Snapshot não compartilha estado mutável");
            Check(!journal.IsComplete(a), "Todos os objetivos são obrigatórios");
            Check(!journal.Record(QuestObjectiveType.VisitScene, default, "MainMenu", 1), "Cena diferente não conta");
            journal.Record(QuestObjectiveType.VisitScene, default, "InHouse", 1);
            Check(journal.IsComplete(a) && journal.ActiveQuest == b, "Conclusão desbloqueia a próxima");
            Check(journal.GetCount(b, b.objectives[0]) == 0, "Evento não vaza para próxima missão");
            journal.Record(QuestObjectiveType.CraftItem, ItemType.CarneCozida, null, 2);
            Check(journal.ActiveQuest == null, "Todas as missões concluídas");
            var data = new SaveData { quests = journal.Export() };
            var restored = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            var loaded = new QuestJournal(new[] { a, b });
            loaded.Import(restored.quests);
            Check(loaded.ActiveQuest == null && loaded.IsComplete(a) && loaded.IsComplete(b), "Roundtrip JSON preserva conclusão");
            loaded.Import(saved);
            a.objectives.Reverse();
            Check(loaded.GetCount(a, a.objectives[1]) == 2, "IDs preservam progresso ao reordenar objetivos");
            loaded.Import(null);
            Check(loaded.ActiveQuest == a && loaded.GetCount(a, a.objectives[1]) == 0, "Save antigo sem quests é aceito");
            var oldSave = JsonUtility.FromJson<SaveData>("{\"sceneName\":\"SampleScene\",\"version\":1}");
            loaded.Import(oldSave.quests);
            Check(loaded.ActiveQuest == a, "JSON anterior à implementação é aceito");
            loaded.Record(QuestObjectiveType.VisitScene, default, "InHouse", 1);
            Check(!loaded.Record(QuestObjectiveType.VisitScene, default, "InHouse", 1), "Recarregar cena não duplica visita");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(QuestSetup.PrefabPath);
            Check(prefab != null, "Prefab salvo no projeto");
            var tracker = prefab.GetComponent<QuestTrackerUI>();
            Check(tracker != null && tracker.objectiveRows.Length == 4, "Panels de objetivos serializados");
            Check(prefab.transform.Find("QuestPanel/HeaderPanel") != null, "HeaderPanel editável");
            Check(prefab.transform.Find("QuestPanel/ObjectivesPanel/ObjectivePanel_1") != null, "ObjectivePanel editável");
            Check(prefab.GetComponentsInChildren<UnityEngine.UI.LayoutGroup>(true).Length == 0, "Layout manual sem reposicionamento automático");
            File.WriteAllText("Library/QuestValidation.txt", checks + " verificações passaram: progresso, sequência, save, compatibilidade e prefab.");
            Debug.Log("[QUEST TEST] " + checks + " verificações passaram.");
        }
        finally { UnityEngine.Object.DestroyImmediate(a); UnityEngine.Object.DestroyImmediate(b); }
    }
}

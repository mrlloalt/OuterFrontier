using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Dados gravados em cada slot de save (JSON).</summary>
[Serializable]
public class SaveItemEntry
{
    public string item;
    public int count;
}

[Serializable]
public class SaveEquippedEntry
{
    public string item = "";
    public int count;
    public List<int> keyIDs = new List<int>();
}

/// Novo inv
[Serializable]
public class SaveChestEntry
{
    public string chestID;
    public List<SaveItemEntry> items = new List<SaveItemEntry>();
}

[Serializable]
public class SaveData
{
    public int version = 1;

    // Resumo do slot
    public string sceneName;
    public string locationName;
    public float playTimeSeconds;
    public long savedAtTicks;

    // Player
    public Vector3 playerPosition;
    public float playerYaw;

    // Status (-1 = o player nao tinha esse componente, nao aplica)
    public float oxygen = -1f;
    public float warmth = -1f;
    public float sanity = -1f;
    public float hunger = -1f;
    public float stamina = -1f;
    public float flashlightBattery = -1f;
    public bool hasJacket;
    public bool flashlightUpgrade;

    // Inventario
    public List<SaveItemEntry> items = new List<SaveItemEntry>();
    public List<int> keyIDs = new List<int>();
    public List<SaveEquippedEntry> equipped = new List<SaveEquippedEntry>();

    // Checkpoint
    public bool hasCheckpoint;
    public Vector3 checkpointPosition;
    public string checkpointScene = "";

    // Itens do cenario que ja foram coletados
    public List<string> collectedItems = new List<string>();

    // Itens do cenario em cooldown de respawn ("id#tempoDeJogoEmQueVolta")
    public List<string> itemRespawns = new List<string>();

    /// Novo inv
    // Baús de armazenamento
    public List<SaveChestEntry> chests = new List<SaveChestEntry>();

    // Quests (IDs estaveis permitem mudar a ordem dos objetivos sem perder progresso)
    public List<QuestSaveEntry> quests = new List<QuestSaveEntry>();
    public List<string> questEvents = new List<string>();

    // Adulto (false = save antigo, sem estado do Adulto)
    public bool hasAdultState;
    public float adultHunger;
    public float adultPeriodElapsed;
    public int adultConversationsUsed;
    public List<int> adultReportedMilestones = new List<int>();
    public List<int> adultCompletedMilestones = new List<int>();
    public List<int> adultUnlockedTopics = new List<int>();
}
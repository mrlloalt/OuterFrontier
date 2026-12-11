using System;
using System.Collections.Generic;
using UnityEngine;

public static class ChestStorageManager
{
    private static readonly Dictionary<string, Dictionary<ItemType, int>> chestInventories =
        new Dictionary<string, Dictionary<ItemType, int>>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetAll()
    {
        chestInventories.Clear();
    }

    public static Dictionary<ItemType, int> GetChestItems(string chestID)
    {
        if (string.IsNullOrEmpty(chestID)) return new Dictionary<ItemType, int>();
        if (!chestInventories.TryGetValue(chestID, out var items))
        {
            items = new Dictionary<ItemType, int>();
            chestInventories[chestID] = items;
        }
        return items;
    }

    public static void AddItemToChest(string chestID, ItemType item, int amount)
    {
        if (string.IsNullOrEmpty(chestID) || amount <= 0) return;
        var items = GetChestItems(chestID);
        items[item] = items.TryGetValue(item, out int current) ? current + amount : amount;
    }

    public static bool RemoveItemFromChest(string chestID, ItemType item, int amount)
    {
        if (string.IsNullOrEmpty(chestID) || amount <= 0) return false;
        var items = GetChestItems(chestID);
        if (!items.TryGetValue(item, out int current) || current < amount) return false;

        int remaining = current - amount;
        if (remaining <= 0) items.Remove(item);
        else items[item] = remaining;
        return true;
    }

    public static void ExportToSave(SaveData data)
    {
        data.chests = new List<SaveChestEntry>();
        foreach (var kvp in chestInventories)
        {
            SaveChestEntry entry = new SaveChestEntry { chestID = kvp.Key };
            foreach (var itemPair in kvp.Value)
            {
                if (itemPair.Value > 0)
                    entry.items.Add(new SaveItemEntry { item = itemPair.Key.ToString(), count = itemPair.Value });
            }
            data.chests.Add(entry);
        }
    }

    public static void ImportFromSave(SaveData data)
    {
        ResetAll();
        if (data.chests == null) return;

        foreach (SaveChestEntry entry in data.chests)
        {
            if (entry == null || string.IsNullOrEmpty(entry.chestID)) continue;
            var dict = new Dictionary<ItemType, int>();
            if (entry.items != null)
            {
                foreach (SaveItemEntry itemEntry in entry.items)
                {
                    if (itemEntry != null && itemEntry.count > 0 &&
                        Enum.TryParse<ItemType>(itemEntry.item, out ItemType parsed))
                    {
                        dict[parsed] = itemEntry.count;
                    }
                }
            }
            chestInventories[entry.chestID] = dict;
        }
    }
}
using System;
using System.Collections.Generic;

/// <summary>
/// Parte do PlayerInventory que exporta/importa o estado para o save.
/// Para funcionar, a classe PlayerInventory precisa ser "partial":
///     public partial class PlayerInventory : MonoBehaviour
/// </summary>
public partial class PlayerInventory
{
    public void ExportToSave(SaveData data)
    {
        data.items = new List<SaveItemEntry>();
        foreach (KeyValuePair<ItemType, int> pair in itemCounts)
            data.items.Add(new SaveItemEntry { item = pair.Key.ToString(), count = pair.Value });

        data.keyIDs = new List<int>(keyIDs);

        data.equipped = new List<SaveEquippedEntry>();
        for (int i = 0; i < EquipmentSlotCount; i++)
        {
            SaveEquippedEntry entry = new SaveEquippedEntry();
            if (equippedItems[i].HasValue)
            {
                entry.item = equippedItems[i].Value.ToString();
                entry.count = equippedQuantities[i];
                entry.keyIDs = new List<int>(equippedKeyIDs[i]);
            }
            data.equipped.Add(entry);
        }
    }

    public void ImportFromSave(SaveData data)
    {
        ResetAll();

        if (data.items != null)
        {
            foreach (SaveItemEntry entry in data.items)
            {
                if (entry == null || entry.count <= 0) continue;
                if (Enum.TryParse<ItemType>(entry.item, out ItemType parsedItem))
                    itemCounts[parsedItem] = entry.count;
            }
        }

        if (data.keyIDs != null)
            foreach (int id in data.keyIDs) keyIDs.Add(id);

        if (data.equipped != null)
        {
            for (int i = 0; i < EquipmentSlotCount && i < data.equipped.Count; i++)
            {
                SaveEquippedEntry entry = data.equipped[i];
                if (entry == null || string.IsNullOrEmpty(entry.item) || entry.count <= 0) continue;
                if (!Enum.TryParse<ItemType>(entry.item, out ItemType parsedEquipped)) continue;

                equippedItems[i] = parsedEquipped;
                equippedQuantities[i] = entry.count;
                if (entry.keyIDs != null) equippedKeyIDs[i].AddRange(entry.keyIDs);
            }
        }

        OnInventoryChanged?.Invoke();
    }
}

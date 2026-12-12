using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Controla o estado Cheio / Vazio de recipientes reutilizáveis
/// (AguaPotavel, GarrafaTermica, CilindroDeOxigenio) sem transformá-los em outro item.
/// </summary>
public static class RefillableContainers
{
    public enum StationType
    {
        Agua,
        Calor,
        Oxigenio
    }

    // Guarda quantas unidades VAZIAS o jogador tem de cada recipiente
    private static readonly Dictionary<ItemType, int> emptyCounts = new Dictionary<ItemType, int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnLoad() => emptyCounts.Clear();

    public static void ResetAll() => emptyCounts.Clear();

    public static bool IsRefillable(ItemType item)
    {
        return item == ItemType.AguaPotavel ||
               item == ItemType.GarrafaTermica ||
               item == ItemType.CilindroDeOxigenio;
    }

    public static StationType GetRequiredStation(ItemType item)
    {
        switch (item)
        {
            case ItemType.AguaPotavel: return StationType.Agua;
            case ItemType.GarrafaTermica: return StationType.Calor;
            default: return StationType.Oxigenio;
        }
    }

    public static int GetTotalOwned(PlayerInventory inv, ItemType item)
    {
        if (inv == null) return 0;
        int total = inv.GetItemCount(item);
        for (int i = 0; i < PlayerInventory.EquipmentSlotCount; i++)
        {
            if (inv.GetEquippedItem(i) == item)
                total += inv.GetEquippedQuantity(i);
        }
        return total;
    }

    public static int GetEmptyCount(PlayerInventory inv, ItemType item)
    {
        if (!IsRefillable(item)) return 0;
        int total = GetTotalOwned(inv, item);
        int empty = emptyCounts.TryGetValue(item, out int count) ? count : 0;
        if (empty > total)
        {
            empty = total;
            emptyCounts[item] = empty;
        }
        return Mathf.Max(0, empty);
    }

    public static int GetFullCount(PlayerInventory inv, ItemType item)
    {
        if (!IsRefillable(item)) return 0;
        return Mathf.Max(0, GetTotalOwned(inv, item) - GetEmptyCount(inv, item));
    }

    public static bool HasFullCharge(PlayerInventory inv, ItemType item)
    {
        return GetFullCount(inv, item) > 0;
    }

    public static bool HasEmptyContainer(PlayerInventory inv, ItemType item)
    {
        return GetEmptyCount(inv, item) > 0;
    }

    /// <summary>
    /// Consome 1 carga (transforma 1 unidade cheia em vazia, mantendo o item no inventário).
    /// </summary>
    public static bool TryConsumeCharge(PlayerInventory inv, ItemType item)
    {
        if (!IsRefillable(item) || !HasFullCharge(inv, item))
            return false;

        int empty = GetEmptyCount(inv, item);
        emptyCounts[item] = empty + 1;
        return true;
    }

    /// <summary>
    /// Enche 1 unidade vazia de volta para cheia.
    /// </summary>
    public static bool TryRefillOne(PlayerInventory inv, ItemType item)
    {
        if (!IsRefillable(item)) return false;

        int empty = GetEmptyCount(inv, item);
        if (empty <= 0) return false;

        emptyCounts[item] = empty - 1;
        return true;
    }

    /// <summary>
    /// Retorna sufixo de status para exibir na UI (ex: " (Cheio)", " (Vazio)", " (1/2 Cheios)").
    /// </summary>
    public static string GetStatusLabel(PlayerInventory inv, ItemType item)
    {
        if (!IsRefillable(item) || inv == null) return string.Empty;

        int total = GetTotalOwned(inv, item);
        if (total <= 0) return string.Empty;

        int full = GetFullCount(inv, item);
        if (total == 1)
            return full > 0 ? " (Cheio)" : " (Vazio)";

        return $" ({full}/{total} Cheios)";
    }
}
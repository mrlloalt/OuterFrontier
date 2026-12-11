using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ItemDatabase", menuName = "OuterFrontier/Item Database")]
public class ItemDatabase : ScriptableObject
{
    [Serializable]
    public class ItemDefinition
    {
        public ItemType itemType;
        public string displayName;
        public Sprite icon;
        public GameObject worldDropPrefab;
        public GameObject heldHandPrefab;
        [TextArea(2, 4)] public string description;
    }

    public List<ItemDefinition> items = new List<ItemDefinition>();

    private static ItemDatabase instance;
    private Dictionary<ItemType, ItemDefinition> lookup;

    public static ItemDatabase Instance
    {
        get
        {
            if (instance == null)
            {
                instance = Resources.Load<ItemDatabase>("ItemDatabase");
                if (instance != null) instance.BuildLookup();
            }
            return instance;
        }
    }

    private void OnEnable()
    {
        BuildLookup();
    }

    public void BuildLookup()
    {
        lookup = new Dictionary<ItemType, ItemDefinition>();
        foreach (var def in items)
        {
            if (def != null && !lookup.ContainsKey(def.itemType))
                lookup[def.itemType] = def;
        }
    }

    public static ItemDefinition Get(ItemType type)
    {
        if (Instance == null) return null;
        if (Instance.lookup == null) Instance.BuildLookup();
        Instance.lookup.TryGetValue(type, out var def);
        return def;
    }

    [ContextMenu("Preencher Todos os ItemTypes Automaticamente")]
    public void PopulateAllEnumEntries()
    {
        var existing = new HashSet<ItemType>();
        foreach (var def in items) existing.Add(def.itemType);

        foreach (ItemType type in Enum.GetValues(typeof(ItemType)))
        {
            if (!existing.Contains(type))
            {
                items.Add(new ItemDefinition
                {
                    itemType = type,
                    displayName = System.Text.RegularExpressions.Regex.Replace(type.ToString(), "([a-z])([A-Z])", "$1 $2")
                });
            }
        }
        BuildLookup();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }
}
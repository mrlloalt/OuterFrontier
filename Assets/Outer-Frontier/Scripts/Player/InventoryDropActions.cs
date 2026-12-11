using System;
using System.Collections.Generic;
using UnityEngine;

public partial class PlayerInventory
{
    [Serializable]
    public sealed class ItemWorldPrefab
    {
        public ItemType item;
        public GameObject prefab;
    }

    [Header("Prefabs 3D para Drop no Chão")]
    public GameObject defaultDropPrefab;
    public float defaultDropScale = 85f;
    public List<ItemWorldPrefab> itemDropPrefabs = new List<ItemWorldPrefab>();

    [Header("Configurações do Drop")]
    [Tooltip("Raio de coleta em unidades do mundo.")]
    public float dropTriggerRadius = 150f;
    [Tooltip("Layers consideradas como chão.")]
    public LayerMask dropGroundLayer;
    [Tooltip("Distância à frente do player onde o item aparece.")]
    public float dropForwardDistance = 100f;
    [Tooltip("Altura acima do ponto de drop de onde o raio começa.")]
    public float dropRayHeight = 300f;

    [Header("Salto do Item Dropado")]
    public float dropJumpHeight = 60f;
    public float dropJumpDuration = 0.4f;
    [Tooltip("Tempo após cair até poder coletar de novo.")]
    public float dropPickupDelay = 0.5f;

    [Header("Flutuação do Item Dropado")]
    [Tooltip("Altura média acima do chão.")]
    public float dropFloatHeight = 25f;
    [Tooltip("Quanto sobe e desce.")]
    public float dropFloatAmplitude = 10f;
    public float dropFloatSpeed = 2.5f;
    [Tooltip("Graus por segundo.")]
    public float dropSpinSpeed = 60f;

    public bool DropItemFromBackpack(ItemType item, int amount = 1)
    {
        if (item == ItemType.Key || amount <= 0) return false;
        if (!TryConsumeItems(new Dictionary<ItemType, int> { { item, amount } }))
            return false;

        SpawnDroppedItem(item, amount);
        return true;
    }

    public bool DropItemFromEquipment(int slotIndex, int amount = 1)
    {
        if (slotIndex < 0 || slotIndex >= EquipmentSlotCount || amount <= 0) return false;
        ItemType? item = equippedItems[slotIndex];
        if (!item.HasValue || item.Value == ItemType.Key) return false;

        int toDrop = Mathf.Min(amount, equippedQuantities[slotIndex]);
        equippedQuantities[slotIndex] -= toDrop;
        if (equippedQuantities[slotIndex] <= 0)
        {
            equippedItems[slotIndex] = null;
            equippedQuantities[slotIndex] = 0;
        }

        OnInventoryChanged?.Invoke();
        SpawnDroppedItem(item.Value, toDrop);
        return true;
    }

    private void SpawnDroppedItem(ItemType item, int amount)
    {
        var def = ItemDatabase.Get(item);
        GameObject prefabToSpawn = (def != null && def.worldDropPrefab != null) ? def.worldDropPrefab : defaultDropPrefab;

        if (prefabToSpawn == defaultDropPrefab)
        {
            foreach (var entry in itemDropPrefabs)
            {
                if (entry != null && entry.item == item && entry.prefab != null)
                {
                    prefabToSpawn = entry.prefab;
                    break;
                }
            }
        }

        // Procura o chão à frente do player
        Vector3 dropPos = transform.position + transform.forward * dropForwardDistance;
        Vector3 origem = dropPos + Vector3.up * dropRayHeight;

        if (Physics.Raycast(origem, Vector3.down, out RaycastHit hit, dropRayHeight * 10f,
                            dropGroundLayer, QueryTriggerInteraction.Ignore))
        {
            dropPos = hit.point;
        }
        else
        {
            dropPos = transform.position;
            Debug.LogWarning("Drop: chão não encontrado. Confira a layer Ground.");
        }

        GameObject droppedObj;
        if (prefabToSpawn != null)
        {
            droppedObj = Instantiate(prefabToSpawn, dropPos, prefabToSpawn.transform.rotation);
        }
        else
        {
            droppedObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            droppedObj.transform.position = dropPos;
            droppedObj.transform.localScale = Vector3.one * defaultDropScale;
        }

        foreach (Light l in droppedObj.GetComponentsInChildren<Light>(true)) l.enabled = true;
        foreach (Renderer r in droppedObj.GetComponentsInChildren<Renderer>(true)) r.enabled = true;

        // Apoia a base do modelo no chão
        Renderer[] renderers = droppedObj.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
            droppedObj.transform.position += Vector3.up * (dropPos.y - bounds.min.y);
        }

        // Item parado no chão
        Rigidbody rb = droppedObj.GetComponent<Rigidbody>();
        if (rb == null) rb = droppedObj.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;

        // Um único trigger de coleta, com tamanho independente da escala
        foreach (Collider c in droppedObj.GetComponentsInChildren<Collider>(true))
            c.enabled = false;

        Vector3 s = droppedObj.transform.lossyScale;
        float escala = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z), 0.0001f);

        SphereCollider trigger = droppedObj.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = dropTriggerRadius / escala;

        CollectableItem collectable = droppedObj.GetComponent<CollectableItem>();
        if (collectable == null) collectable = droppedObj.AddComponent<CollectableItem>();

        collectable.itemType = item;
        collectable.quantity = amount;
        collectable.effectType = CollectableItem.ItemEffectType.Nenhum;
        collectable.isDropped = true;

        // Salta do corpo do player até o chão
        Collider playerCol = GetComponentInChildren<Collider>();
        Vector3 start = playerCol != null ? playerCol.bounds.center : transform.position;

        DroppedItemToss toss = droppedObj.AddComponent<DroppedItemToss>();
        toss.SetFloating(dropFloatHeight, dropFloatAmplitude, dropFloatSpeed, dropSpinSpeed);
        toss.Launch(start, dropJumpHeight, dropJumpDuration, dropPickupDelay, trigger);
    }

    public int EquipFromBackpackToFirstFreeSlot(ItemType item)
    {
        for (int i = 0; i < EquipmentSlotCount; i++)
        {
            if (equippedItems[i] == item && equippedQuantities[i] < GetEquipmentStackLimit(item))
            {
                if (TrySetEquippedItem(i, item)) return i;
            }
        }
        for (int i = 0; i < EquipmentSlotCount; i++)
        {
            if (!equippedItems[i].HasValue)
            {
                if (TrySetEquippedItem(i, item)) return i;
            }
        }
        return -1;
    }
}
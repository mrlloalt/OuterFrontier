using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Collider))]
public class CollectableItem : MonoBehaviour, IInteractable
{
    public enum ItemEffectType { Nenhum, CurarSanidade, RestaurarCalor, RestaurarOxigenio, RestaurarFome }

    [Header("Dados do Item")]
    public ItemType itemType;
    public int quantity = 1;

    [Header("Efeito ao Coletar")]
    public ItemEffectType effectType = ItemEffectType.Nenhum;
    public float effectAmount = 50f;

    [Header("Respawn (Cronômetro)")]
    public bool respawns = true;
    public float respawnTime = 300f;

    // Marcado pelo script de drop: item dropado some de vez ao ser coletado
    [HideInInspector] public bool isDropped;

    private PlayerInventory currentInventory;
    private string worldId;

    private Collider itemCollider;
    private Renderer[] itemRenderers;
    private Light[] itemLights;

    void Awake()
    {
        itemCollider = GetComponent<Collider>();
        itemRenderers = GetComponentsInChildren<Renderer>();
        itemLights = GetComponentsInChildren<Light>();

        if (itemCollider != null) itemCollider.isTrigger = true;

        foreach (Renderer r in itemRenderers) r.enabled = true;
        foreach (Light l in itemLights) l.enabled = true;

        if (!respawns)
        {
            worldId = SaveManager.WorldId(gameObject);
            if (SaveManager.IsCollected(worldId))
                Destroy(gameObject);
        }
    }

    public Transform GetInteractionTransform() => transform;

    public string GetInteractionName()
    {
        var def = ItemDatabase.Get(itemType);
        if (def != null && !string.IsNullOrWhiteSpace(def.displayName))
            return "Pegar " + def.displayName;

        return "Pegar " + itemType.ToString();
    }

    public float GetCooldownProgress() => 1f;

    public void Interact()
    {
        Collect();
    }

    private void Collect()
    {
        if (currentInventory == null) return;

        currentInventory.AddItem(itemType, 0, quantity);
        ApplyEffect();

        if (InteractionUI.Instance != null)
            InteractionUI.Instance.RemoveNearby(this);

        if (isDropped)
        {
            Destroy(gameObject);
            return;
        }

        if (respawns) StartCoroutine(RespawnRoutine());
        else
        {
            SaveManager.MarkCollected(worldId);
            Destroy(gameObject);
        }
    }

    IEnumerator RespawnRoutine()
    {
        if (itemCollider != null) itemCollider.enabled = false;
        foreach (Renderer r in itemRenderers) r.enabled = false;
        foreach (Light l in itemLights) l.enabled = false;

        yield return new WaitForSeconds(respawnTime);

        foreach (Renderer r in itemRenderers) r.enabled = true;
        foreach (Light l in itemLights) l.enabled = true;
        if (itemCollider != null) itemCollider.enabled = true;
    }

    private void ApplyEffect()
    {
        if (effectType == ItemEffectType.Nenhum) return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        switch (effectType)
        {
            case ItemEffectType.CurarSanidade: player.GetComponent<PlayerSanity>()?.RecoverSanity(effectAmount); break;
            case ItemEffectType.RestaurarCalor:
                var warmth = player.GetComponent<PlayerWarmth>();
                if (warmth != null) warmth.RestoreWarmth(effectAmount);
                break;
            case ItemEffectType.RestaurarOxigenio: player.GetComponent<PlayerOxygen>()?.RestoreOxygen(effectAmount); break;
            case ItemEffectType.RestaurarFome: player.GetComponent<PlayerHunger>()?.RestoreHunger(effectAmount); break;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            currentInventory = other.GetComponentInParent<PlayerInventory>();
            if (InteractionUI.Instance != null)
                InteractionUI.Instance.AddNearby(this);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            currentInventory = null;
            if (InteractionUI.Instance != null)
                InteractionUI.Instance.RemoveNearby(this);
        }
    }
}
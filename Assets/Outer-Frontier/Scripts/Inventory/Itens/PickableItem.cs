using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Anexado a qualquer GameObject 3D no cenário que o jogador possa pegar.
/// Implementa IInteractable para integração nativa com InteractionUI,
/// suporta itens únicos (salvos no SaveManager) e itens com respawn temporizado persistente entre cenas.
/// </summary>
[RequireComponent(typeof(Collider))]
public class PickableItem : MonoBehaviour, IInteractable
{
    public enum ItemEffectType { Nenhum, CurarSanidade, RestaurarCalor, RestaurarOxigenio, RestaurarFome }

    [Header("Identificação do Item")]
    [Tooltip("Define qual é a categoria/função deste item.")]
    public ItemType itemType;

    [Tooltip("Nome amigável opcional (caso não esteja no ItemDatabase).")]
    public string itemName = "Item";

    [Tooltip("ID único caso seja uma chave.")]
    public int itemID = 1;

    [Min(1)] public int quantity = 1;

    [Header("Efeito ao Coletar (Opcional)")]
    public ItemEffectType effectType = ItemEffectType.Nenhum;
    public float effectAmount = 50f;

    [Header("Respawn (Cronômetro)")]
    [Tooltip("Se marcado, o item volta a aparecer após o tempo definido em vez de ser destruído.")]
    public bool respawns = false;
    public float respawnTime = 300f;

    // Marcado pelo sistema de drop: item dropado pelo jogador some de vez ao ser coletado
    [HideInInspector] public bool isDropped;

    // Guarda o horário exato (Time.time) em que cada item poderá reaparecer
    private static readonly Dictionary<string, float> respawnTimers = new Dictionary<string, float>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRespawnTimers() => respawnTimers.Clear();

    public static void ResetAllRespawns() => respawnTimers.Clear();

    private PlayerInventory currentInventory;
    private string worldId;
    private string respawnUniqueId;

    private Collider itemCollider;
    private Renderer[] itemRenderers;
    private Light[] itemLights;
    private Coroutine activeRespawnCoroutine;

    void Awake()
    {
        itemCollider = GetComponent<Collider>();
        itemRenderers = GetComponentsInChildren<Renderer>(true);
        itemLights = GetComponentsInChildren<Light>(true);

        if (itemCollider != null) itemCollider.isTrigger = true;

        worldId = SaveManager.WorldId(gameObject);
        respawnUniqueId = BuildRespawnUniqueId();

        // Itens únicos (sem respawn) já coletados são destruídos
        if (!respawns && !isDropped)
        {
            if (SaveManager.IsCollected(worldId))
            {
                Destroy(gameObject);
                return;
            }
        }
    }

    void OnEnable()
    {
        CheckRespawnState();
    }

    private string BuildRespawnUniqueId()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        Vector3 pos = transform.position;
        return $"{sceneName}_{gameObject.name}_{itemType}_{Mathf.RoundToInt(pos.x * 10f)}_{Mathf.RoundToInt(pos.y * 10f)}_{Mathf.RoundToInt(pos.z * 10f)}";
    }

    private void CheckRespawnState()
    {
        if (!respawns || isDropped)
        {
            SetVisualState(true);
            return;
        }

        if (respawnTimers.TryGetValue(respawnUniqueId, out float readyTime))
        {
            float remaining = readyTime - Time.time;
            if (remaining > 0f)
            {
                if (activeRespawnCoroutine != null)
                    StopCoroutine(activeRespawnCoroutine);

                activeRespawnCoroutine = StartCoroutine(RespawnRoutine(remaining));
                return;
            }

            respawnTimers.Remove(respawnUniqueId);
        }

        SetVisualState(true);
    }

    public Transform GetInteractionTransform() => transform;

    public string GetInteractionName()
    {
        var def = ItemDatabase.Get(itemType);
        if (def != null && !string.IsNullOrWhiteSpace(def.displayName))
            return "Pegar " + def.displayName;

        if (!string.IsNullOrWhiteSpace(itemName) && itemName != "Item")
            return "Pegar " + itemName;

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

        currentInventory.AddItem(itemType, itemID, quantity);
        ApplyEffect();

        if (InteractionUI.Instance != null)
            InteractionUI.Instance.RemoveNearby(this);

        if (isDropped)
        {
            Destroy(gameObject);
            return;
        }

        if (respawns)
        {
            respawnTimers[respawnUniqueId] = Time.time + respawnTime;

            if (activeRespawnCoroutine != null)
                StopCoroutine(activeRespawnCoroutine);

            activeRespawnCoroutine = StartCoroutine(RespawnRoutine(respawnTime));
        }
        else
        {
            SaveManager.MarkCollected(worldId);
            Destroy(gameObject);
        }
    }

    private IEnumerator RespawnRoutine(float delay)
    {
        SetVisualState(false);

        yield return new WaitForSeconds(delay);

        respawnTimers.Remove(respawnUniqueId);
        activeRespawnCoroutine = null;
        SetVisualState(true);
    }

    private void SetVisualState(bool visible)
    {
        if (itemCollider != null) itemCollider.enabled = visible;
        if (itemRenderers != null)
        {
            foreach (Renderer r in itemRenderers)
                if (r != null) r.enabled = visible;
        }
        if (itemLights != null)
        {
            foreach (Light l in itemLights)
                if (l != null) l.enabled = visible;
        }
    }

    private void ApplyEffect()
    {
        if (effectType == ItemEffectType.Nenhum) return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        switch (effectType)
        {
            case ItemEffectType.CurarSanidade:
                player.GetComponentInParent<PlayerSanity>()?.RecoverSanity(effectAmount);
                break;
            case ItemEffectType.RestaurarCalor:
                player.GetComponentInParent<PlayerWarmth>()?.RestoreWarmth(effectAmount);
                break;
            case ItemEffectType.RestaurarOxigenio:
                player.GetComponentInParent<PlayerOxygen>()?.RestoreOxygen(effectAmount);
                break;
            case ItemEffectType.RestaurarFome:
                player.GetComponentInParent<PlayerHunger>()?.RestoreHunger(effectAmount);
                break;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        currentInventory = other.GetComponentInParent<PlayerInventory>();
        if (InteractionUI.Instance != null)
            InteractionUI.Instance.AddNearby(this);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        currentInventory = null;
        if (InteractionUI.Instance != null)
            InteractionUI.Instance.RemoveNearby(this);
    }

    private void OnDestroy()
    {
        if (InteractionUI.Instance != null)
            InteractionUI.Instance.RemoveNearby(this);
    }
}
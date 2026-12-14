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

    private PlayerInventory currentInventory;
    private string worldId;

    private Collider itemCollider;
    private Renderer[] itemRenderers;
    private Light[] itemLights;
    private Coroutine activeRespawnCoroutine;

    // Verdadeiro so quando o item esta "no mundo" (visivel e pegavel)
    private bool available = true;

    public static void ResetAllRespawns() => ItemRespawnTimers.Clear();

    void Awake()
    {
        itemCollider = GetComponent<Collider>();
        itemRenderers = GetComponentsInChildren<Renderer>(true);
        itemLights = GetComponentsInChildren<Light>(true);

        if (itemCollider != null) itemCollider.isTrigger = true;

        worldId = SaveManager.WorldId(gameObject);

        // Itens unicos (sem respawn) ja coletados sao destruidos
        if (!respawns && !isDropped && SaveManager.IsCollected(worldId))
        {
            SetAvailable(false);
            Destroy(gameObject);
        }
    }

    void OnEnable()
    {
        if (!respawns && !isDropped && SaveManager.IsCollected(SaveManager.WorldId(gameObject))) return;
        CheckRespawnState();
    }

    void OnDisable()
    {
        activeRespawnCoroutine = null;
    }

    private void CheckRespawnState()
    {
        if (!respawns || isDropped)
        {
            SetAvailable(true);
            return;
        }

        // O cooldown e medido em tempo de gameplay (SaveManager.PlayTime): continua correndo em outras cenas
        // e nao conta no menu/pause/game over. Se ainda esta esperando, o item nasce escondido e sem prompt.
        if (ItemRespawnTimers.IsWaiting(worldId, respawnTime))
        {
            SetAvailable(false);
            if (activeRespawnCoroutine != null) StopCoroutine(activeRespawnCoroutine);
            activeRespawnCoroutine = StartCoroutine(RespawnRoutine());
            return;
        }

        SetAvailable(true);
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
        // Item escondido (em cooldown) nunca pode ser pego, mesmo que o prompt tenha sobrado na tela
        if (!available) return;
        Collect();
    }

    private void Collect()
    {
        if (currentInventory == null) return;

        // Marca como indisponivel ANTES de qualquer coisa, para nao pegar duas vezes
        SetAvailable(false);

        currentInventory.AddItem(itemType, itemID, quantity);
        if (!isDropped) QuestManager.ReportCollection(itemType, Mathf.Max(1, quantity));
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
            ItemRespawnTimers.Start(worldId, respawnTime);

            if (activeRespawnCoroutine != null)
                StopCoroutine(activeRespawnCoroutine);

            activeRespawnCoroutine = StartCoroutine(RespawnRoutine());
        }
        else
        {
            SaveManager.MarkCollected(worldId);
            Destroy(gameObject);
        }
    }

    private IEnumerator RespawnRoutine()
    {
        while (ItemRespawnTimers.IsWaiting(worldId, respawnTime))
            yield return new WaitForSeconds(0.5f);

        activeRespawnCoroutine = null;
        SetAvailable(true);
    }

    private void SetAvailable(bool value)
    {
        available = value;

        if (itemCollider != null) itemCollider.enabled = value;
        if (itemRenderers != null)
        {
            foreach (Renderer r in itemRenderers)
                if (r != null) r.enabled = value;
        }
        if (itemLights != null)
        {
            foreach (Light l in itemLights)
                if (l != null) l.enabled = value;
        }

        if (!value)
        {
            // Some o prompt na hora, ja que desligar o collider nem sempre dispara OnTriggerExit
            currentInventory = null;
            if (InteractionUI.Instance != null)
                InteractionUI.Instance.RemoveNearby(this);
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
        if (!available || !other.CompareTag("Player")) return;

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


/// <summary>
/// Guarda, por item do cenario, em que momento de gameplay ele volta.
/// Usa SaveManager.PlayTime como relogio (so avanca jogando, fora do menu/pause/game over).
/// Persistido no save (SaveData.itemRespawns).
/// </summary>
public static class ItemRespawnTimers
{
    private static readonly Dictionary<string, float> respawnAt = new Dictionary<string, float>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { respawnAt.Clear(); }

    public static void Clear() { respawnAt.Clear(); }

    public static List<string> Export()
    {
        List<string> list = new List<string>();
        float now = SaveManager.PlayTime;
        foreach (KeyValuePair<string, float> kv in respawnAt)
            if (kv.Value > now)
                list.Add(kv.Key + "#" + kv.Value.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
        return list;
    }

    public static void Import(List<string> saved)
    {
        respawnAt.Clear();
        if (saved == null) return;
        foreach (string entry in saved)
        {
            int cut = entry.LastIndexOf('#');
            if (cut <= 0) continue;
            if (float.TryParse(entry.Substring(cut + 1), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float at))
                respawnAt[entry.Substring(0, cut)] = at;
        }
    }

    public static void Start(string id, float seconds)
    {
        if (string.IsNullOrEmpty(id)) return;
        respawnAt[id] = SaveManager.PlayTime + Mathf.Max(0f, seconds);
    }

    public static bool IsWaiting(string id, float maxSeconds)
    {
        if (string.IsNullOrEmpty(id)) return false;
        if (!respawnAt.TryGetValue(id, out float at)) return false;

        float now = SaveManager.PlayTime;
        // Jogo novo / save carregado com PlayTime menor: o registro antigo nao vale mais
        if (at - now > maxSeconds + 1f) { respawnAt.Remove(id); return false; }
        if (now >= at) { respawnAt.Remove(id); return false; }
        return true;
    }
}
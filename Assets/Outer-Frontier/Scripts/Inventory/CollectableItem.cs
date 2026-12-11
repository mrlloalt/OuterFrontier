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
        else if (!isDropped)
        {
            worldId = SaveManager.WorldId(gameObject);
        }
    }

    void Start()
    {
        // Voltou pra cena e o item ainda estava em cooldown: continua escondido ate acabar o tempo
        if (respawns && !isDropped && worldId != null && ItemRespawnTimers.IsWaiting(worldId, respawnTime))
            StartCoroutine(RespawnRoutine());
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
        // Item que o jogador dropou e pegou de volta nao conta para quests
        if (!isDropped) QuestManager.ReportCollection(itemType, Mathf.Max(1, quantity));

        if (InteractionUI.Instance != null)
            InteractionUI.Instance.RemoveNearby(this);

        if (isDropped)
        {
            Destroy(gameObject);
            return;
        }

        if (respawns)
        {
            if (worldId == null) worldId = SaveManager.WorldId(gameObject);
            ItemRespawnTimers.Start(worldId, respawnTime);
            StartCoroutine(RespawnRoutine());
        }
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

        // O relogio e o tempo de gameplay (SaveManager.PlayTime): nao conta no menu, pause ou game over,
        // e continua contando enquanto o jogador esta em outra cena.
        while (ItemRespawnTimers.IsWaiting(worldId, respawnTime))
            yield return new WaitForSeconds(0.5f);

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

/// <summary>
/// Guarda, por item do cenario, em que momento de gameplay ele volta.
/// Usa SaveManager.PlayTime como relogio (so avanca jogando, fora do menu/pause/game over).
/// </summary>
public static class ItemRespawnTimers
{
    static readonly System.Collections.Generic.Dictionary<string, float> respawnAt =
        new System.Collections.Generic.Dictionary<string, float>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { respawnAt.Clear(); }

    public static void Clear() { respawnAt.Clear(); }

    public static System.Collections.Generic.List<string> Export()
    {
        var list = new System.Collections.Generic.List<string>();
        float now = SaveManager.PlayTime;
        foreach (var kv in respawnAt)
            if (kv.Value > now)
                list.Add(kv.Key + "#" + kv.Value.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
        return list;
    }

    public static void Import(System.Collections.Generic.List<string> saved)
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

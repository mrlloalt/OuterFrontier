using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Resumo de um slot, para mostrar nos menus.</summary>
public class SaveSlotSummary
{
    public bool exists;
    public string location = "";
    public string info = "";
}

/// <summary>
/// Sistema de save: 3 slots em JSON (Application.persistentDataPath/saves/slot_N.json).
/// Slots sao numerados a partir de 0 no codigo (0, 1, 2) e de 1 para o jogador.
///
///   SaveManager.Save(slot, out msg)     grava o estado atual do jogo
///   SaveManager.BeginLoad(slot)         carrega a cena do save; o resto e aplicado sozinho
///   SaveManager.GetSummary(slot)        texto do slot para os menus
///   SaveManager.GetMostRecentSlot()     slot mais recente (-1 se nao ha saves)
///
/// Nao precisa de objeto na cena: um objeto invisivel e criado sozinho.
/// </summary>
public static class SaveManager
{
    public const int SlotCount = 3;
    public const int Version = 1;
    public const string MenuSceneName = "MainMenu";

    /// <summary>Nome mostrado no slot para cada cena. Edite aqui.</summary>
    public static readonly Dictionary<string, string> LocationNames = new Dictionary<string, string>
    {
        { "SampleScene", "Floresta" },
        { "InHouse", "Cabana" }
    };

    public static event Action<int> OnSlotSaved;

    public static float PlayTime { get; private set; }
    internal static bool HasPending => pending != null;

    /// <summary>true se ha um jogo em andamento guardado na memoria (botao Continuar do menu).</summary>
    public static bool HasSession => session != null || restartScene != null;

    static readonly HashSet<string> collected = new HashSet<string>();
    static SaveData pending;
    static SaveData session;   // jogo em andamento, guardado ao voltar pro menu sem salvar (so na memoria)
    static string restartScene; // voltou pelo Game Over: Continuar recomeca da ultima checkpoint nessa cena
    static GameObject runnerObject;

    // =========================================================
    // Inicializacao
    // =========================================================

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        PlayTime = 0f;
        collected.Clear();
        pending = null;
        session = null;
        restartScene = null;
        runnerObject = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        EnsureRunner();
    }

    static void EnsureRunner()
    {
        if (runnerObject != null) return;
        runnerObject = new GameObject("[SaveManager]");
        UnityEngine.Object.DontDestroyOnLoad(runnerObject);
        runnerObject.AddComponent<SaveRunner>();
    }

    internal static void AddPlayTime(float seconds)
    {
        PlayTime += seconds;
    }

    // =========================================================
    // Itens do cenario ja coletados
    // =========================================================

    /// <summary>Identificador estavel de um objeto do cenario (cena + nome + posicao).</summary>
    public static string WorldId(GameObject go)
    {
        Vector3 p = go.transform.position;
        CultureInfo c = CultureInfo.InvariantCulture;
        return go.scene.name + "|" + go.name + "|" +
               p.x.ToString("F2", c) + "," + p.y.ToString("F2", c) + "," + p.z.ToString("F2", c);
    }

    public static bool IsCollected(string id) { return collected.Contains(id); }
    public static void MarkCollected(string id) { collected.Add(id); }

    /// <summary>Limpa so os itens coletados (use quando a cena reinicia do zero, ex: apos o Game Over).</summary>
    public static void ClearCollectedItems() { collected.Clear(); }

    /// <summary>Comeca um jogo novo: limpa itens coletados e zera o tempo de jogo.</summary>
    public static void ResetWorldState()
    {
        session = null;
        restartScene = null;
        collected.Clear();
        ItemRespawnTimers.Clear();
        PlayTime = 0f;
        QuestManager.ResetProgress();
        AdultStatusManager.ResetForNewGame();
    }

    // =========================================================
    // Arquivos
    // =========================================================

    static string Folder { get { return Path.Combine(Application.persistentDataPath, "saves"); } }

    public static string PathFor(int slot) { return Path.Combine(Folder, "slot_" + (slot + 1) + ".json"); }

    static SaveData ReadData(int slot)
    {
        if (slot < 0 || slot >= SlotCount) return null;
        string path = PathFor(slot);
        if (!File.Exists(path)) return null;

        try
        {
            SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            if (data == null || string.IsNullOrEmpty(data.sceneName)) return null;
            return data;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SAVE] Nao foi possivel ler o slot " + (slot + 1) + ": " + e.Message);
            return null;
        }
    }

    public static bool HasSave(int slot) { return ReadData(slot) != null; }

    public static int GetMostRecentSlot()
    {
        int best = -1;
        long bestTicks = long.MinValue;
        for (int i = 0; i < SlotCount; i++)
        {
            SaveData d = ReadData(i);
            if (d != null && d.savedAtTicks > bestTicks)
            {
                best = i;
                bestTicks = d.savedAtTicks;
            }
        }
        return best;
    }

    public static bool HasAnySave { get { return GetMostRecentSlot() >= 0; } }

    public static void Delete(int slot)
    {
        SaveThumbnail.Delete(slot);
        try { if (File.Exists(PathFor(slot))) File.Delete(PathFor(slot)); }
        catch (Exception e) { Debug.LogWarning("[SAVE] Erro ao apagar o slot: " + e.Message); }
    }

    public static SaveSlotSummary GetSummary(int slot)
    {
        SaveSlotSummary summary = new SaveSlotSummary();
        SaveData d = ReadData(slot);
        if (d == null) return summary;

        summary.exists = true;
        summary.location = string.IsNullOrEmpty(d.locationName) ? d.sceneName : d.locationName;

        string date = "";
        try { date = new DateTime(d.savedAtTicks).ToString("dd/MM/yyyy  HH:mm"); }
        catch { date = ""; }

        summary.info = "Tempo de jogo " + FormatTime(d.playTimeSeconds) + (date != "" ? "   •   " + date : "");
        return summary;
    }

    public static string FormatTime(float seconds)
    {
        int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return (total / 3600).ToString("00") + ":" + ((total / 60) % 60).ToString("00") + ":" + (total % 60).ToString("00");
    }

    // =========================================================
    // Salvar
    // =========================================================

    /// <summary>
    /// Guarda o jogo atual NA MEMORIA (nao grava arquivo). Chamado ao voltar para o menu pelo pause:
    /// o botao Continuar do menu retoma esse jogo. Some quando o jogo fecha, num New Game ou ao carregar um slot.
    /// </summary>
    public static bool CaptureSession()
    {
        string message;
        SaveData d = BuildData(false, out message);
        if (d == null) return false;
        session = d;
        restartScene = null;
        return true;
    }

    /// <summary>
    /// Voltou ao menu pela tela de Game Over: o jogador morreu, entao nao ha estado para guardar.
    /// O Continuar passa a fazer o mesmo que o "reiniciar" do Game Over (recomeca na ultima checkpoint).
    /// </summary>
    public static void CaptureRestart()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (scene == MenuSceneName) return;
        session = null;
        restartScene = scene;
        Debug.Log("[SAVE] Continuar disponivel: reinicio em '" + scene + "'");
    }

    public static bool Save(int slot, out string message)
    {
        message = "";
        if (slot < 0 || slot >= SlotCount) { message = "Slot inválido"; return false; }

        SaveData d = BuildData(true, out message);
        if (d == null) return false;
        return WriteSlot(slot, d, out message);
    }

    // strict = true (save de verdade): recusa se o jogador estiver escondido. Sessao (strict = false) aceita.
    static SaveData BuildData(bool strict, out string message)
    {
        message = "";

        Scene scene = SceneManager.GetActiveScene();
        if (scene.name == MenuSceneName) { message = "Só dá para salvar durante o jogo"; return null; }
        if (GameOverManager.IsGameOver) { message = "Não é possível salvar agora"; return null; }
        if (strict && HidingSpot.PlayerIsHiding) { message = "Saia do esconderijo para salvar"; return null; }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) { message = "Player não encontrado"; return null; }

        SaveData d = new SaveData();
        d.version = Version;
        d.sceneName = scene.name;
        d.locationName = LocationNames.TryGetValue(scene.name, out string location) ? location : scene.name;
        d.playTimeSeconds = PlayTime;
        d.savedAtTicks = DateTime.Now.Ticks;

        d.playerPosition = player.transform.position;
        d.playerYaw = player.transform.eulerAngles.y;

        PlayerOxygen oxygen = Get<PlayerOxygen>(player);
        if (oxygen != null) d.oxygen = oxygen.currentOxygen;

        PlayerWarmth warmth = Get<PlayerWarmth>(player);
        if (warmth != null) { d.warmth = warmth.currentWarmth; d.hasJacket = warmth.hasJacket; }

        PlayerSanity sanity = Get<PlayerSanity>(player);
        if (sanity != null) d.sanity = sanity.currentSanity;

        PlayerHunger hunger = Get<PlayerHunger>(player);
        if (hunger != null) d.hunger = hunger.currentHunger;

        PlayerMovement movement = Get<PlayerMovement>(player);
        if (movement != null) d.stamina = movement.currentStamina;

        Flashlight flashlight = Get<Flashlight>(player);
        if (flashlight != null) { d.flashlightBattery = flashlight.currentBattery; d.flashlightUpgrade = flashlight.hasUpgrade; }

        PlayerInventory inventory = Get<PlayerInventory>(player);
        if (inventory != null) inventory.ExportToSave(d);
        /// Novo inv
        ChestStorageManager.ExportToSave(d);

        CheckpointManager checkpoints = CheckpointManager.Instance;
        if (checkpoints != null && checkpoints.HasCheckpoint())
        {
            d.hasCheckpoint = true;
            d.checkpointPosition = checkpoints.GetCheckpoint();
            d.checkpointScene = checkpoints.GetCheckpointScene();
        }

        d.collectedItems = new List<string>(collected);
        d.itemRespawns = ItemRespawnTimers.Export();
        QuestManager.ExportToSave(d);
        AdultStatusManager.ExportToSave(d);
        return d;
    }

    static bool WriteSlot(int slot, SaveData d, out string message)
    {
        message = "";
        try
        {
            Directory.CreateDirectory(Folder);
            string path = PathFor(slot);
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(d, true));
            if (File.Exists(path)) File.Delete(path);
            File.Move(temp, path);
        }
        catch (Exception e)
        {
            Debug.LogError("[SAVE] Erro ao gravar o slot " + (slot + 1) + ": " + e.Message);
            message = "Erro ao gravar o arquivo";
            return false;
        }

        Debug.Log("[SAVE] Slot " + (slot + 1) + " salvo (" + d.sceneName + ").");
        if (OnSlotSaved != null) OnSlotSaved.Invoke(slot);
        message = "Salvo!";
        return true;
    }

    static T Get<T>(GameObject player) where T : Component
    {
        T c = player.GetComponentInParent<T>();
        if (c == null) c = player.GetComponentInChildren<T>();
        if (c == null) c = UnityEngine.Object.FindFirstObjectByType<T>();
        return c;
    }

    // =========================================================
    // Carregar
    // =========================================================

    /// <summary>
    /// Prepara o save e carrega a cena dele. Quando a cena abrir, o estado e aplicado sozinho.
    /// O fade (se houver) e feito por quem chama. Retorna false se o slot nao puder ser carregado.
    /// </summary>
    public static bool BeginLoad(int slot)
    {
        SaveData d = ReadData(slot);
        if (d == null) return false;
        return BeginLoadData(d, "slot " + (slot + 1));
    }

    /// <summary>Retoma o jogo guardado na memoria (botao Continuar). Retorna false se nao ha jogo em andamento.</summary>
    public static bool BeginLoadSession()
    {
        if (session != null) return BeginLoadData(session, "jogo em andamento");

        if (restartScene != null)
        {
            string scene = restartScene;
            if (!Application.CanStreamedLevelBeLoaded(scene)) return false;
            restartScene = null;

            // Mesmo que o RestartGame() do GameOverManager: recomeca a cena (a checkpoint continua valendo)
            collected.Clear();
            Time.timeScale = 1f;
            HidingSpot.ResetHidingState();
            PlayerInventory.ResetAll();
            /// Novo inv
            ChestStorageManager.ResetAll();
            /// ================
            PlayerHunger.ResetSavedHunger();
            AdultStatusManager.ResetForNewGame();
            SceneManager.LoadScene(scene);
            return true;
        }

        return false;
    }

    static bool BeginLoadData(SaveData d, string label)
    {
        if (!Application.CanStreamedLevelBeLoaded(d.sceneName))
        {
            Debug.LogError("[SAVE] A cena '" + d.sceneName + "' (" + label + ") nao esta nas Build Settings.");
            return false;
        }

        EnsureRunner();

        session = null;   // entrando no jogo: o "jogo em andamento" passa a ser este
        restartScene = null;
        pending = d;
        PlayTime = d.playTimeSeconds;
        collected.Clear();
        if (d.collectedItems != null)
            foreach (string id in d.collectedItems) collected.Add(id);
        ItemRespawnTimers.Import(d.itemRespawns);

        // Zera os estados estaticos da sessao anterior
        Time.timeScale = 1f;
        HidingSpot.ResetHidingState();
        PlayerInventory.ResetAll();
        PlayerHunger.ResetSavedHunger();

        // Antes de carregar a cena, para nao contar a chegada na sessao anterior
        QuestManager.ImportFromSave(d);
        AdultStatusManager.ImportFromSave(d);

        SceneManager.LoadScene(d.sceneName);
        return true;
    }

    internal static IEnumerator ApplyPending()
    {
        SaveData d = pending;
        pending = null;
        if (d == null) yield break;

        // Espera os Start() de todos os scripts rodarem (eles zeram a vida, bateria etc.)
        yield return null;
        yield return null;

        GameObject player = null;
        float waited = 0f;
        while (player == null && waited < 5f)
        {
            player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        if (player == null)
        {
            Debug.LogWarning("[SAVE] Player nao encontrado depois de carregar a cena; o save nao foi aplicado.");
            yield break;
        }

        ApplyToPlayer(player, d);
        Debug.Log("[SAVE] Save aplicado (" + d.sceneName + ").");
    }

    static void ApplyToPlayer(GameObject player, SaveData d)
    {
        // Posicao
        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = d.playerPosition;
        }
        player.transform.position = d.playerPosition;
        player.transform.rotation = Quaternion.Euler(0f, d.playerYaw, 0f);
        Physics.SyncTransforms();

        // Status
        PlayerOxygen oxygen = Get<PlayerOxygen>(player);
        if (oxygen != null && d.oxygen >= 0f) oxygen.currentOxygen = Mathf.Min(d.oxygen, oxygen.maxOxygen);

        PlayerWarmth warmth = Get<PlayerWarmth>(player);
        if (warmth != null)
        {
            warmth.hasJacket = d.hasJacket;
            if (d.warmth >= 0f) warmth.currentWarmth = Mathf.Min(d.warmth, warmth.maxWarmth);
        }

        PlayerSanity sanity = Get<PlayerSanity>(player);
        if (sanity != null && d.sanity >= 0f) sanity.currentSanity = Mathf.Min(d.sanity, sanity.maxSanity);

        PlayerHunger hunger = Get<PlayerHunger>(player);
        if (hunger != null && d.hunger >= 0f) hunger.currentHunger = Mathf.Min(d.hunger, hunger.maxHunger);

        PlayerMovement movement = Get<PlayerMovement>(player);
        if (movement != null && d.stamina >= 0f) movement.currentStamina = Mathf.Min(d.stamina, movement.maxStamina);

        Flashlight flashlight = Get<Flashlight>(player);
        if (flashlight != null)
        {
            flashlight.hasUpgrade = d.flashlightUpgrade;
            if (d.flashlightBattery >= 0f) flashlight.currentBattery = Mathf.Min(d.flashlightBattery, flashlight.maxBattery);
        }

        // Inventario
        PlayerInventory inventory = Get<PlayerInventory>(player);
        if (inventory != null) inventory.ImportFromSave(d);
        /// Novo inv
        ChestStorageManager.ImportFromSave(d);
        /// 


        // Checkpoint
        if (CheckpointManager.Instance != null)
            CheckpointManager.Instance.RestoreCheckpoint(d.hasCheckpoint, d.checkpointPosition, d.checkpointScene);
    }
}

/// <summary>Objeto invisivel do save: conta o tempo de jogo e aplica o save quando a cena abre.</summary>
public class SaveRunner : MonoBehaviour
{
    void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (SaveManager.HasPending)
            StartCoroutine(SaveManager.ApplyPending());
    }

    void Update()
    {
        if (SceneManager.GetActiveScene().name == SaveManager.MenuSceneName) return;
        if (PauseManager.IsPaused || GameOverManager.IsGameOver) return;
        SaveManager.AddPlayTime(Time.unscaledDeltaTime);
    }
}
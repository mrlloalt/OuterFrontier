using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BossEncounterManager : MonoBehaviour
{
    public static BossEncounterManager Instance;

    [Header("Timer Aleatório")]
    public float minRandomTime = 180f;
    public float maxRandomTime = 300f;
    public bool randomEncountersEnabled = true;

    [Header("Aviso")]
    public float warningDuration = 10f;

    [Header("Sanidade durante o Minigame")]
    public float breathingSanityLoss = 3f;

    [Header("Tempo do Boss")]
    public float searchDuration = 15f;
    public float timeBeforeLeaving = 3f;

    [Header("Referências")]
    public BossWarningOverlay warningUI;
    public BossBreathingMinigame breathingMinigame;
    public Light fireLight;

    [Header("Boss")]
    public GameObject boss;
    public Transform bossSpawnPoint;

    private bool encounterInProgress = false;
    public bool BossIsSearching { get; private set; } = false;
    private Coroutine randomEncounterCoroutine;
    private Coroutine activeEncounterCoroutine;

    private bool IsPlayerInHouse() => SceneManager.GetActiveScene().name == "InHouse";

    private bool IsPlayerProtectedByFire()
    {
        if (fireLight == null) return false;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return false;
        return Vector3.Distance(player.transform.position, fireLight.transform.position) <= fireLight.range;
    }

    void Awake()
    {
        if (Instance == null) { Instance = this; DontDestroyOnLoad(gameObject); SceneManager.sceneLoaded += OnSceneLoaded; }
        else if (Instance != this) Destroy(gameObject);
    }

    void Start() { FindSceneReferences(); if (randomEncountersEnabled) StartRandomEncounterLoop(); }

    void OnDestroy()
    {
        if (Instance == this) { SceneManager.sceneLoaded -= OnSceneLoaded; Instance = null; }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CancelCurrentEncounter();   // NOVO: cancela qualquer encounter pendente antes de trocar referências
        HidingSpot.ResetHidingState();
        FindSceneReferences();
        encounterInProgress = false;
        BossIsSearching = false;
        if (boss != null) boss.SetActive(false);
        if (randomEncountersEnabled) StartRandomEncounterLoop();
    }

    void FindSceneReferences()
    {
        warningUI = FindAnyObjectByType<BossWarningOverlay>(FindObjectsInactive.Include);
        breathingMinigame = FindAnyObjectByType<BossBreathingMinigame>(FindObjectsInactive.Include);

        fireLight = null;
        GameObject fireObject = GameObject.Find("Fogueira");
        if (fireObject != null) fireLight = fireObject.GetComponentInChildren<Light>(true);

        GameObject[] allObjects = FindObjectsByType<GameObject>(FindObjectsInactive.Include);
        boss = null; bossSpawnPoint = null;

        foreach (GameObject obj in allObjects)
        {
            string objectName = obj.name.ToLower();
            bool isUI = obj.GetComponent<Canvas>() != null || obj.GetComponent<BossWarningOverlay>() != null || obj.GetComponent<BossBreathingMinigame>() != null || obj.GetComponent<UnityEngine.UI.Graphic>() != null;
            bool isSpawn = objectName.Contains("spawn") || objectName.Contains("point");
            if (boss == null && objectName.Contains("boss") && !isUI && !isSpawn && obj.GetComponent<BossEncounterManager>() == null) boss = obj;
            if (bossSpawnPoint == null && objectName.Contains("bossspawnpoint")) bossSpawnPoint = obj.transform;
        }
        if (boss != null) boss.SetActive(false);
    }

    void StartRandomEncounterLoop()
    {
        if (randomEncounterCoroutine != null) StopCoroutine(randomEncounterCoroutine);
        randomEncounterCoroutine = StartCoroutine(RandomEncounterLoop());
    }

    IEnumerator RandomEncounterLoop()
    {
        while (true)
        {
            // CORRIGIDO: era yield return null (busy loop), agora espera 1s
            if (IsPlayerInHouse() || GameOverManager.IsGameOver)
            {
                yield return new WaitForSeconds(1f);
                continue;
            }
            float waitTime = Random.Range(minRandomTime, maxRandomTime);
            yield return new WaitForSeconds(waitTime);
            if (!GameOverManager.IsGameOver && !encounterInProgress && !IsPlayerInHouse()) TriggerEncounter();
            while (encounterInProgress) { if (GameOverManager.IsGameOver) yield break; yield return null; }
        }
    }

    public void TriggerEncounter()
    {
        if (GameOverManager.IsGameOver || encounterInProgress || IsPlayerInHouse() || IsPlayerProtectedByFire()) return;
        activeEncounterCoroutine = StartCoroutine(EncounterRoutine());
    }

    public void CancelCurrentEncounter()
    {
        if (activeEncounterCoroutine != null)
        {
            StopCoroutine(activeEncounterCoroutine);
            activeEncounterCoroutine = null;
        }

        encounterInProgress = false;
        BossIsSearching = false;

        if (warningUI != null) warningUI.HideWarning();
        if (breathingMinigame != null) breathingMinigame.StopMinigame();
        if (boss != null) boss.SetActive(false);

        if (InteractionUI.Instance != null) InteractionUI.Instance.ResetForceHide();

        Debug.Log("[BOSS] Encontro cancelado.");
    }

    IEnumerator EncounterRoutine()
    {
        encounterInProgress = true;
        if (IsPlayerInHouse() || warningUI == null) { encounterInProgress = false; yield break; }

        warningUI.ShowWarning();
        float timer = 0f;
        while (timer < warningDuration)
        {
            if (IsPlayerInHouse()) { warningUI.HideWarning(); encounterInProgress = false; yield break; }
            timer += Time.deltaTime; yield return null;
        }

        bool playerHidInTime = HidingSpot.PlayerIsHiding;
        warningUI.HideWarning();

        if (IsPlayerInHouse()) { encounterInProgress = false; yield break; }

        if (!playerHidInTime)
        {
            if (GameOverManager.Instance != null) GameOverManager.Instance.ShowGameOver();
        }
        else yield return StartCoroutine(BossSearchRoutine());

        encounterInProgress = false;
        activeEncounterCoroutine = null;
    }

    IEnumerator BossSearchRoutine()
    {
        BossIsSearching = true;
        if (IsPlayerInHouse())
        {
            BossIsSearching = false;
            if (boss != null) boss.SetActive(false);
            yield break;
        }

        // O ponto correto normalmente pertence ao esconderijo usado pelo jogador.
        // Na cena, esses objetos se chamam "BossSpawn", não "BossSpawnPoint".
        Transform currentSpawnPoint = HidingSpot.CurrentBossSpawnPoint;
        if (currentSpawnPoint == null) currentSpawnPoint = bossSpawnPoint;

        // Fallback para cenas em que o estado estático ainda não foi preenchido.
        if (currentSpawnPoint == null)
        {
            HidingSpot[] hidingSpots = FindObjectsByType<HidingSpot>(FindObjectsInactive.Include);
            foreach (HidingSpot spot in hidingSpots)
            {
                if (spot != null && spot.bossSpawnPoint != null)
                {
                    currentSpawnPoint = spot.bossSpawnPoint;
                    break;
                }
            }
        }

        // O modelo do boss é apenas visual: sua ausência não pode impedir o minigame.
        if (boss != null && currentSpawnPoint != null)
        {
            boss.SetActive(true);
            boss.transform.SetPositionAndRotation(currentSpawnPoint.position, currentSpawnPoint.rotation);
        }
        else if (boss == null)
        {
            Debug.LogWarning("[BOSS] Modelo visual do boss não encontrado. O minigame será iniciado mesmo assim.");
        }
        else
        {
            Debug.LogWarning("[BOSS] Nenhum ponto de spawn encontrado. O minigame será iniciado sem posicionar o boss.");
        }

        if (!HidingSpot.PlayerIsHiding)
        {
            BossIsSearching = false;
            if (boss != null) boss.SetActive(false);
            if (InteractionUI.Instance != null) InteractionUI.Instance.ResetForceHide();
            if (GameOverManager.Instance != null) GameOverManager.Instance.ShowGameOver();
            yield break;
        }

        if (breathingMinigame == null)
        {
            Debug.LogError("[BOSS] BossBreathingMinigame não foi encontrado na cena.");
            BossIsSearching = false;
            if (boss != null) boss.SetActive(false);
            yield break;
        }

        CanvasGroup canvasGroup = breathingMinigame.GetComponent<CanvasGroup>();
        if (canvasGroup != null) canvasGroup.alpha = 0f;

        if (InteractionUI.Instance != null) InteractionUI.Instance.ForceHidePrompt(1.5f);

        breathingMinigame.gameObject.SetActive(true);
        breathingMinigame.StartMinigame();

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        PlayerSanity playerSanity = null;
        if (player != null) playerSanity = player.GetComponent<PlayerSanity>();

        while (!breathingMinigame.MinigameFinished)
        {
            if (IsPlayerInHouse())
            {
                breathingMinigame.StopMinigame();
                BossIsSearching = false;
                if (boss != null) boss.SetActive(false);
                yield break;
            }
            if (!HidingSpot.PlayerIsHiding)
            {
                BossIsSearching = false;
                breathingMinigame.StopMinigame();
                if (boss != null) boss.SetActive(false);
                if (InteractionUI.Instance != null) InteractionUI.Instance.ResetForceHide();
                if (GameOverManager.Instance != null) GameOverManager.Instance.ShowGameOver();
                yield break;
            }
            if (GameOverManager.IsGameOver)
            {
                breathingMinigame.StopMinigame();
                BossIsSearching = false;
                if (boss != null) boss.SetActive(false);
                yield break;
            }
            if (playerSanity != null) playerSanity.LoseSanity(breathingSanityLoss * Time.deltaTime);
            yield return null;
        }

        if (!breathingMinigame.MinigameWon)
        {
            BossIsSearching = false;
            if (boss != null) boss.SetActive(false);
            if (InteractionUI.Instance != null) InteractionUI.Instance.ResetForceHide();
            if (GameOverManager.Instance != null) GameOverManager.Instance.ShowGameOver();
            yield break;
        }

        yield return new WaitForSeconds(timeBeforeLeaving);
        if (boss != null) boss.SetActive(false);
        BossIsSearching = false;

        if (InteractionUI.Instance != null) InteractionUI.Instance.ResetForceHide();
    }
}
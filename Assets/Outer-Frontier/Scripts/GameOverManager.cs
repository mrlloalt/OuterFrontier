using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class GameOverManager : MonoBehaviour
{
    public static GameOverManager Instance;
    public static bool IsGameOver = false;

    [Header("UI")]
    public GameObject gameOverPanel;
    public GameObject hudCanvas;
    public TMP_Text timerText; // Arraste o texto do cronômetro aqui no Inspector!

    [Header("Animação de Transição")]
    public float redScreenDuration = 1f;
    public float fadeInDuration = 1f;

    [Header("Texto do Cronômetro")]
    public string timerPrefix = "Reiniciando em ";
    public string timerSuffix = "s...";

    [Header("Configuração de Restart")]
    public float restartDelay = 5f;
    public bool autoRestart = true;

    [Header("Voltar ao Menu")]
    public string menuSceneName = "MainMenu";

    [Header("Referências")]
    public JumpscareManager jumpscareManager;

    private Coroutine gameOverCoroutine;
    private Coroutine fadeInCoroutine;
    private Image jumpscareImageComponent;
    private Color originalJumpscareColor;
    private bool adultDeath;
    private TMP_Text endingTitle;
    private string originalTitleText;
    private GameOverScreen customScreen;
    private TMP_Text sceneTimerText;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else if (Instance != this) { Destroy(gameObject); return; }
        ResetState();
    }

    void OnDestroy()
    {
        if (Instance == this) { SceneManager.sceneLoaded -= OnSceneLoaded; Instance = null; }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // A cena de craft é carregada por cima: não pode resetar nada
        if (mode == LoadSceneMode.Additive) return;
        ResetState();
        FindUIReferences();
    }

    public void ResetState()
    {
        if (customScreen != null)
        {
            Destroy(customScreen.gameObject);
            customScreen = null;
            timerText = sceneTimerText;
        }
        IsGameOver = false;
        Time.timeScale = 1f;
        adultDeath = false;
        if (endingTitle != null) { endingTitle.text = originalTitleText; endingTitle = null; }
        if (gameOverCoroutine != null) { StopCoroutine(gameOverCoroutine); gameOverCoroutine = null; }
        if (fadeInCoroutine != null) { StopCoroutine(fadeInCoroutine); fadeInCoroutine = null; }
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (hudCanvas != null) hudCanvas.SetActive(true);
        if (timerText != null) timerText.text = "";
        if (jumpscareManager != null && jumpscareManager.placeholderJumpscareImage != null)
        {
            jumpscareManager.placeholderJumpscareImage.SetActive(false);
            if (jumpscareImageComponent != null) jumpscareImageComponent.color = originalJumpscareColor;
        }
    }

    void FindUIReferences()
    {
        if (gameOverPanel == null)
        {
            GameObject panel = GameObject.Find("GameOverPanel");
            if (panel == null) panel = GameObject.Find("GameOverScreen");
            if (panel != null) gameOverPanel = panel;
        }
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
            if (timerText == null) timerText = gameOverPanel.GetComponentInChildren<TMP_Text>(true);
        }
        if (hudCanvas == null) hudCanvas = GameObject.Find("HUDCanvas");
        if (jumpscareManager == null) jumpscareManager = FindFirstObjectByType<JumpscareManager>(FindObjectsInactive.Include);

        if (jumpscareManager != null && jumpscareManager.placeholderJumpscareImage != null)
        {
            jumpscareImageComponent = jumpscareManager.placeholderJumpscareImage.GetComponent<Image>();
            if (jumpscareImageComponent == null) jumpscareImageComponent = jumpscareManager.placeholderJumpscareImage.GetComponentInChildren<Image>();
            if (jumpscareImageComponent != null) originalJumpscareColor = jumpscareImageComponent.color;
        }
    }

    public void ShowGameOver(bool enableAutoRestart = true)
    {
        if (IsGameOver) return;
        if (DebugManager.GodMode) return;
        IsGameOver = true;
        SaveManager.CaptureRestart();
        this.autoRestart = enableAutoRestart;
        BrushButton.SelectionLocked = false;
        if (gameOverPanel == null || hudCanvas == null) FindUIReferences();
        StartCoroutine(GameOverRoutine());
    }

    /// <summary>Final ruim: o Adulto morreu de fome.</summary>
    public void ShowAdultDeathEnding()
    {
        if (IsGameOver || DebugManager.GodMode) return;
        adultDeath = true;
        ShowGameOver(false);
    }

    private void ApplyAdultDeathTitle()
    {
        TMP_Text title = null;
        foreach (TMP_Text candidate in gameOverPanel.GetComponentsInChildren<TMP_Text>(true))
        {
            if (candidate == timerText || candidate.GetComponentInParent<Button>(true) != null) continue;
            if (title == null) title = candidate;
            if (candidate.name == "GameOverText") { title = candidate; break; }
        }
        if (title == null) return;

        endingTitle = title;
        originalTitleText = title.text;
        title.text = "FINAL RUIM\nO Adulto morreu";
    }

    IEnumerator GameOverRoutine()
    {
        if (timerText != null) timerText.text = "";
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            PlayerMovement pm = player.GetComponent<PlayerMovement>();
            if (pm != null) pm.enabled = false;
            Rigidbody rb = player.GetComponent<Rigidbody>();
            if (rb != null) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; rb.isKinematic = true; }
        }

        // Na morte do Adulto não tem susto
        bool useJumpscare = !adultDeath && jumpscareImageComponent != null;

        if (useJumpscare)
        {
            jumpscareImageComponent.gameObject.SetActive(true);
            jumpscareImageComponent.transform.SetAsLastSibling();
            jumpscareImageComponent.color = originalJumpscareColor;
        }

        // 1. Segura a tela vermelha
        if (useJumpscare) yield return new WaitForSecondsRealtime(redScreenDuration);

        // =========================================================
        // AQUI SIM: Congela o jogo logo após o susto vermelho
        // =========================================================
        Time.timeScale = 0f;

        // 2. Faz o fade pro preto
        if (useJumpscare)
        {
            float fadeTimer = 0f;
            float fadeDuration = 0.5f;
            Color startColor = jumpscareImageComponent.color;
            while (fadeTimer < fadeDuration)
            {
                fadeTimer += Time.unscaledDeltaTime;
                jumpscareImageComponent.color = Color.Lerp(startColor, Color.black, fadeTimer / fadeDuration);
                yield return null;
            }
            jumpscareImageComponent.color = Color.black;
        }
        else yield return new WaitForSecondsRealtime(0.5f);

        // 3. Mostra a tela de Game Over (nova, montada por código; se faltarem os sprites usa o painel da cena)
        GameOverScreen custom = GameOverScreen.TryCreate(adultDeath, FindButtonFont(), RestartGame, ReturnToMenu);
        if (custom != null)
        {
            customScreen = custom;
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            sceneTimerText = timerText;
            timerText = custom.TimerLabel;
            yield return StartCoroutine(custom.FadeIn(fadeInDuration));
        }
        else if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            gameOverPanel.transform.SetAsLastSibling();
            if (adultDeath) ApplyAdultDeathTitle();
            Canvas panelCanvas = gameOverPanel.GetComponent<Canvas>();
            if (panelCanvas == null) panelCanvas = gameOverPanel.AddComponent<Canvas>();
            panelCanvas.overrideSorting = true;
            panelCanvas.sortingOrder = 500;
            if (gameOverPanel.GetComponent<GraphicRaycaster>() == null) gameOverPanel.AddComponent<GraphicRaycaster>();
            CanvasGroup cg = gameOverPanel.GetComponent<CanvasGroup>();
            if (cg == null) cg = gameOverPanel.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            float t = 0f;
            while (t < fadeInDuration)
            {
                t += Time.unscaledDeltaTime;
                cg.alpha = Mathf.Clamp01(t / fadeInDuration);
                yield return null;
            }
            cg.alpha = 1f;
        }

        if (hudCanvas != null) hudCanvas.SetActive(false);
        if (jumpscareImageComponent != null) jumpscareImageComponent.gameObject.SetActive(false);

        yield return new WaitForSecondsRealtime(0.5f);

        if (autoRestart)
        {
            gameOverCoroutine = StartCoroutine(GameOverSequence());
        }
        else if (adultDeath)
        {
            if (timerText != null) timerText.text = "Voltando ao menu...";
            yield return new WaitForSecondsRealtime(restartDelay);
            if (adultDeath) ReturnToMenu();
        }
        else
        {
            if (timerText != null) timerText.text = "";
        }
    }

    // Pega a fonte dos botoes/textos do painel antigo para a tela nova combinar com o resto do jogo
    private TMP_FontAsset FindButtonFont()
    {
        if (gameOverPanel == null) return null;
        foreach (TMP_Text candidate in gameOverPanel.GetComponentsInChildren<TMP_Text>(true))
            if (candidate != null && candidate.font != null && candidate.GetComponentInParent<Button>(true) != null)
                return candidate.font;
        foreach (TMP_Text candidate in gameOverPanel.GetComponentsInChildren<TMP_Text>(true))
            if (candidate != null && candidate.font != null) return candidate.font;
        return null;
    }

    IEnumerator GameOverSequence()
    {
        float timer = restartDelay;
        while (timer > 0f)
        {
            if (timerText != null) timerText.text = timerPrefix + Mathf.CeilToInt(timer) + timerSuffix;
            yield return new WaitForSecondsRealtime(1f);
            timer -= 1f;
        }
        RestartGame();
    }

    public void RestartGame()
    {
        if (gameOverCoroutine != null) { StopCoroutine(gameOverCoroutine); gameOverCoroutine = null; }
        Time.timeScale = 1f;
        if (BossEncounterManager.Instance != null) BossEncounterManager.Instance.CancelCurrentEncounter();
        HidingSpot.ResetHidingState();
        PlayerHunger.ResetSavedHunger();
        PlayerInventory.ResetAll();
        AdultStatusManager.ResetForNewGame();
        ChestStorageManager.ResetAll();
        string currentScene = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(currentScene);
    }

    public void ReturnToMenu()
    {
        if (gameOverCoroutine != null) { StopCoroutine(gameOverCoroutine); gameOverCoroutine = null; }
        Time.timeScale = 1f;
        adultDeath = false; // evita voltar ao menu duas vezes
        StartCoroutine(ReturnToMenuRoutine());

    }

    IEnumerator ReturnToMenuRoutine()
    {
        HidingSpot.ResetHidingState();
        if (BossEncounterManager.Instance != null) BossEncounterManager.Instance.CancelCurrentEncounter();
        // Depois do final ruim, o próximo jogo começa com o Adulto alimentado
        if (AdultStatusManager.CurrentHunger <= 0f) AdultStatusManager.ResetForNewGame();
        Time.timeScale = 1f;
        if (FadeManager.Instance != null && FadeManager.Instance.fadeImage != null)
        {
            GameObject fadeGO = FadeManager.Instance.fadeImage.gameObject;
            Canvas fadeCanvas = fadeGO.GetComponent<Canvas>();
            if (fadeCanvas == null) fadeCanvas = fadeGO.AddComponent<Canvas>();
            fadeCanvas.overrideSorting = true;
            fadeCanvas.sortingOrder = 999;
            if (fadeGO.GetComponent<GraphicRaycaster>() == null) fadeGO.AddComponent<GraphicRaycaster>();
            yield return StartCoroutine(FadeManager.Instance.FadeOut());
        }
        SceneManager.LoadScene(menuSceneName);
    }
}
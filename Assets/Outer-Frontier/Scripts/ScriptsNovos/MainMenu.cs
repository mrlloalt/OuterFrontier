using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.Audio;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    public string gameSceneName = "InHouse";

    [Header("Painéis")]
    public GameObject mainPanel;
    public GameObject loadPanel;
    public GameObject settingsPanel;

    [Header("Outros")]
    public FadeController fadeController;
    public AudioMixer audioMixer;

    public bool IsSelectingNewGameSlot { get; private set; } = false;

    private bool loadingGame = false;

    GameObject MainPanel => mainPanel != null ? mainPanel : gameObject;

    void Start()
    {
        ShowPanel(MainPanel);
        BrushButton.SelectionLocked = false;
        VolumeSettings.ApplyAll(audioMixer);
    }

    // ---------------------------------------------------------
    // Jogo
    // ---------------------------------------------------------

    [Header("Continuar")]
    public Button continueButton;

    void Awake()
    {
        if (continueButton == null)
        {
            Transform t = transform.Find("Btn_Continuar");
            if (t != null) continueButton = t.GetComponent<Button>();
        }
    }

    void OnEnable()
    {
        RefreshContinue();
    }

    public void RefreshContinue()
    {
        if (continueButton != null)
            continueButton.interactable = SaveManager.HasSession;
    }

    public void ContinueGame()
    {
        if (loadingGame || !SaveManager.HasSession) return;

        loadingGame = true;
        BrushButton.SelectionLocked = true;

        MonoBehaviour host = fadeController != null ? (MonoBehaviour)fadeController : this;
        host.StartCoroutine(LoadSessionWithFade());
    }

    private IEnumerator LoadSessionWithFade()
    {
        if (fadeController != null) yield return fadeController.FadeOut();

        if (!SaveManager.BeginLoadSession())
        {
            BrushButton.SelectionLocked = false;
            loadingGame = false;
            RefreshContinue();
            if (fadeController != null) yield return fadeController.FadeIn();
            yield break;
        }

        yield return null;
        if (fadeController != null) yield return fadeController.FadeIn();
    }

    // Abre o painel de slots para escolher onde criar o novo jogo
    public void NewGame()
    {
        if (loadingGame) return;

        IsSelectingNewGameSlot = true;
        ShowPanel(loadPanel); // Reutiliza a tela de carregar jogo
    }

    // Chamado pelo SaveSlotsPanel quando o jogador escolhe o slot
    public void StartNewGameInSlot(int slot)
    {
        if (loadingGame) return;
        if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
        {
            Debug.LogError($"[MainMenu] Cena '{gameSceneName}' não está nas Build Settings.");
            return;
        }

        // Reseta todos os estados do jogo
        StoryIntroManager.ResetForNewGame();
        PlayerInventory.ResetAll();
        SaveManager.ResetWorldState();
        ChestStorageManager.ResetAll();
        if (CheckpointManager.Instance != null) CheckpointManager.Instance.ClearCheckpoint();
        PlayerHunger.ResetSavedHunger();

        loadingGame = true;
        BrushButton.SelectionLocked = true;

        MonoBehaviour host = fadeController != null ? (MonoBehaviour)fadeController : this;
        host.StartCoroutine(LoadNewGameWithFade(slot));
    }

    private IEnumerator LoadNewGameWithFade(int slot)
    {
        if (fadeController != null) yield return fadeController.FadeOut();

        // Só apaga o save antigo DEPOIS que o fade rodou e a cena vai carregar de fato.
        SaveManager.Delete(slot);
        SceneManager.LoadScene(gameSceneName);

        yield return null;
        if (fadeController != null) yield return fadeController.FadeIn();
    }

    public void LoadSlot(int slot)
    {
        if (loadingGame) return;
        if (!SaveManager.HasSave(slot)) return;

        loadingGame = true;
        BrushButton.SelectionLocked = true;

        MonoBehaviour host = fadeController != null ? (MonoBehaviour)fadeController : this;
        host.StartCoroutine(LoadSlotWithFade(slot));
    }

    private IEnumerator LoadSlotWithFade(int slot)
    {
        if (fadeController != null) yield return fadeController.FadeOut();

        if (!SaveManager.BeginLoad(slot))
        {
            BrushButton.SelectionLocked = false;
            loadingGame = false;
            if (fadeController != null) yield return fadeController.FadeIn();
            yield break;
        }

        yield return null;
        if (fadeController != null) yield return fadeController.FadeIn();
    }

    private IEnumerator LoadGameWithFade()
    {
        if (fadeController != null) yield return fadeController.FadeOut();
        SceneManager.LoadScene(gameSceneName);
        yield return null;
        if (fadeController != null) yield return fadeController.FadeIn();
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    // ---------------------------------------------------------
    // Navegação entre painéis
    // ---------------------------------------------------------

    public void OpenLoadGame()
    {
        IsSelectingNewGameSlot = false; // É um carregamento normal
        ShowPanel(loadPanel);
    }

    public void CloseLoadGame()
    {
        ShowPanel(MainPanel);
    }

    public void OpenSettings() { ShowPanel(settingsPanel); }
    public void CloseSettings() { ShowPanel(MainPanel); }
    public void Settings() { OpenSettings(); }

    void ShowPanel(GameObject target)
    {
        if (target != null) target.SetActive(true);
        if (MainPanel != null && MainPanel != target) MainPanel.SetActive(false);
        if (loadPanel != null && loadPanel != target) loadPanel.SetActive(false);
        if (settingsPanel != null && settingsPanel != target) settingsPanel.SetActive(false);
    }

    // ---------------------------------------------------------
    // Áudio
    // ---------------------------------------------------------
    public void SetMusicVolume(float volume)
    {
        if (audioMixer == null) return;
        audioMixer.SetFloat("MusicVolume", Mathf.Log10(Mathf.Max(volume, 0.0001f)) * 20f);
    }
}
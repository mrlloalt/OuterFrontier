using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseManager : MonoBehaviour
{
    public GameObject pausePanel;
    public string menuSceneName = "MainMenu";

    private bool isPaused = false;
    private CursorLockMode previousCursorLockState;
    private bool previousCursorVisible;
    public static bool IsPaused { get; private set; } = false;

    void Start()
    {
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
    }

    void Update()
    {
        // No menu principal o pause não abre
        if (SceneManager.GetActiveScene().name == menuSceneName) return;
        if (PauseSettingsMenu.EscapeConsumedThisFrame) return;
        if (PauseSaveMenu.EscapeConsumedThisFrame) return;
        if (CraftingNpc.IsMenuOpen || CraftingNpc.EscapeConsumedThisFrame)
            return;
        // Não pausa/despausa enquanto o jogador está trocando uma tecla
        if (KeyBindings.IsRebinding || KeyBindings.RebindEndedThisFrame) return;

        if (KeyBindings.GetDown(GameAction.Pause))
            TogglePause();
    }

    void TogglePause()
    {
        if (isPaused)
        {
            // Com um submenu no lugar do painel principal, ignora a tecla
            if (!pausePanel.activeInHierarchy) return;
            ResumeGame();
        }
        else PauseGame();
    }

    void PauseGame()
    {
        isPaused = true;
        IsPaused = true;
        previousCursorLockState = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        pausePanel.SetActive(true);
        pausePanel.transform.SetAsLastSibling();

        // Canvas próprio garante que o pause fique acima de diálogos em outros Canvas.
        Canvas pauseCanvas = pausePanel.GetComponent<Canvas>();
        if (pauseCanvas == null) pauseCanvas = pausePanel.AddComponent<Canvas>();
        pauseCanvas.overrideSorting = true;
        // O diálogo automático usa sortingOrder 150; o pause precisa ficar acima dele.
        pauseCanvas.sortingOrder = 500;
        if (pausePanel.GetComponent<GraphicRaycaster>() == null)
            pausePanel.AddComponent<GraphicRaycaster>();

        BrushButton.SelectionLocked = false;
        Time.timeScale = 0f;
    }

    /// <summary>Ligue no OnClick do botão "Continuar".</summary>
    public void Resume()
    {
        if (!isPaused) return;
        ResumeGame();
    }

    void ResumeGame()
    {
        isPaused = false;
        IsPaused = false;
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
        Cursor.lockState = previousCursorLockState;
        Cursor.visible = previousCursorVisible;
        BrushButton.SelectionLocked = false;
    }

    /// <summary>Ligue no OnClick do botão "Menu principal".</summary>
    public void ReturnToMenu()
    {
        SaveManager.CaptureSession();
        // Despausa por completo antes de sair
        ResumeGame();

        // Reaproveita o fade que o GameOverManager já faz ao voltar pro menu
        if (GameOverManager.Instance != null)
            GameOverManager.Instance.ReturnToMenu();
        else
            SceneManager.LoadScene(menuSceneName);
    }
}
using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(-100)]
public class PauseSettingsMenu : MonoBehaviour
{
    [Tooltip("Painel do pause que some enquanto as configuracoes estao abertas. Vazio = procura 'MenuPanel' no pai.")]
    public GameObject menuPanel;

    public static bool EscapeConsumedThisFrame => consumedFrame == Time.frameCount;
    static int consumedFrame = -1;

    bool rebindingPrev;

    public void Open()
    {
        // NOVO: Fecha o menu de Save se ele estiver aberto
        PauseSaveMenu saveMenu = GetComponentInParent<PauseSaveMenu>();
        if (saveMenu == null) saveMenu = FindFirstObjectByType<PauseSaveMenu>();
        if (saveMenu != null)
        {
            saveMenu.CloseSave();
            // Como a coroutine de fechar o save pode demorar 1 frame, desativamos ele na marra
            GameObject savePanel = GameObject.Find("SavePanel");
            if (savePanel != null) savePanel.SetActive(false);
        }

        if (menuPanel == null && transform.parent != null)
        {
            Transform f = transform.parent.Find("MenuPanel");
            if (f != null) menuPanel = f.gameObject;
        }
        if (menuPanel != null) menuPanel.SetActive(false);

        consumedFrame = Time.frameCount;
        rebindingPrev = false;
        gameObject.SetActive(true);
    }

    public void Close()
    {
        consumedFrame = Time.frameCount;
        if (KeyBindings.IsRebinding) return;

        if (menuPanel != null)
        {
            menuPanel.SetActive(true);
            Transform b = menuPanel.transform.Find("Btn_Configuracoes");
            if (b != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(b.gameObject);
        }
        gameObject.SetActive(false);
    }

    void OnEnable()
    {
        BrushButton.SelectionLocked = false;
    }

    void Update()
    {
        bool rebinding = KeyBindings.IsRebinding;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            consumedFrame = Time.frameCount;
            if (!rebinding && !rebindingPrev) Close();
        }

        rebindingPrev = rebinding;
    }
}
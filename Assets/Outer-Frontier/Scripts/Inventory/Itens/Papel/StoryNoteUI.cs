using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class StoryNoteUI : MonoBehaviour
{
    public static StoryNoteUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }
    public static bool EscapeConsumedThisFrame { get; private set; }

    [Header("Referências da sua UI")]
    public GameObject panelRoot;
    public TMP_Text noteText;
    public Button closeButton;

    private CursorLockMode previousLockState;
    private bool previousCursorVisible;
    private int escapeConsumedFrame = -1;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(Close);
            closeButton.onClick.AddListener(Close);
        }

        if (panelRoot != null)
            panelRoot.SetActive(false);

        IsOpen = false;
    }

    void Update()
    {
        if (EscapeConsumedThisFrame && Time.frameCount != escapeConsumedFrame)
            EscapeConsumedThisFrame = false;

        if (!IsOpen) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            EscapeConsumedThisFrame = true;
            escapeConsumedFrame = Time.frameCount;
            Close();
        }
    }

    void LateUpdate()
    {
        if (!IsOpen) return;

        // Garante que o script da câmera não trave o cursor de volta enquanto o bilhete está aberto
        if (Cursor.lockState != CursorLockMode.None)
            Cursor.lockState = CursorLockMode.None;
        if (!Cursor.visible)
            Cursor.visible = true;
    }

    public static void EnsureExists()
    {
        if (Instance != null) return;

        GameObject prefab = Resources.Load<GameObject>("UI/StoryNoteOverlay");
        if (prefab != null)
            Instantiate(prefab);
        else
            Debug.LogError("StoryNoteOverlay não encontrado em Assets/Resources/UI/StoryNoteOverlay!");
    }

    public void Show(string title, string text)
    {
        Open(text);
    }

    public void Open(string text)
    {
        if (noteText != null)
            noteText.text = text;

        if (panelRoot != null)
            panelRoot.SetActive(true);

        previousLockState = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        IsOpen = true;
    }

    public void Close()
    {
        if (!IsOpen) return;

        if (panelRoot != null)
            panelRoot.SetActive(false);

        Cursor.lockState = previousLockState;
        Cursor.visible = previousCursorVisible;

        IsOpen = false;
    }
}
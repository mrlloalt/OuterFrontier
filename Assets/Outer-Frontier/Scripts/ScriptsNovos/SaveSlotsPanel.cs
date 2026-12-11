using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SaveSlotsPanel : MonoBehaviour
{
    [Header("Slots (3 botoes)")]
    public Button[] slotButtons = new Button[SaveManager.SlotCount];
    public MainMenu mainMenu;

    [Header("Area da direita")]
    public RawImage preview;
    public TMP_Text previewLocation;
    public TMP_Text previewInfo;

    [Header("Apagar save")]
    public Button deleteButton;
    public string deleteText = "Apagar Salvamento";
    public string deleteConfirmText = "Clique de novo para apagar";
    public float confirmSeconds = 3f;

    [Header("Textos")]
    public string slotName = "Salvamento";
    public string emptySuffix = " (vazio)";

    [Header("Título do Painel (Opcional)")]
    public TMP_Text titleText;

    Texture2D[] photos;
    int shownSlot = -2;
    bool[] exists;
    int armedSlot = -1;
    float armedUntil;
    TMP_Text deleteLabel;

    // Variáveis para o modo Novo Jogo
    int armedOverwriteSlot = -1;
    float armedOverwriteUntil;

    void Awake()
    {
        if (mainMenu == null)
            mainMenu = FindFirstObjectByType<MainMenu>(FindObjectsInactive.Include);

        if (deleteButton != null)
        {
            deleteLabel = deleteButton.GetComponentInChildren<TMP_Text>(true);
            deleteButton.onClick.AddListener(DeleteShown);
        }

        photos = new Texture2D[slotButtons.Length];
        exists = new bool[slotButtons.Length];

        for (int i = 0; i < slotButtons.Length; i++)
        {
            if (slotButtons[i] == null) continue;
            int slot = i;
            slotButtons[i].onClick.AddListener(() => OnSlotClicked(slot));
        }
    }

    void OnEnable()
    {
        Refresh();

        // Atualiza o título dependendo do modo
        if (titleText != null && mainMenu != null)
        {
            titleText.text = mainMenu.IsSelectingNewGameSlot ? "NOVO JOGO" : "CARREGAR JOGO";
        }

        // No modo Novo Jogo, esconde o botão de apagar
        if (deleteButton != null && mainMenu != null)
        {
            deleteButton.gameObject.SetActive(!mainMenu.IsSelectingNewGameSlot);
        }
    }

    void OnDisable() { ClearPhotos(); }
    void OnDestroy() { ClearPhotos(); }

    void ClearPhotos()
    {
        if (photos == null) return;
        for (int i = 0; i < photos.Length; i++)
        {
            if (photos[i] != null) Destroy(photos[i]);
            photos[i] = null;
        }
        if (preview != null) preview.texture = null;
    }

    public void Refresh()
    {
        if (photos == null) return;
        ClearPhotos();

        for (int i = 0; i < slotButtons.Length; i++)
        {
            Button b = slotButtons[i];
            if (b == null) continue;

            SaveSlotSummary s = SaveManager.GetSummary(i);
            exists[i] = s.exists;
            if (s.exists) photos[i] = SaveThumbnail.Load(i);

            TMP_Text text = b.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
                text.text = slotName + " " + (i + 1) + (s.exists ? "" : emptySuffix);
        }

        Disarm();
        shownSlot = -2;
        ShowSlot(CurrentSlot());
    }

    int CurrentSlot()
    {
        EventSystem es = EventSystem.current;
        GameObject cur = es != null ? es.currentSelectedGameObject : null;
        if (cur != null)
        {
            for (int i = 0; i < slotButtons.Length; i++)
                if (slotButtons[i] != null && slotButtons[i].gameObject == cur) return i;
        }
        return -1;
    }

    void Update()
    {
        int slot = CurrentSlot();

        if (slot >= 0 && Input.GetKeyDown(KeyCode.Delete) && !mainMenu.IsSelectingNewGameSlot)
        {
            shownSlot = slot;
            DeleteShown();
        }

        // Timer para apagar
        if (armedSlot >= 0 && Time.unscaledTime > armedUntil) Disarm();

        // Timer para sobrescrever
        if (armedOverwriteSlot >= 0 && Time.unscaledTime > armedOverwriteUntil)
        {
            int prevSlot = armedOverwriteSlot;
            armedOverwriteSlot = -1;
            ShowSlot(prevSlot); // Restaura o visual
        }

        if (slot < 0) return;
        if (slot != shownSlot)
        {
            Disarm();
            ShowSlot(slot);
        }
    }

    public void DeleteShown()
    {
        int slot = shownSlot;
        if (slot < 0 || slot >= exists.Length || !exists[slot]) return;

        if (armedSlot != slot)
        {
            armedSlot = slot;
            armedUntil = Time.unscaledTime + confirmSeconds;
            if (deleteLabel != null) deleteLabel.text = deleteConfirmText;
            return;
        }

        Disarm();
        SaveManager.Delete(slot);
        SaveThumbnail.Delete(slot);
        int keep = slot;
        Refresh();
        shownSlot = -2;
        ShowSlot(keep);

        if (EventSystem.current != null && slotButtons[keep] != null)
            EventSystem.current.SetSelectedGameObject(slotButtons[keep].gameObject);
    }

    void Disarm()
    {
        armedSlot = -1;
        if (deleteLabel != null) deleteLabel.text = deleteText;
    }

    void ShowSlot(int slot)
    {
        shownSlot = slot;

        if (slot < 0 || slot >= slotButtons.Length)
        {
            ShowEmpty("");
            return;
        }

        SaveSlotSummary s = SaveManager.GetSummary(slot);
        if (!s.exists)
        {
            ShowEmpty("VAZIO");
            return;
        }

        if (preview != null)
        {
            preview.texture = photos[slot];
            preview.color = photos[slot] != null ? Color.white : Color.black;
        }
        if (previewLocation != null) previewLocation.text = s.location.ToUpperInvariant();
        if (previewInfo != null) previewInfo.text = s.info;
    }

    void ShowEmpty(string message)
    {
        if (preview != null) { preview.texture = null; preview.color = Color.black; }
        if (previewLocation != null) previewLocation.text = message;
        if (previewInfo != null) previewInfo.text = "";
    }

    void OnSlotClicked(int slot)
    {
        if (slot < 0 || slot >= exists.Length) return;

        // Se estamos no menu de Novo Jogo
        if (mainMenu != null && mainMenu.IsSelectingNewGameSlot)
        {
            // Se o slot tem save, pede confirmação
            if (exists[slot] && armedOverwriteSlot != slot)
            {
                armedOverwriteSlot = slot;
                armedOverwriteUntil = Time.unscaledTime + confirmSeconds;

                if (previewInfo != null) previewInfo.text = "SOBRESCREVER? CLIQUE DE NOVO";
                if (previewLocation != null) previewLocation.text = "CUIDADO!";
                return;
            }

            // Se está vazio ou confirmou, inicia o jogo
            armedOverwriteSlot = -1;
            mainMenu.StartNewGameInSlot(slot);
        }
        else
        {
            if (mainMenu == null) return;
            if (exists[slot]) mainMenu.LoadSlot(slot);
        }
    }
}
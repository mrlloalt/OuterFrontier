using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Faz SO a parte visual do botao SALVAR do menu de pause:
///   clicou em Salvar -> os 3 slots aparecem a esquerda do menu (que fica na direita).
///   ESC (ou clicar em Salvar de novo) -> tudo volta.
/// Clicar num slot SALVA o jogo (SaveManager). Se o slot ja tem save, o 1o clique pede
/// confirmacao ("SOBRESCREVER? CLIQUE DE NOVO") e o 2o clique grava.
///
/// Coloque este script no objeto raiz  PauseMenu  (o mesmo que vai no campo pausePanel do PauseManager).
/// Os campos se preenchem sozinhos pelos nomes do prefab; so confira no Inspector.
///
/// IMPORTANTE (ESC): o PauseManager tambem escuta o ESC. Para o ESC fechar os slots em vez
/// de despausar o jogo, adicione esta linha no comeco do Update() do PauseManager:
///     if (PauseSaveMenu.EscapeConsumedThisFrame) return;
/// </summary>
[DefaultExecutionOrder(-100)]
public class PauseSaveMenu : MonoBehaviour
{
    [Header("Referencias (preenchem sozinhas pelos nomes)")]
    public RectTransform menuPanel;
    public RectTransform savePanel;
    public Button saveButton;
    public Button[] slotButtons = new Button[3];

    [Header("Animacao")]
    [Tooltip("Espaco entre o painel de slots e o menu da direita.")]
    public float saveGap = 10f;
    public float duration = 0.35f;
    [Tooltip("Quanto o painel de slots desliza ate chegar na posicao.")]
    public float saveSlideDistance = 60f;

    [Header("Evento (ligar o save aqui depois)")]
    public UnityEvent<int> onSlotChosen;

    [Header("Cores do slot selecionado")]
    public Color selectedSlotLabel = new Color(0.59f, 0.10f, 0.09f, 1f);
    public Color selectedLocation = Color.black;
    public Color selectedInfo = new Color(0.24f, 0.24f, 0.24f, 1f);

    /// <summary>true no frame em que o ESC foi usado para fechar os slots.</summary>
    public static bool EscapeConsumedThisFrame => consumedFrame == Time.frameCount;
    static int consumedFrame = -1;

    class SlotView
    {
        public Image brush;
        public TMP_Text label, location, info;
        public Color labelColor, locationColor, infoColor;
        public bool shown;
    }

    [Header("Confirmacao / mensagens")]
    public float confirmSeconds = 3f;
    public float messageSeconds = 1.8f;

    SlotView[] views;
    int armedSlot = -1;
    float armedUntil;
    int messageSlot = -1;
    float messageUntil;
    CanvasGroup saveGroup;
    float saveOpenX;
    bool saveOpen;
    float t; // 0 = fechado, 1 = aberto

    void Awake()
    {
        if (menuPanel == null) { var f = transform.Find("MenuPanel"); if (f != null) menuPanel = f as RectTransform; }
        if (savePanel == null) { var f = transform.Find("SavePanel"); if (f != null) savePanel = f as RectTransform; }
        if (saveButton == null && menuPanel != null)
        {
            var f = menuPanel.Find("Btn_Salvar");
            if (f != null) saveButton = f.GetComponent<Button>();
        }
        // Menu na direita, com logo, objetivo e dica
        PauseRightLayout layout = GetComponent<PauseRightLayout>();
        if (layout == null) layout = gameObject.AddComponent<PauseRightLayout>();
        layout.Build(menuPanel);

        if (savePanel != null)
        {
            for (int i = 0; i < slotButtons.Length; i++)
            {
                if (slotButtons[i] != null) continue;
                var f = savePanel.Find("Slot_" + (i + 1));
                if (f != null) slotButtons[i] = f.GetComponent<Button>();
            }
            saveGroup = savePanel.GetComponent<CanvasGroup>();
            if (saveGroup == null) saveGroup = savePanel.gameObject.AddComponent<CanvasGroup>();
            PlaceSavePanel(layout.panelWidth);
        }

        if (menuPanel == null || savePanel == null || saveButton == null)
        {
            Debug.LogError("PauseSaveMenu: nao achei MenuPanel, SavePanel ou Btn_Salvar. Preencha no Inspector.", this);
            enabled = false;
            return;
        }

        saveButton.onClick.AddListener(ToggleSave);

        views = new SlotView[slotButtons.Length];
        for (int i = 0; i < slotButtons.Length; i++)
        {
            Button b = slotButtons[i];
            if (b == null) continue;
            int index = i;
            b.onClick.AddListener(() => ChooseSlot(index));
            AddHover(b.gameObject);

            SlotView v = new SlotView();
            Transform br = b.transform.Find("Brush");
            if (br != null) v.brush = br.GetComponent<Image>();
            Transform tl = b.transform.Find("SlotLabel"); if (tl != null) v.label = tl.GetComponent<TMP_Text>();
            Transform tc = b.transform.Find("Location"); if (tc != null) v.location = tc.GetComponent<TMP_Text>();
            Transform ti = b.transform.Find("Info"); if (ti != null) v.info = ti.GetComponent<TMP_Text>();
            if (v.label != null) v.labelColor = v.label.color;
            if (v.location != null) v.locationColor = v.location.color;
            if (v.info != null) v.infoColor = v.info.color;
            views[i] = v;
        }

        // Mostra o que existe em disco (sem save = VAZIO; o texto de exemplo do prefab e apagado)
        RefreshSlots();
    }

    /// <summary>Encosta o painel de slots a esquerda do menu.</summary>
    void PlaceSavePanel(float menuWidth)
    {
        Vector2 size = savePanel.anchorMin == savePanel.anchorMax ? savePanel.sizeDelta : savePanel.rect.size;
        saveOpenX = -(menuWidth + saveGap);

        savePanel.anchorMin = savePanel.anchorMax = savePanel.pivot = new Vector2(1f, 0.5f);
        savePanel.sizeDelta = size;
        savePanel.anchoredPosition = new Vector2(saveOpenX, 0f);

        // Desenha atras do menu, para parecer que sai de tras dele
        if (menuPanel != null && savePanel.parent == menuPanel.parent &&
            savePanel.GetSiblingIndex() > menuPanel.GetSiblingIndex())
            savePanel.SetSiblingIndex(menuPanel.GetSiblingIndex());
    }

    /// <summary>Le os saves em disco e atualiza o texto dos 3 slots.</summary>
    public void RefreshSlots()
    {
        if (views == null) return;
        for (int i = 0; i < views.Length; i++)
        {
            SaveSlotSummary s = SaveManager.GetSummary(i);
            if (s.exists) SetSlotInfo(i, s.location, s.info);
            else SetSlotEmpty(i);
        }
        armedSlot = -1;
        messageSlot = -1;
    }

    static readonly Color filledLocation = Color.white;
    static readonly Color emptyLocation = new Color(0.47f, 0.47f, 0.47f, 1f);
    static readonly Color filledInfo = new Color(0.65f, 0.65f, 0.65f, 1f);

    /// <summary>Mostra o slot como vazio.</summary>
    public void SetSlotEmpty(int index)
    {
        SlotView v = GetView(index);
        if (v == null) return;
        v.locationColor = emptyLocation; v.infoColor = filledInfo;
        if (v.location != null) { v.location.text = "VAZIO"; }
        if (v.info != null) { v.info.text = ""; }
        v.shown = !v.shown; // forca o visual a se reaplicar
    }

    /// <summary>Mostra o slot preenchido (o sistema de save chama isto para cada slot).</summary>
    public void SetSlotInfo(int index, string location, string info)
    {
        SlotView v = GetView(index);
        if (v == null) return;
        v.locationColor = filledLocation; v.infoColor = filledInfo;
        if (v.location != null) v.location.text = location.ToUpperInvariant();
        if (v.info != null) v.info.text = info;
        v.shown = !v.shown;
    }

    SlotView GetView(int index)
    {
        if (views == null || index < 0 || index >= views.Length) return null;
        return views[index];
    }

    void OnEnable()
    {
        // Pause reaberto: sempre comeca com so o menu
        saveOpen = false;
        t = 0f;
        armedSlot = -1;
        messageSlot = -1;
        Apply();
    }

    void Start()
    {
        SetupNavigation();
    }

    void SetupNavigation()
    {
        // Slots: cima/baixo entre eles, direita volta para o botao Salvar
        for (int i = 0; i < slotButtons.Length; i++)
        {
            Button b = slotButtons[i];
            if (b == null) continue;
            Navigation n = new Navigation { mode = Navigation.Mode.Explicit };
            n.selectOnUp = i > 0 ? slotButtons[i - 1] : null;
            n.selectOnDown = i < slotButtons.Length - 1 ? slotButtons[i + 1] : null;
            n.selectOnRight = saveButton;
            b.navigation = n;
        }
        // Salvar: esquerda entra nos slots (o resto continua como estava)
        Navigation s = new Navigation { mode = Navigation.Mode.Explicit };
        s.selectOnUp = saveButton.FindSelectableOnUp();
        s.selectOnDown = saveButton.FindSelectableOnDown();
        s.selectOnLeft = slotButtons.Length > 0 ? slotButtons[0] : null;
        saveButton.navigation = s;
    }

    static void AddHover(GameObject go)
    {
        EventTrigger trigger = go.GetComponent<EventTrigger>();
        if (trigger == null) trigger = go.AddComponent<EventTrigger>();
        var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        entry.callback.AddListener(_ =>
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(go);
        });
        trigger.triggers.Add(entry);
    }

    void Update()
    {
        if (saveOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            consumedFrame = Time.frameCount;
            CloseSave();
        }

        // Timescale e 0 no pause, entao usa tempo nao escalado
        float target = saveOpen ? 1f : 0f;
        if (!Mathf.Approximately(t, target))
        {
            t = Mathf.MoveTowards(t, target, Time.unscaledDeltaTime / Mathf.Max(0.01f, duration));
            Apply();
        }

        UpdateTimers();
        UpdateSlotVisuals();
    }

    void UpdateTimers()
    {
        if (!saveOpen) return;
        GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;

        // Confirmacao cancela se passou o tempo ou se o jogador foi para outro slot
        if (armedSlot >= 0)
        {
            bool stillOnSlot = current != null && slotButtons[armedSlot] != null && current == slotButtons[armedSlot].gameObject;
            if (Time.unscaledTime > armedUntil || !stillOnSlot)
            {
                int slot = armedSlot;
                armedSlot = -1;
                RefreshOne(slot);
            }
        }

        if (messageSlot >= 0 && Time.unscaledTime > messageUntil)
        {
            int slot = messageSlot;
            messageSlot = -1;
            RefreshOne(slot);
        }
    }

    void RefreshOne(int index)
    {
        SaveSlotSummary s = SaveManager.GetSummary(index);
        if (s.exists) SetSlotInfo(index, s.location, s.info);
        else SetSlotEmpty(index);
    }

    void ShowMessage(int index, string text)
    {
        SlotView v = GetView(index);
        if (v == null || v.info == null) return;
        v.info.text = text;
        messageSlot = index;
        messageUntil = Time.unscaledTime + messageSeconds;
    }

    public void ToggleSave()
    {
        if (saveOpen) CloseSave(); else OpenSave();
    }

    public void OpenSave()
    {
        saveOpen = true;
        RefreshSlots();
        savePanel.gameObject.SetActive(true);
        if (slotButtons.Length > 0 && slotButtons[0] != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(slotButtons[0].gameObject);
    }

    public void CloseSave()
    {
        saveOpen = false;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(saveButton.gameObject);
    }

    void ChooseSlot(int index)
    {
        // Slot que ja tem save: 1o clique pede confirmacao, 2o clique grava
        if (SaveManager.HasSave(index) && armedSlot != index)
        {
            armedSlot = index;
            armedUntil = Time.unscaledTime + confirmSeconds;
            messageSlot = -1;
            SlotView v = GetView(index);
            if (v != null && v.info != null) v.info.text = "SOBRESCREVER?  CLIQUE DE NOVO";
            return;
        }

        armedSlot = -1;
        StartCoroutine(SaveRoutine(index));
    }

    IEnumerator SaveRoutine(int index)
    {
        // some com o menu de pause por 1 frame, para fotografar só o jogo
        CanvasGroup cg = GetComponent<CanvasGroup>();
        if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
        float prevAlpha = cg.alpha;
        cg.alpha = 0f;
        yield return new WaitForEndOfFrame();
        Texture2D photo = SaveThumbnail.Grab();
        cg.alpha = prevAlpha;

        string message;
        bool ok = SaveManager.Save(index, out message);

        if (ok)
        {
            SaveThumbnail.Write(index, photo);
            RefreshOne(index);
            ShowMessage(index, "SALVO!");
            if (onSlotChosen != null) onSlotChosen.Invoke(index);
        }
        else
        {
            ShowMessage(index, message.ToUpperInvariant());
        }

        if (photo != null) Destroy(photo);
    }

    void Apply()
    {
        float e = Mathf.SmoothStep(0f, 1f, t);

        Vector2 s = savePanel.anchoredPosition;
        s.x = saveOpenX + saveSlideDistance * (1f - e);
        savePanel.anchoredPosition = s;

        saveGroup.alpha = e;
        saveGroup.interactable = saveOpen;
        saveGroup.blocksRaycasts = saveOpen;

        bool visible = t > 0.001f;
        if (savePanel.gameObject.activeSelf != visible) savePanel.gameObject.SetActive(visible);
    }

    void UpdateSlotVisuals()
    {
        if (views == null || !savePanel.gameObject.activeInHierarchy) return;
        GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        for (int i = 0; i < views.Length; i++)
        {
            SlotView v = views[i];
            if (v == null) continue;
            bool on = saveOpen && current != null && slotButtons[i] != null && current == slotButtons[i].gameObject;
            if (on == v.shown) continue;
            v.shown = on;
            if (v.brush != null) v.brush.enabled = on;
            if (v.label != null) v.label.color = on ? selectedSlotLabel : v.labelColor;
            if (v.location != null) v.location.color = on ? selectedLocation : v.locationColor;
            if (v.info != null) v.info.color = on ? selectedInfo : v.infoColor;
        }
    }
}
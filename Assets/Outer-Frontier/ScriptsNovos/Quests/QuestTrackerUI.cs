using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Painel "Missões" do HUD: botão com livro que abre uma lista por Ato (sanfona),
/// com as missões, descrições e objetivos, e uma bolinha para arrastar a rolagem.
/// A interface é montada sozinha em tempo de execução (não depende do prefab QuestHUD).
/// </summary>
public sealed class QuestTrackerUI : MonoBehaviour
{
    [Header("Novo visual (Missões)")]
    [Tooltip("Ligado: usa a lista de Missões nova. Desligado: usa o painel antigo do prefab.")]
    public bool useJournalLayout = true;
    [Tooltip("Fonte dos textos (TMP). Vazio = fonte padrão.")]
    public TMP_FontAsset font;

    [Header("Pinceladas (opcional - arraste aqui ou ponha em Resources/UI/Quests)")]
    [Tooltip("Fundo do botão 'Missões'. Resources/UI/Quests/HeaderBrush")]
    public Sprite headerBrush;
    [Tooltip("Fundo grande da lista. Resources/UI/Quests/PanelBrush")]
    public Sprite panelBrush;
    [Tooltip("Fundo dos títulos (Ato). Resources/UI/Quests/EntryBrush")]
    public Sprite entryBrush;
    [Tooltip("Fundo de cada objetivo. Resources/UI/Quests/ObjectiveBrush")]
    public Sprite objectiveBrush;

    [Header("Ícones (opcional)")]
    [Tooltip("Seta apontando para a direita. Resources/UI/Quests/Chevron")]
    public Sprite chevronSprite;
    [Tooltip("Marca de objetivo concluído. Resources/UI/Quests/Check")]
    public Sprite checkSprite;
    [Tooltip("Ícone do livro. Resources/UI/Quests/Book")]
    public Sprite bookSprite;
    [Tooltip("Bolinha da rolagem. Resources/UI/Quests/Handle")]
    public Sprite handleSprite;

    [Header("Posição e tamanho (tela de 2880x1260, canto superior esquerdo)")]
    public Vector2 headerPosition = new Vector2(42f, 388f);
    public Vector2 headerSize = new Vector2(490f, 90f);
    public Vector2 panelPosition = new Vector2(10f, 492f);
    public Vector2 panelSize = new Vector2(590f, 600f);

    [Header("Cores")]
    public bool tintBrushes = true;
    public Color headerColor = new Color(0f, 0f, 0f, 1f);
    public Color panelColor = new Color(0f, 0f, 0f, 1f);
    public Color entryColor = new Color(0.2f, 0.2f, 0.2f, 1f);
    public Color objectiveColor = new Color(0.2f, 0.2f, 0.2f, 1f);
    public Color textColor = Color.white;
    public Color mutedTextColor = new Color(0.78f, 0.78f, 0.78f, 1f);
    public Color completedTextColor = new Color(0.6f, 0.85f, 0.62f, 1f);

    [Header("Painel antigo (só se Use Journal Layout estiver desligado)")]
    public CanvasGroup canvasGroup;
    public TMP_Text sectionText;
    public TMP_Text titleText;
    public TMP_Text descriptionText;
    public TMP_Text overflowText;
    public QuestObjectiveRow[] objectiveRows;
    public GameObject panelRoot;
    public Button toggleButton;
    public TMP_Text toggleLabel;

    [Header("Visibilidade")]
    public bool hideInMenus = true;
    public bool hideDuringFade = true;
    public bool showLastCompletedQuest = true;

    private static QuestTrackerUI instance;
    private static bool collapsed;
    private static readonly HashSet<int> openActs = new HashSet<int>();
    private static int lastActiveAct = -1;

    private GameObject journalRoot;
    private CanvasGroup journalGroup;
    private GameObject panelObject;
    private RectTransform content;
    private ScrollRect scroll;
    private RectTransform headerChevron;
    private QuestSpin headerSpin;
    private static int lastToggledAct = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        collapsed = false;
        lastActiveAct = -1;
        openActs.Clear();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        if (useJournalLayout)
        {
            HideLegacy();
            BuildJournalUI();
        }
    }

    private void OnEnable()
    {
        QuestManager.OnChanged += Refresh;
        if (!useJournalLayout && toggleButton != null)
        {
            toggleButton.onClick.RemoveListener(ToggleCollapsed);
            toggleButton.onClick.AddListener(ToggleCollapsed);
        }
        Refresh();
        ApplyCollapsedState();
    }

    private void OnDisable()
    {
        QuestManager.OnChanged -= Refresh;
        if (toggleButton != null) toggleButton.onClick.RemoveListener(ToggleCollapsed);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        if (journalRoot != null) Destroy(journalRoot);
    }

    public void ToggleCollapsed()
    {
        collapsed = !collapsed;
        ApplyCollapsedState();
    }

    private void ApplyCollapsedState()
    {
        if (useJournalLayout)
        {
            if (panelObject != null) panelObject.SetActive(!collapsed);
            if (headerSpin != null) headerSpin.RotateTo(collapsed ? 0f : -90f);
            else if (headerChevron != null) headerChevron.localRotation = Quaternion.Euler(0f, 0f, collapsed ? 0f : -90f);
            return;
        }
        if (panelRoot != null) panelRoot.SetActive(!collapsed);
        if (toggleButton != null) toggleButton.gameObject.SetActive(!collapsed);
    }

    private void HideLegacy()
    {
        foreach (Transform child in transform) child.gameObject.SetActive(false);
        if (panelRoot != null) panelRoot.SetActive(false);
        if (toggleButton != null) toggleButton.gameObject.SetActive(false);
    }

    public void Refresh()
    {
        if (useJournalLayout)
        {
            RebuildJournal();
            return;
        }
        RefreshLegacy();
    }

    // ------------------------------------------------------------------
    //  PAINEL ANTIGO
    // ------------------------------------------------------------------
    private void RefreshLegacy()
    {
        var journal = QuestManager.Journal;
        QuestData quest = journal.ActiveQuest;
        bool allComplete = quest == null;
        if (quest == null && showLastCompletedQuest && journal.Quests.Count > 0)
            quest = journal.Quests[journal.Quests.Count - 1];
        if (sectionText != null) sectionText.text = allComplete ? "MISSÕES CONCLUÍDAS" : "MISSÃO ATUAL";
        if (!allComplete && quest != null && quest.actNumber > 0 && sectionText != null)
            sectionText.text = "ATO " + quest.actNumber;
        if (titleText != null) titleText.text = quest != null ? quest.title : "Nenhuma missão ativa";
        if (descriptionText != null) descriptionText.text = quest != null ? quest.description : "";
        int rowCount = objectiveRows != null ? objectiveRows.Length : 0;
        for (int i = 0; i < rowCount; i++)
        {
            if (objectiveRows[i] == null) continue;
            bool visible = quest != null && i < quest.objectives.Count;
            objectiveRows[i].gameObject.SetActive(visible);
            if (visible) objectiveRows[i].Display(quest.objectives[i], journal.GetCount(quest, quest.objectives[i]), allComplete);
        }
        if (overflowText != null)
        {
            int remaining = quest != null ? quest.objectives.Count - rowCount : 0;
            overflowText.text = remaining > 0 ? "+ " + remaining + " objetivo(s) nesta missão" : "";
        }
    }

    // ------------------------------------------------------------------
    //  NOVO VISUAL
    // ------------------------------------------------------------------
    private Sprite Pick(Sprite assigned, string resourceName, Sprite fallback)
    {
        if (assigned != null) return assigned;
        Sprite loaded = Resources.Load<Sprite>("UI/Quests/" + resourceName);
        return loaded != null ? loaded : fallback;
    }

    private void BuildJournalUI()
    {
        Sprite box = QuestUIArt.RoundedBox();
        headerBrush = Pick(headerBrush, "HeaderBrush", box);
        panelBrush = Pick(panelBrush, "PanelBrush", box);
        entryBrush = Pick(entryBrush, "EntryBrush", box);
        objectiveBrush = Pick(objectiveBrush, "ObjectiveBrush", box);
        chevronSprite = Pick(chevronSprite, "Chevron", QuestUIArt.Chevron());
        checkSprite = Pick(checkSprite, "Check", QuestUIArt.Check());
        bookSprite = Pick(bookSprite, "Book", QuestUIArt.Book());
        handleSprite = Pick(handleSprite, "Handle", QuestUIArt.Circle());

        journalRoot = new GameObject("QuestJournalUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        journalRoot.layer = LayerMask.NameToLayer("UI");
        DontDestroyOnLoad(journalRoot);

        Canvas canvas = journalRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;
        CanvasScaler scaler = journalRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(2880f, 1260f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        // O UIScaleNormalizer forca 1280x720 em todo canvas; o override mantem a escala do HUD (2880x1260)
        UICanvasScaleOverride scaleOverride = journalRoot.AddComponent<UICanvasScaleOverride>();
        scaleOverride.referenceResolution = new Vector2(2880f, 1260f);
        scaleOverride.match = 0.5f;
        scaler.matchWidthOrHeight = 0.5f;
        journalGroup = journalRoot.GetComponent<CanvasGroup>();

        BuildHeader(journalRoot.transform);
        BuildPanel(journalRoot.transform);
    }

    private void BuildHeader(Transform parent)
    {
        RectTransform rect = NewRect("Header", parent);
        PlaceTopLeft(rect, headerPosition, headerSize);
        Image bg = rect.gameObject.AddComponent<Image>();
        bg.sprite = headerBrush;
        bg.color = headerColor;
        bg.type = Image.Type.Simple;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(ToggleCollapsed);
        rect.gameObject.AddComponent<QuestClickFx>().Setup(bg, bg.color);

        RectTransform chevron = NewRect("Chevron", rect);
        SetMiddleLeft(chevron, 38f, 36f); // Setinha do cabeçalho reduzida (era 56)
        Image chevronImage = chevron.gameObject.AddComponent<Image>();
        chevronImage.sprite = chevronSprite;
        chevronImage.raycastTarget = false;
        headerChevron = chevron;
        headerSpin = chevron.gameObject.AddComponent<QuestSpin>();
        headerSpin.SnapTo(collapsed ? 0f : -90f);

        RectTransform book = NewRect("Book", rect);
        SetMiddleLeft(book, 118f, 70f);
        Image bookImage = book.gameObject.AddComponent<Image>();
        bookImage.sprite = bookSprite;
        bookImage.preserveAspect = true;
        bookImage.raycastTarget = false;

        TextMeshProUGUI label = NewText("Label", rect, "Missões", 58f, textColor, TextAlignmentOptions.Center);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(205f, 4f);
        label.rectTransform.offsetMax = new Vector2(-25f, -4f);
    }

    private void BuildPanel(Transform parent)
    {
        RectTransform rect = NewRect("Panel", parent);
        PlaceTopLeft(rect, panelPosition, panelSize);
        Image bg = rect.gameObject.AddComponent<Image>();
        bg.sprite = panelBrush;
        bg.color = panelColor;
        bg.type = Image.Type.Simple;
        panelObject = rect.gameObject;
        QuestClickFx popIn = panelObject.AddComponent<QuestClickFx>();
        popIn.Setup(null, Color.white);
        popIn.popOnEnable = true;

        RectTransform viewport = NewRect("Viewport", rect);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(48f, 62f);
        viewport.offsetMax = new Vector2(-96f, -62f);
        viewport.gameObject.AddComponent<RectMask2D>();
        Image viewportHit = viewport.gameObject.AddComponent<Image>();
        viewportHit.color = new Color(0f, 0f, 0f, 0f);

        content = NewRect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 14f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll = rect.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 70f;
        scroll.inertia = true;
        scroll.decelerationRate = 0.12f;

        // Trilho fino + bolinha
        RectTransform track = NewRect("ScrollTrack", rect);
        track.anchorMin = new Vector2(1f, 0f);
        track.anchorMax = new Vector2(1f, 1f);
        track.pivot = new Vector2(1f, 0.5f);
        track.sizeDelta = new Vector2(8f, -150f);
        track.anchoredPosition = new Vector2(-48f, 0f);
        Image trackImage = track.gameObject.AddComponent<Image>();
        trackImage.color = new Color(1f, 1f, 1f, 0.9f);

        RectTransform handle = NewRect("Handle", track);
        handle.anchorMin = new Vector2(0.5f, 0.5f);
        handle.anchorMax = new Vector2(0.5f, 0.5f);
        handle.pivot = new Vector2(0.5f, 0.5f);
        handle.sizeDelta = new Vector2(40f, 40f);
        Image handleImage = handle.gameObject.AddComponent<Image>();
        handleImage.sprite = handleSprite;
        handleImage.raycastTarget = false;

        QuestScrollBubble bubble = track.gameObject.AddComponent<QuestScrollBubble>();
        bubble.scroll = scroll;
        bubble.track = track;
        bubble.handle = handle;
    }

    private void RebuildJournal()
    {
        if (content == null) return;

        float keepPosition = scroll != null ? scroll.verticalNormalizedPosition : 1f;
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            GameObject child = content.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }

        QuestJournal journal = QuestManager.Journal;
        QuestData active = journal.ActiveQuest;

        List<int> acts = new List<int>();
        Dictionary<int, List<QuestData>> byAct = new Dictionary<int, List<QuestData>>();
        foreach (QuestData quest in journal.Quests)
        {
            if (quest == null) continue;
            // só mostra o que já foi concluído e a missão atual (sem spoiler das próximas)
            if (!journal.IsComplete(quest) && quest != active) continue;
            if (!byAct.ContainsKey(quest.actNumber))
            {
                byAct[quest.actNumber] = new List<QuestData>();
                acts.Add(quest.actNumber);
            }
            byAct[quest.actNumber].Add(quest);
        }
        acts.Sort();

        int activeAct = active != null ? active.actNumber : -1;
        if (activeAct != lastActiveAct)
        {
            lastActiveAct = activeAct;
            if (activeAct >= 0) openActs.Add(activeAct);
        }

        if (acts.Count == 0)
        {
            TextMeshProUGUI none = NewText("Vazio", content, "Nenhuma missão ativa.", 40f, mutedTextColor, TextAlignmentOptions.Left);
            AddLayout(none.gameObject, 60f);
        }

        foreach (int act in acts) BuildActEntry(act, byAct[act], journal);

        if (scroll != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            scroll.verticalNormalizedPosition = Mathf.Clamp01(keepPosition);
        }
    }

    private void BuildActEntry(int act, List<QuestData> quests, QuestJournal journal)
    {
        bool open = openActs.Contains(act);

        RectTransform entry = NewRect("Ato_" + act, content);
        VerticalLayoutGroup entryLayout = entry.gameObject.AddComponent<VerticalLayoutGroup>();
        entryLayout.spacing = 8f;
        entryLayout.childControlWidth = true;
        entryLayout.childControlHeight = true;
        entryLayout.childForceExpandWidth = true;
        entryLayout.childForceExpandHeight = false;

        // Título do ato (clicável)
        RectTransform head = NewRect("Titulo", entry);
        Image headImage = head.gameObject.AddComponent<Image>();
        headImage.sprite = entryBrush;
        headImage.color = tintBrushes ? entryColor : Color.white;
        Button headButton = head.gameObject.AddComponent<Button>();
        headButton.targetGraphic = headImage;
        headButton.transition = Selectable.Transition.None;
        int capturedAct = act;
        headButton.onClick.AddListener(() => ToggleAct(capturedAct));
        QuestClickFx headFx = head.gameObject.AddComponent<QuestClickFx>();
        headFx.Setup(headImage, headImage.color);
        if (act == lastToggledAct) headFx.StartPressed();
        AddLayout(head.gameObject, 88f);

        RectTransform arrow = NewRect("Seta", head);
        SetMiddleLeft(arrow, 26f, 30f); // Setinha do Ato reduzida (era 44)
        Image arrowImage = arrow.gameObject.AddComponent<Image>();
        arrowImage.sprite = chevronSprite;
        arrowImage.raycastTarget = false;
        arrow.localRotation = Quaternion.Euler(0f, 0f, open ? -90f : 0f);
        QuestSpin arrowSpin = arrow.gameObject.AddComponent<QuestSpin>();
        if (act == lastToggledAct)
        {
            arrowSpin.SnapTo(open ? 0f : -90f);
            arrowSpin.RotateTo(open ? -90f : 0f);
            lastToggledAct = -1;
        }
        else arrowSpin.SnapTo(open ? -90f : 0f);

        string title = act > 0 ? "Ato " + Roman(act) : "Missões";
        string actTitle = quests[0].actTitle;
        if (act > 0 && !string.IsNullOrWhiteSpace(actTitle)) title += " - " + actTitle;
        TextMeshProUGUI titleText2 = NewText("Texto", head, title, 48f, textColor, TextAlignmentOptions.Left);
        titleText2.rectTransform.anchorMin = Vector2.zero;
        titleText2.rectTransform.anchorMax = Vector2.one;
        titleText2.rectTransform.offsetMin = new Vector2(70f, 4f); // Puxei o texto um pouco pra esquerda (era 84)
        titleText2.rectTransform.offsetMax = new Vector2(-20f, -4f);
        titleText2.enableAutoSizing = true;
        titleText2.fontSizeMin = 28f;
        titleText2.fontSizeMax = 48f;
        titleText2.textWrappingMode = TextWrappingModes.NoWrap;
        titleText2.overflowMode = TextOverflowModes.Ellipsis;

        if (!open) return;

        RectTransform body = NewRect("Corpo", entry);
        VerticalLayoutGroup bodyLayout = body.gameObject.AddComponent<VerticalLayoutGroup>();
        bodyLayout.padding = new RectOffset(56, 6, 6, 18);
        bodyLayout.spacing = 6f;
        bodyLayout.childControlWidth = true;
        bodyLayout.childControlHeight = true;
        bodyLayout.childForceExpandWidth = true;
        bodyLayout.childForceExpandHeight = false;

        foreach (QuestData quest in quests)
        {
            bool done = journal.IsComplete(quest);
            Color questColor = done ? completedTextColor : textColor;

            TextMeshProUGUI questTitle = NewText("MissaoTitulo", body, "• " + quest.title, 40f, questColor, TextAlignmentOptions.TopLeft);
            questTitle.textWrappingMode = TextWrappingModes.Normal;

            if (!string.IsNullOrWhiteSpace(quest.description))
            {
                TextMeshProUGUI description = NewText("MissaoDescricao", body, quest.description, 30f, mutedTextColor, TextAlignmentOptions.TopLeft);
                description.textWrappingMode = TextWrappingModes.Normal;
            }

            foreach (QuestData.Objective objective in quest.objectives)
            {
                int count = journal.GetCount(quest, objective);
                bool objectiveDone = done || count >= objective.RequiredAmount;
                BuildObjectiveRow(body, objective, count, objectiveDone);
            }

            AddLayout(NewRect("Espaco", body).gameObject, 10f);
        }
    }

    private void BuildObjectiveRow(Transform parent, QuestData.Objective objective, int count, bool done)
    {
        RectTransform row = NewRect("Objetivo", parent);
        Image bg = row.gameObject.AddComponent<Image>();
        bg.sprite = objectiveBrush;
        bg.color = tintBrushes ? objectiveColor : Color.white;
        bg.raycastTarget = false;
        AddLayout(row.gameObject, 60f);

        TextMeshProUGUI label = NewText("Texto", row, objective.description, 32f, done ? completedTextColor : textColor, TextAlignmentOptions.Left);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(24f, 2f);
        label.rectTransform.offsetMax = new Vector2(-96f, -2f);
        label.enableAutoSizing = true;
        label.fontSizeMin = 20f;
        label.fontSizeMax = 32f;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;

        if (done)
        {
            RectTransform mark = NewRect("Check", row);
            mark.anchorMin = new Vector2(1f, 0.5f);
            mark.anchorMax = new Vector2(1f, 0.5f);
            mark.pivot = new Vector2(1f, 0.5f);
            mark.sizeDelta = new Vector2(46f, 46f);
            mark.anchoredPosition = new Vector2(-22f, 0f);
            Image markImage = mark.gameObject.AddComponent<Image>();
            markImage.sprite = checkSprite;
            markImage.raycastTarget = false;
        }
        else
        {
            TextMeshProUGUI progress = NewText("Progresso", row, count + "/" + objective.RequiredAmount, 32f, textColor, TextAlignmentOptions.Right);
            progress.rectTransform.anchorMin = new Vector2(1f, 0f);
            progress.rectTransform.anchorMax = new Vector2(1f, 1f);
            progress.rectTransform.pivot = new Vector2(1f, 0.5f);
            progress.rectTransform.sizeDelta = new Vector2(100f, 0f);
            progress.rectTransform.anchoredPosition = new Vector2(-22f, 0f);
        }
    }

    private static string Roman(int number)
    {
        string[] symbols = { "M", "CM", "D", "CD", "C", "XC", "L", "XL", "X", "IX", "V", "IV", "I" };
        int[] values = { 1000, 900, 500, 400, 100, 90, 50, 40, 10, 9, 5, 4, 1 };
        var result = new System.Text.StringBuilder();
        for (int i = 0; i < values.Length; i++)
            while (number >= values[i]) { result.Append(symbols[i]); number -= values[i]; }
        return result.ToString();
    }

    private void ToggleAct(int act)
    {
        if (!openActs.Add(act)) openActs.Remove(act);
        lastToggledAct = act;
        RebuildJournal();
    }

    // ------------------------------------------------------------------
    //  AJUDANTES
    // ------------------------------------------------------------------
    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions alignment)
    {
        RectTransform rect = NewRect(name, parent);
        TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        if (font != null) tmp.font = font;
        return tmp;
    }

    private static void AddLayout(GameObject target, float height)
    {
        LayoutElement element = target.GetComponent<LayoutElement>();
        if (element == null) element = target.AddComponent<LayoutElement>();
        element.minHeight = height;
        element.preferredHeight = height;
    }

    private static void PlaceTopLeft(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(position.x, -position.y);
        rect.sizeDelta = size;
    }

    private static void SetMiddleLeft(RectTransform rect, float x, float size)
    {
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(x, 0f);
        rect.sizeDelta = new Vector2(size, size);
    }

    private void LateUpdate()
    {
        bool hidden = SceneManager.GetActiveScene().name == SaveManager.MenuSceneName || GameOverManager.IsGameOver;
        if (hideInMenus) hidden |= PauseManager.IsPaused || InventoryUI.IsOpen || CraftingNpc.IsMenuOpen || StorageChest.IsChestOpen;
        if (!hidden && !KeyBindings.IsRebinding && KeyBindings.GetDown(GameAction.QuestJournal)) ToggleCollapsed();
        if (hideDuringFade && FadeManager.Instance != null && FadeManager.Instance.fadeImage != null)
            hidden |= FadeManager.Instance.fadeImage.color.a > 0.9f;

        float alpha = hidden ? 0f : 1f;
        if (journalGroup != null)
        {
            journalGroup.alpha = alpha;
            journalGroup.blocksRaycasts = !hidden;
            journalGroup.interactable = !hidden;
        }
        if (canvasGroup != null)
        {
            canvasGroup.alpha = useJournalLayout ? 0f : alpha;
            canvasGroup.blocksRaycasts = !useJournalLayout;
            canvasGroup.interactable = !useJournalLayout;
        }
    }
}

/// <summary>Bolinha que acompanha a rolagem e pode ser arrastada com o mouse.</summary>
internal sealed class QuestScrollBubble : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    public ScrollRect scroll;
    public RectTransform track;
    public RectTransform handle;

    private Image trackImage;
    private Image handleImage;

    private void Awake()
    {
        trackImage = GetComponent<Image>();
        if (handle != null) handleImage = handle.GetComponent<Image>();
    }

    private void LateUpdate()
    {
        if (scroll == null || track == null || handle == null || scroll.content == null || scroll.viewport == null) return;

        if (trackImage == null) trackImage = GetComponent<Image>();
        if (handleImage == null) handleImage = handle.GetComponent<Image>();

        bool scrollable = scroll.content.rect.height > scroll.viewport.rect.height + 1f;
        if (trackImage != null) trackImage.enabled = scrollable;
        if (handleImage != null) handleImage.enabled = scrollable;
        if (!scrollable) return;

        float half = Mathf.Max(0f, track.rect.height * 0.5f - handle.rect.height * 0.5f);
        handle.anchoredPosition = new Vector2(0f, Mathf.Lerp(-half, half, scroll.verticalNormalizedPosition));
    }

    public void OnPointerDown(PointerEventData eventData) { Move(eventData); }
    public void OnDrag(PointerEventData eventData) { Move(eventData); }

    private void Move(PointerEventData eventData)
    {
        if (scroll == null || track == null) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, eventData.position, eventData.pressEventCamera, out Vector2 local)) return;

        float half = Mathf.Max(1f, track.rect.height * 0.5f - handle.rect.height * 0.5f);
        float t = Mathf.InverseLerp(-half, half, local.y);
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = Mathf.Clamp01(t);
    }
}

/// <summary>Sprites desenhados por código, usados quando você ainda não arrastou os seus.</summary>
internal static class QuestUIArt
{
    private static Sprite box, chevron, check, book, circle;

    public static Sprite RoundedBox()
    {
        if (box != null) return box;
        const int size = 48;
        const float radius = 14f;
        Texture2D tex = NewTexture(size);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x + 0.5f - half) - (half - radius);
                float py = Mathf.Abs(y + 0.5f - half) - (half - radius);
                float outside = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude;
                float d = outside + Mathf.Min(Mathf.Max(px, py), 0f) - radius;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d)));
            }
        tex.Apply();
        box = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(16f, 16f, 16f, 16f));
        return box;
    }

    public static Sprite Circle()
    {
        if (circle != null) return circle;
        const int size = 64;
        Texture2D tex = NewTexture(size);
        float r = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d)));
            }
        tex.Apply();
        circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return circle;
    }

    // Seta apontando para a direita
    public static Sprite Chevron()
    {
        if (chevron != null) return chevron;
        chevron = Strokes(64, 10f, new[] { new Vector2(20, 10), new Vector2(46, 32), new Vector2(20, 54) });
        return chevron;
    }

    public static Sprite Check()
    {
        if (check != null) return check;
        check = Strokes(64, 9f, new[] { new Vector2(8, 34), new Vector2(24, 16), new Vector2(56, 50) });
        return check;
    }

    public static Sprite Book()
    {
        if (book != null) return book;
        book = Strokes(64, 4.5f,
            new[] { new Vector2(6, 12), new Vector2(32, 8), new Vector2(58, 12), new Vector2(58, 52), new Vector2(32, 48), new Vector2(6, 52), new Vector2(6, 12) },
            new[] { new Vector2(32, 8), new Vector2(32, 48) },
            new[] { new Vector2(12, 24), new Vector2(26, 26) },
            new[] { new Vector2(12, 34), new Vector2(26, 36) },
            new[] { new Vector2(38, 26), new Vector2(52, 24) },
            new[] { new Vector2(38, 36), new Vector2(52, 34) });
        return book;
    }

    private static Texture2D NewTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        return tex;
    }

    private static Sprite Strokes(int size, float thickness, params Vector2[][] lines)
    {
        Texture2D tex = NewTexture(size);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float best = float.MaxValue;
                foreach (Vector2[] line in lines)
                    for (int i = 0; i + 1 < line.Length; i++)
                        best = Mathf.Min(best, DistanceToSegment(p, line[i], line[i + 1]));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(thickness * 0.5f - best + 0.5f)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
        return Vector2.Distance(p, a + ab * t);
    }
}

/// <summary>
/// Efeito de clique com mola: ao apertar encolhe e clareia, ao soltar volta com um "quique".
/// No hover cresce um pouquinho. Usa tempo sem escala (funciona com o jogo pausado).
/// </summary>
internal sealed class QuestClickFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
{
    public bool popOnEnable;
    public float pressedScale = 0.93f;
    public float hoverScale = 1.025f;
    public float popStartScale = 0.94f;

    private Image target;
    private Color baseColor = Color.white;
    private bool pressed, hovered;
    private float scale = 1f, velocity;
    private float flash; // 0..1, clareia a cor

    public void Setup(Image image, Color color)
    {
        target = image;
        baseColor = color;
    }

    /// <summary>Começa já "apertado" e solta com mola (continuidade quando o item é recriado).</summary>
    public void StartPressed()
    {
        scale = pressedScale;
        velocity = 0f;
        flash = 1f;
        ApplyVisual();
    }

    void OnEnable()
    {
        pressed = hovered = false;
        if (popOnEnable)
        {
            scale = popStartScale;
            velocity = 0f;
        }
        ApplyVisual();
    }

    public void OnPointerDown(PointerEventData e) { pressed = true; flash = 1f; }

    public void OnPointerUp(PointerEventData e)
    {
        if (pressed) velocity += 2.2f; // impulso que dá o quique
        pressed = false;
    }

    public void OnPointerEnter(PointerEventData e) { hovered = true; }
    public void OnPointerExit(PointerEventData e) { hovered = false; pressed = false; }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float goal = pressed ? pressedScale : (hovered ? hoverScale : 1f);

        velocity += (goal - scale) * 700f * dt;
        velocity *= Mathf.Exp(-15f * dt);
        scale += velocity * dt;

        float flashGoal = pressed ? 1f : (hovered ? 0.35f : 0f);
        flash = Mathf.MoveTowards(flash, flashGoal, dt * (pressed ? 14f : 4f));

        ApplyVisual();
    }

    private void ApplyVisual()
    {
        transform.localScale = new Vector3(scale, scale, 1f);
        if (target != null)
            target.color = Color.Lerp(baseColor, Color.Lerp(baseColor, Color.white, 0.35f), flash);
    }

    void OnDisable()
    {
        transform.localScale = Vector3.one;
        if (target != null) target.color = baseColor;
    }
}

/// <summary>Gira suavemente um RectTransform até um ângulo (seta das sanfonas).</summary>
internal sealed class QuestSpin : MonoBehaviour
{
    private float angle, goal;

    public void SnapTo(float z)
    {
        angle = goal = z;
        transform.localRotation = Quaternion.Euler(0f, 0f, z);
    }

    public void RotateTo(float z) { goal = z; }

    void Update()
    {
        if (Mathf.Approximately(angle, goal)) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        angle = Mathf.Lerp(angle, goal, 1f - Mathf.Exp(-18f * dt));
        if (Mathf.Abs(angle - goal) < 0.1f) angle = goal;
        transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}
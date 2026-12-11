using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Diário visual de missões. Lê o QuestJournal existente e não altera regras nem salvamentos.
/// A interface é criada em runtime para não exigir reconstrução manual das cenas.
/// </summary>
[DisallowMultipleComponent]
public sealed class QuestJournalOverlay : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private static readonly Color White = Color.white;
    private static readonly Color Muted = Color.white;
    private static readonly Color PanelBlack = new Color(0.015f, 0.015f, 0.016f, 0.94f);
    private static readonly Color RowBlack = new Color(0.12f, 0.12f, 0.13f, 0.96f);

    private GameObject overlay;
    private CanvasGroup overlayCanvasGroup;
    private RectTransform missionListContent;
    private RectTransform objectiveListContent;
    private TMP_Text detailTitle;
    private TMP_Text detailDescription;
    private TMP_Text detailStatus;
    private Sprite dialogueBrush;
    private Sprite optionBrush;
    private int selectedIndex = -1;
    private readonly List<GameObject> missionRows = new List<GameObject>();
    private readonly List<GameObject> objectiveRows = new List<GameObject>();
    private CursorLockMode previousCursorLock;

    private void Awake()
    {
        dialogueBrush = Resources.Load<Sprite>("UI/Crafting/DialogueBrush");
        optionBrush = Resources.Load<Sprite>("UI/Crafting/OptionBrush");
        BuildInterface();
        overlayCanvasGroup = overlay.AddComponent<CanvasGroup>();
        overlay.SetActive(true);
        bodyExpanded = false;
        bodyRoot.gameObject.SetActive(false);
        frameRoot.sizeDelta = new Vector2(430f, 82f);
        headerLabel.text = "›   Missões";
    }

    private void OnEnable()
    {
        QuestManager.OnChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        QuestManager.OnChanged -= Refresh;
        if (IsOpen) Close();
    }

    private void Update()
    {
        // O inventário fica visualmente acima do diário, mas o diário continua aberto.
        bool coveredByInventory = InventoryUI.IsOpen;
        if (overlayCanvasGroup != null)
        {
            overlayCanvasGroup.alpha = coveredByInventory ? 0f : 1f;
            overlayCanvasGroup.interactable = !coveredByInventory;
            overlayCanvasGroup.blocksRaycasts = !coveredByInventory;
        }
        if (coveredByInventory || PauseManager.IsPaused) return;

        if (KeyBindings.IsRebinding || KeyBindings.RebindEndedThisFrame) return;
        if (!KeyBindings.GetDown(GameAction.QuestJournal)) return;

        if (IsOpen) Close();
        else Open();
    }

    private void OnDestroy()
    {
        if (IsOpen) Close();
    }

    private RectTransform frameRoot;
    private RectTransform bodyRoot;
    private Button headerToggle;
    private TMP_Text headerLabel;
    private bool bodyExpanded = true;

    private void BuildInterface()
    {
        // O overlay ocupa a área do Canvas, mas não desenha fundo nem bloqueia o resto da tela.
        overlay = CreateUIObject("QuestJournalOverlay", transform, Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero).gameObject;

        frameRoot = CreateUIObject("JournalFrame", overlay.transform,
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(430f, 500f));
        frameRoot.anchoredPosition = new Vector2(28f, -350f);
        // Sem moldura/contorno: o conteúdo visual é formado apenas pelas faixas de pincel.

        RectTransform header = CreateUIObject("JournalHeader", frameRoot,
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(410f, 68f));
        header.anchoredPosition = new Vector2(10f, -8f);
        Image headerImage = header.gameObject.AddComponent<Image>();
        headerImage.sprite = dialogueBrush != null ? dialogueBrush : optionBrush;
        headerImage.color = Color.black;
        headerImage.type = Image.Type.Simple;
        headerImage.preserveAspect = false;
        headerImage.raycastTarget = true;

        headerToggle = header.gameObject.AddComponent<Button>();
        headerToggle.targetGraphic = headerImage;
        headerToggle.transition = Selectable.Transition.None;
        headerToggle.onClick.AddListener(ToggleBody);

        headerLabel = CreateText("HeaderText", header, "⌄   ▤   Missões",
            new Vector2(24f, -2f), new Vector2(360f, 62f), 31f, White, FontStyles.Bold);
        headerLabel.alignment = TextAlignmentOptions.MidlineLeft;

        // Feedback visual enquanto o jogador mantém o botão do cabeçalho pressionado.
        RectTransform pressedShadeRect = CreateUIObject("PressedShade", header,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero);
        Image pressedShade = pressedShadeRect.gameObject.AddComponent<Image>();
        pressedShade.color = new Color(0f, 0f, 0f, 0.32f);
        pressedShade.raycastTarget = false;
        pressedShadeRect.gameObject.SetActive(false);

        EventTrigger pressFeedback = header.gameObject.AddComponent<EventTrigger>();
        pressFeedback.triggers = new List<EventTrigger.Entry>();
        EventTrigger.Entry pointerDown = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
        pointerDown.callback.AddListener((data) =>
        {
            header.localScale = new Vector3(0.975f, 0.975f, 1f);
            pressedShadeRect.gameObject.SetActive(true);
        });
        pressFeedback.triggers.Add(pointerDown);

        UnityEngine.Events.UnityAction<BaseEventData> releaseFeedback = (data) =>
        {
            header.localScale = Vector3.one;
            pressedShadeRect.gameObject.SetActive(false);
        };
        EventTrigger.Entry pointerUp = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
        pointerUp.callback.AddListener(releaseFeedback);
        pressFeedback.triggers.Add(pointerUp);
        EventTrigger.Entry pointerExit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        pointerExit.callback.AddListener(releaseFeedback);
        pressFeedback.triggers.Add(pointerExit);

        bodyRoot = CreateUIObject("JournalBody", frameRoot,
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(400f, 410f));
        bodyRoot.anchoredPosition = new Vector2(15f, -82f);

        ScrollRect missionScroll = CreateScrollView("MissionScroll", bodyRoot,
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            Vector2.zero, new Vector2(395f, 405f), out missionListContent);
        missionScroll.scrollSensitivity = 35f;
        objectiveListContent = missionListContent;
        bodyExpanded = false;
        bodyRoot.gameObject.SetActive(false);
        frameRoot.sizeDelta = new Vector2(430f, 82f);
    }

    private void ToggleBody()
    {
        if (bodyExpanded || IsOpen) Close();
        else Open();
    }

    private void SetBodyExpanded(bool expanded)
    {
        bodyExpanded = expanded;
        if (bodyRoot != null) bodyRoot.gameObject.SetActive(expanded);
        if (headerLabel != null) headerLabel.text = (expanded ? "⌄" : "›") + "   Missões";
        if (frameRoot != null) frameRoot.sizeDelta = new Vector2(430f, expanded ? 500f : 82f);
    }

    public void ToggleFromHUD()
    {
        if (IsOpen) Close();
        else Open();
    }

    private void Open()
    {
        if (PauseManager.IsPaused || GameOverManager.IsGameOver ||
            SceneManager.GetActiveScene().name == SaveManager.MenuSceneName ||
            InventoryUI.IsOpen || WalkieTalkieUI.IsOpen || CraftingNpc.IsMenuOpen ||
            StorageChest.IsChestOpen || PlayerMovement.ControlsLocked) return;

        previousCursorLock = Cursor.lockState;
        IsOpen = true;
        SetBodyExpanded(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        overlay.SetActive(true);
        Refresh();
        overlay.transform.SetAsLastSibling();
    }

    private void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        SetBodyExpanded(false);
        if (!PauseManager.IsPaused)
        {
            Cursor.lockState = previousCursorLock;
            Cursor.visible = true;
        }
    }

    private void Refresh()
    {
        if (missionListContent == null || objectiveListContent == null) return;
        QuestJournal journal = QuestManager.Journal;
        if (journal.Quests.Count == 0)
        {
            selectedIndex = -1;
            RenderMissionList(journal);
            return;
        }

        if (selectedIndex < 0 || selectedIndex >= journal.Quests.Count)
        {
            QuestData active = journal.ActiveQuest;
            selectedIndex = active != null ? IndexOf(journal, active) : journal.Quests.Count - 1;
        }
        RenderMissionList(journal);
    }

    private int IndexOf(QuestJournal journal, QuestData quest)
    {
        for (int i = 0; i < journal.Quests.Count; i++)
            if (journal.Quests[i] == quest) return i;
        return 0;
    }

    private void RenderMissionList(QuestJournal journal)
    {
        ClearRows(missionRows, missionListContent);
        ClearRows(objectiveRows, missionListContent);

        if (journal.Quests.Count == 0)
        {
            RectTransform emptyRow = CreateUIObject("EmptyMissions", missionListContent,
                Vector2.zero, Vector2.one, new Vector2(0f, 1f), new Vector2(0f, 54f));
            LayoutElement emptyLayout = emptyRow.gameObject.AddComponent<LayoutElement>();
            emptyLayout.preferredHeight = 54f;
            TMP_Text emptyText = CreateText("EmptyText", emptyRow, "Nenhuma missão disponível",
                new Vector2(10f, -4f), new Vector2(360f, 48f), 20f, Muted, FontStyles.Normal);
            emptyText.alignment = TextAlignmentOptions.MidlineLeft;
            missionRows.Add(emptyRow.gameObject);
            return;
        }

        for (int i = 0; i < journal.Quests.Count; i++)
        {
            int index = i;
            QuestData quest = journal.Quests[i];
            bool complete = journal.IsComplete(quest);
            bool selected = i == selectedIndex;
            string prefix = selected ? "⌄  " : "›  ";
            string suffix = complete ? "   ✓" : "";
            Button row = CreateButton("Mission_" + i, missionListContent,
                prefix + quest.title + suffix, new Vector2(0f, 1f), Vector2.one,
                Vector2.zero, new Vector2(0f, 48f));
            LayoutElement layout = row.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 48f;
            layout.minHeight = 48f;
            TMP_Text label = row.GetComponentInChildren<TMP_Text>();
            label.fontSize = 22f;
            label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.margin = new Vector4(18f, 0f, 10f, 0f);
            row.transition = Selectable.Transition.None;
            row.onClick.AddListener(() =>
            {
                selectedIndex = index;
                Refresh();
            });
            missionRows.Add(row.gameObject);

            // O detalhe da missão selecionada fica logo abaixo dela, como na referência.
            if (selected)
                RenderDetails(quest, journal);
        }
    }

    private void RenderDetails(QuestData quest, QuestJournal journal)
    {
        bool complete = journal.IsComplete(quest);

        RectTransform descriptionRow = CreateUIObject("MissionDescriptionRow", missionListContent,
            Vector2.zero, Vector2.one, new Vector2(0f, 1f), new Vector2(0f, 64f));
        LayoutElement descriptionLayout = descriptionRow.gameObject.AddComponent<LayoutElement>();
        descriptionLayout.preferredHeight = 64f;
        TMP_Text description = CreateText("MissionDescription", descriptionRow,
            "•  " + quest.title + (string.IsNullOrWhiteSpace(quest.description) ? "" : "\n   " + quest.description),
            new Vector2(26f, -3f), new Vector2(345f, 60f), 16f, White, FontStyles.Normal);
        description.alignment = TextAlignmentOptions.TopLeft;
        description.margin = new Vector4(0f, 2f, 0f, 0f);
        objectiveRows.Add(descriptionRow.gameObject);

        foreach (QuestData.Objective objective in quest.objectives)
        {
            int count = journal.GetCount(quest, objective);
            bool objectiveComplete = complete || count >= objective.RequiredAmount;
            RectTransform row = CreateUIObject("Objective_" + objective.id, missionListContent,
                Vector2.zero, Vector2.one, new Vector2(0f, 1f), new Vector2(0f, 40f));
            LayoutElement layout = row.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 40f;
            layout.minHeight = 40f;
            Image background = row.gameObject.AddComponent<Image>();
            background.sprite = optionBrush;
            background.color = Color.black;
            background.raycastTarget = false;

            string progress = objectiveComplete ? "✓" : count + "/" + objective.RequiredAmount;
            TMP_Text objectiveText = CreateText("ObjectiveDescription", row,
                objective.description + "     " + progress,
                new Vector2(12f, -1f), new Vector2(350f, 38f), 16f,
                objectiveComplete ? new Color(0.77f, 0.81f, 0.77f, 1f) : White,
                FontStyles.Normal);
            objectiveText.alignment = TextAlignmentOptions.MidlineLeft;
            objectiveText.margin = new Vector4(0f, 0f, 0f, 0f);
            objectiveRows.Add(row.gameObject);
        }
    }

    private void ClearRows(List<GameObject> rows, RectTransform parent)
    {
        for (int i = 0; i < rows.Count; i++)
            if (rows[i] != null) Destroy(rows[i]);
        rows.Clear();
    }

    private ScrollRect CreateScrollView(string name, Transform parent, Vector2 anchorMin,
        Vector2 anchorMax, Vector2 position, Vector2 size, out RectTransform content)
    {
        RectTransform root = CreateUIObject(name, parent, anchorMin, anchorMax,
            new Vector2(0f, 1f), size);
        root.anchoredPosition = position;
        ScrollRect scroll = root.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        RectTransform viewport = CreateUIObject("Viewport", root, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero);
        Image viewportImage = viewport.gameObject.AddComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.015f);
        viewportImage.raycastTarget = true;
        Mask mask = viewport.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        content = CreateUIObject("Content", viewport, new Vector2(0f, 1f), Vector2.one,
            new Vector2(0f, 1f), new Vector2(0f, 0f));
        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 7f;
        layout.padding = new RectOffset(4, 8, 2, 8);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport;
        scroll.content = content;
        return scroll;
    }
    private Button CreateButton(string name, Transform parent, string text,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
    {
        // Cada faixa ocupa toda a largura útil do painel; a área clicável não fica deslocada.
        RectTransform rect = CreateUIObject(name, parent, new Vector2(0f, 1f),
            new Vector2(1f, 1f), new Vector2(0.5f, 1f), size);
        rect.anchoredPosition = position;
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = optionBrush;
        image.color = Color.black;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;
        image.raycastTarget = true;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
        colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
        colors.selectedColor = Color.white;
        button.colors = colors;

        TMP_Text label = CreateText("Label", rect, text,
            new Vector2(0f, 0f), Vector2.zero, 23f, White, FontStyles.Normal);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        label.rectTransform.offsetMin = new Vector2(16f, 0f);
        label.rectTransform.offsetMax = new Vector2(-12f, 0f);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        return button;
    }

    private TMP_Text CreateText(string name, Transform parent, string value,
        Vector2 position, Vector2 size, float fontSize, Color color, FontStyles style)
    {
        RectTransform rect = CreateUIObject(name, parent, new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(0f, 1f), size);
        rect.anchoredPosition = position;
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.fontStyle = style;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private RectTransform CreateUIObject(string name, Transform parent, Vector2 anchorMin,
        Vector2 anchorMax, Vector2 pivot, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.sizeDelta = size;
        return rect;
    }
}

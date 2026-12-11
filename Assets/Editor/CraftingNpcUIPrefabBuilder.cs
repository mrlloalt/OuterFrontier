using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class CraftingNpcUIPrefabBuilder
{
    private const string PrefabPath = "Assets/Resources/UI/CraftingNpcUI.prefab";
    private const string DialoguePrefabPath = "Assets/Resources/UI/AdultAutomaticDialogue.prefab";
    private const string AdultDialogueCatalogPath = "Assets/Resources/AdultDialogueCatalog.asset";

    static CraftingNpcUIPrefabBuilder()
    {
        EditorApplication.delayCall += EnsurePrefabExists;
    }

    [MenuItem("Tools/Crafting NPC/Create UI Prefab (if missing)")]
    public static void EnsurePrefabExists()
    {
        if (File.Exists(PrefabPath))
        {
            EnsureRecipeScrollStructure();
            EnsureEditableAdultPanels();
            EnsureAutomaticDialoguePrefab();
            EnsureAdultDialogueCatalog();
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
        GameObject root = CreateCanvas();
        try
        {
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            Debug.Log("Prefab de UI do NPC criado em " + PrefabPath + ". Ele pode ser editado normalmente na janela Prefab.");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
        EnsureRecipeScrollStructure();
        EnsureEditableAdultPanels();
        EnsureAutomaticDialoguePrefab();
        EnsureAdultDialogueCatalog();
    }

    private static void EnsureAdultDialogueCatalog()
    {
        if (AssetDatabase.LoadAssetAtPath<AdultDialogueCatalog>(AdultDialogueCatalogPath) != null)
            return;

        AdultDialogueCatalog catalog = ScriptableObject.CreateInstance<AdultDialogueCatalog>();
        catalog.conversationLines.AddRange(new[]
        {
            "Ainda me custa acreditar que conseguimos sobreviver à queda. Obrigado por voltar.",
            "Você está ficando mais forte. Só não se esqueça de descansar quando puder.",
            "Às vezes, lembrar de quem ainda está conosco ajuda a seguir em frente.",
            "Eu guardo algumas histórias para quando você tiver tempo de ouvir.",
            "Cada pequena conquista conta. Continue procurando um caminho para casa."
        });
        catalog.topics.AddRange(new[]
        {
            Topic(AdultQuestionTopic.Planet, "O planeta", "O clima muda depressa e a escuridão torna a exploração perigosa. Recolha recursos enquanto for seguro."),
            Topic(AdultQuestionTopic.Creature, "A criatura", "Ela é perigosa quando encontra alguém. Evite o confronto, use os esconderijos e observe as pistas sobre suas fraquezas."),
            Topic(AdultQuestionTopic.Survivors, "Os sobreviventes", "Não sabemos o que aconteceu com todos depois da queda. Cada pista que você encontrar pode nos aproximar deles."),
            Topic(AdultQuestionTopic.Ship, "A nave", "A nave foi danificada na queda. O comunicador pode nos ajudar a descobrir se ainda existe alguém para responder."),
            Topic(AdultQuestionTopic.Bunkers, "Os bunkers", "Os bunkers guardam equipamentos e pistas. O módulo de energia pode ser a chave para acessar outras instalações.")
        });
        catalog.milestones.AddRange(new[]
        {
            Milestone(AdultStoryMilestone.SouthBunkerDiscovered, "O Bunker Sul pode guardar pistas sobre o que aconteceu aqui. Procure registros e equipamentos."),
            Milestone(AdultStoryMilestone.PowerModuleFound, "Com esse módulo de energia, talvez consigamos abrir o acesso ao Bunker Norte."),
            Milestone(AdultStoryMilestone.CommunicatorPartsCollected, "Já temos peças para o comunicador. Ainda faltam: {missing}.", "Já temos tudo para montar o comunicador. Fale comigo para prepará-lo."),
            Milestone(AdultStoryMilestone.FinalStageApproached, "A criatura está perto. Evite enfrentá-la sem preparo e procure um lugar seguro para se esconder.")
        });
        Directory.CreateDirectory(Path.GetDirectoryName(AdultDialogueCatalogPath));
        AssetDatabase.CreateAsset(catalog, AdultDialogueCatalogPath);
        AssetDatabase.SaveAssets();
    }

    private static AdultDialogueCatalog.TopicEntry Topic(AdultQuestionTopic topic, string title, string dialogue)
    {
        return new AdultDialogueCatalog.TopicEntry { topic = topic, title = title, dialogue = dialogue };
    }

    private static AdultDialogueCatalog.MilestoneEntry Milestone(AdultStoryMilestone milestone, string dialogue, string completeDialogue = "")
    {
        return new AdultDialogueCatalog.MilestoneEntry
        {
            milestone = milestone,
            dialogue = dialogue,
            dialogueWhenComplete = completeDialogue
        };
    }

    private static void EnsureRecipeScrollStructure()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Transform recipes = root.transform.Find("Panel/Screens/RecipesPanel");
            if (recipes == null) return;
            Transform viewport = recipes.Find("RecipeViewport");
            if (viewport == null)
            {
                GameObject viewportObject = new GameObject("RecipeViewport", typeof(RectTransform), typeof(RectMask2D));
                viewport = viewportObject.transform;
                viewport.SetParent(recipes, false);
                RectTransform rect = viewportObject.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 1f); rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 1f); rect.anchoredPosition = new Vector2(0f, -145f);
                rect.sizeDelta = new Vector2(640f, 350f);
            }
            Transform content = viewport.Find("RecipeContent");
            if (content == null)
            {
                GameObject contentObject = new GameObject("RecipeContent", typeof(RectTransform));
                content = contentObject.transform; content.SetParent(viewport, false);
                RectTransform rect = contentObject.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0f, 1f); rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0.5f, 1f); rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = Vector2.zero;
            }
            VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
            if (layout == null)
            {
                layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.spacing = 5f; layout.childAlignment = TextAnchor.UpperCenter;
                layout.childControlWidth = true; layout.childControlHeight = false;
                layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            }
            ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
            if (fitter == null)
            {
                fitter = content.gameObject.AddComponent<ContentSizeFitter>();
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
            Transform template = recipes.Find("RecipeButton_0");
            if (template != null)
            {
                template.SetParent(content, false);
                LayoutElement element = template.GetComponent<LayoutElement>();
                if (element == null)
                {
                    element = template.gameObject.AddComponent<LayoutElement>();
                    element.preferredHeight = template.GetComponent<RectTransform>().sizeDelta.y > 0f
                        ? template.GetComponent<RectTransform>().sizeDelta.y : 46f;
                }
                template.gameObject.SetActive(false);
            }
            for (int i = recipes.childCount - 1; i >= 0; i--)
            {
                Transform child = recipes.GetChild(i);
                if (child.name.StartsWith("RecipeButton_") && child != template)
                    child.gameObject.SetActive(false);
            }
            ScrollRect scroll = recipes.GetComponent<ScrollRect>();
            if (scroll == null)
            {
                scroll = recipes.gameObject.AddComponent<ScrollRect>();
                scroll.horizontal = false; scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Clamped; scroll.inertia = false;
            }
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = content.GetComponent<RectTransform>();
            EditorUtility.SetDirty(root);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void EnsureEditableAdultPanels()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Transform panel = root.transform.Find("Panel");
            Transform home = root.transform.Find("Panel/Screens/HomePanel");
            Transform recipes = root.transform.Find("Panel/Screens/RecipesPanel");
            Transform details = root.transform.Find("Panel/Screens/RecipeDetailsPanel");
            if (panel == null || home == null || recipes == null || details == null) return;

            CraftingNpcUIReferences references = root.GetComponent<CraftingNpcUIReferences>();
            if (references == null)
                references = root.AddComponent<CraftingNpcUIReferences>();

            Button craftButton = home.Find("CraftButton")?.GetComponent<Button>();
            Button exitButton = home.Find("ExitButton")?.GetComponent<Button>();
            if (craftButton == null || exitButton == null) return;

            Button foodButton = FindOrCreateHomeButton(home, craftButton, "ShareFoodButton", "Dividir comida", -250f);
            Button talkButton = FindOrCreateHomeButton(home, craftButton, "TalkButton", "Conversar", -322f);
            Button questionsButton = FindOrCreateHomeButton(home, craftButton, "QuestionsButton", "Perguntar", -394f);
            ConfigureConversationLayout(panel, craftButton, foodButton, talkButton, questionsButton, exitButton);

            Transform viewport = details.Find("DetailViewport");
            TextMeshProUGUI detailText = details.Find("DetailViewport/Ingredients")?.GetComponent<TextMeshProUGUI>()
                ?? details.Find("Ingredients")?.GetComponent<TextMeshProUGUI>();
            if (viewport == null && detailText != null)
                viewport = CreateDetailsViewport(details, detailText);

            Button recipeTemplate = recipes.Find("RecipeViewport/RecipeContent/RecipeButton_0")?.GetComponent<Button>();
            Transform recipeContent = recipes.Find("RecipeViewport/RecipeContent");
            ScrollRect recipeScroll = recipes.GetComponent<ScrollRect>();
            ScrollRect detailScroll = viewport != null ? viewport.GetComponent<ScrollRect>() : null;
            references.homePanel = home.gameObject;
            references.recipesPanel = recipes.gameObject;
            references.recipeDetailsPanel = details.gameObject;
            references.messageText = panel.Find("Message")?.GetComponent<TextMeshProUGUI>();
            references.detailText = detailText;
            references.craftButton = craftButton;
            references.shareFoodButton = foodButton;
            references.talkButton = talkButton;
            references.questionsButton = questionsButton;
            references.exitButton = exitButton;
            references.recipeBackButton = recipes.Find("BackButton")?.GetComponent<Button>();
            references.detailBackButton = details.Find("BackButton")?.GetComponent<Button>();
            references.confirmButton = details.Find("CraftButton")?.GetComponent<Button>();
            references.recipeContent = recipeContent;
            references.recipeButtonTemplate = recipeTemplate;
            references.recipeScroll = recipeScroll;
            references.detailScroll = detailScroll;

            EditorUtility.SetDirty(root);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static Button FindOrCreateHomeButton(Transform parent, Button template, string name, string label, float y)
    {
        Transform existing = parent.Find(name);
        Button button = existing != null ? existing.GetComponent<Button>() : null;
        if (button != null) return button;

        GameObject clone = Object.Instantiate(template.gameObject, parent, false);
        clone.name = name;
        button = clone.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();
        SetButtonText(button, label);
        PositionButton(button, y, 56f);
        clone.SetActive(true);
        return button;
    }

    private static void PositionButton(Button button, float y, float height)
    {
        PositionButton(button, 0f, y, 340f, height);
    }

    private static void PositionButton(Button button, float x, float y, float width, float height)
    {
        RectTransform rect = button.GetComponent<RectTransform>();
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void ConfigureConversationLayout(Transform panel, Button craft, Button food,
        Button talk, Button questions, Button exit)
    {
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchoredPosition = new Vector2(300f, 0f);
        panelRect.sizeDelta = new Vector2(700f, 680f);

        ConfigureChoice(questions, "Informações", -145f);
        ConfigureChoice(talk, "Conversar", -220f);
        ConfigureChoice(exit, "Até logo!", -295f);
        ConfigureChoice(craft, "Craft", -370f);
        ConfigureChoice(food, "Dividir a comida", -445f);

        Sprite brush = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Menu/OuterFrontier_OptionBrush.png");
        if (brush != null)
        {
            Button[] buttons = { craft, food, talk, questions, exit };
            foreach (Button button in buttons)
            {
                Image image = button.GetComponent<Image>();
                if (image == null) continue;
                image.sprite = brush;
                image.color = Color.black;
                ColorBlock colors = button.colors;
                colors.normalColor = Color.black;
                colors.highlightedColor = new Color(0.16f, 0.16f, 0.16f, 1f);
                colors.pressedColor = new Color(0.34f, 0.34f, 0.34f, 1f);
                colors.selectedColor = new Color(0.16f, 0.16f, 0.16f, 1f);
                colors.disabledColor = new Color(0.2f, 0.2f, 0.2f, 0.5f);
                button.colors = colors;
            }
        }

        TextMeshProUGUI heading = panel.Find("Title")?.GetComponent<TextMeshProUGUI>();
        if (heading != null)
        {
            heading.text = "Adulto";
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/Tipografia/Barlow_Condensed/BarlowCondensed-Regular Bitmap.asset");
            if (font != null) heading.font = font;
        }

        RectTransform message = panel.Find("Message")?.GetComponent<RectTransform>();
        if (message != null)
        {
            message.anchoredPosition = new Vector2(0f, -300f);
            message.sizeDelta = new Vector2(620f, 38f);
        }
    }

    private static void ConfigureChoice(Button button, string label, float y)
    {
        if (button == null) return;
        PositionButton(button, 0f, y, 500f, 60f);
        SetButtonText(button, label);
    }

    private static void SetButtonText(Button button, string value)
    {
        TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (text != null) text.text = value;
    }

    private static Transform CreateDetailsViewport(Transform details, TextMeshProUGUI detailText)
    {
        RectTransform textRect = detailText.rectTransform;
        GameObject viewportObject = new GameObject("DetailViewport", typeof(RectTransform),
            typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        Transform viewport = viewportObject.transform;
        viewport.SetParent(details, false);
        RectTransform viewportRect = viewportObject.GetComponent<RectTransform>();
        viewportRect.anchorMin = new Vector2(0.5f, 1f);
        viewportRect.anchorMax = new Vector2(0.5f, 1f);
        viewportRect.pivot = new Vector2(0.5f, 0.5f);
        viewportRect.anchoredPosition = textRect.anchoredPosition;
        viewportRect.sizeDelta = textRect.sizeDelta;
        Image image = viewportObject.GetComponent<Image>();
        image.color = new Color(1f, 1f, 1f, 0f);
        image.raycastTarget = true;

        textRect.SetParent(viewportRect, false);
        textRect.anchorMin = new Vector2(0f, 1f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.anchoredPosition = Vector2.zero;
        textRect.sizeDelta = Vector2.zero;
        textRect.offsetMin = new Vector2(10f, 0f);
        textRect.offsetMax = new Vector2(-20f, 0f);
        detailText.enableAutoSizing = false;
        detailText.textWrappingMode = TextWrappingModes.Normal;
        detailText.alignment = TextAlignmentOptions.TopLeft;

        ContentSizeFitter fitter = detailText.GetComponent<ContentSizeFitter>();
        if (fitter == null) fitter = detailText.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = viewportObject.GetComponent<ScrollRect>();
        scroll.content = textRect;
        scroll.viewport = viewportRect;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 28f;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        scroll.verticalScrollbarSpacing = -9f;
        CreateDetailsScrollbar(viewportRect, scroll);
        return viewport;
    }

    private static void CreateDetailsScrollbar(RectTransform viewport, ScrollRect scroll)
    {
        if (viewport.Find("DetailScrollbar") != null) return;
        GameObject trackObject = new GameObject("DetailScrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        trackObject.transform.SetParent(viewport, false);
        RectTransform trackRect = trackObject.GetComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(1f, 0f);
        trackRect.anchorMax = new Vector2(1f, 1f);
        trackRect.pivot = new Vector2(1f, 0.5f);
        trackRect.anchoredPosition = new Vector2(-5f, 0f);
        trackRect.sizeDelta = new Vector2(7f, -12f);
        Image trackImage = trackObject.GetComponent<Image>();
        trackImage.color = new Color(0.2f, 0.26f, 0.31f, 0.8f);

        GameObject handleObject = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleObject.transform.SetParent(trackObject.transform, false);
        RectTransform handleRect = handleObject.GetComponent<RectTransform>();
        handleRect.anchorMin = Vector2.zero;
        handleRect.anchorMax = Vector2.one;
        handleRect.sizeDelta = Vector2.zero;
        Image handleImage = handleObject.GetComponent<Image>();
        handleImage.color = new Color(0.42f, 0.83f, 0.94f, 0.95f);

        Scrollbar scrollbar = trackObject.GetComponent<Scrollbar>();
        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = trackImage;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scroll.verticalScrollbar = scrollbar;
    }

    private static void EnsureAutomaticDialoguePrefab()
    {
        if (File.Exists(DialoguePrefabPath)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(DialoguePrefabPath));
        GameObject root = new GameObject("AdultAutomaticDialogue", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup), typeof(AdultDialogueUIReferences));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        root.GetComponent<CanvasGroup>().alpha = 1f;
        root.GetComponent<CanvasGroup>().interactable = false;
        root.GetComponent<CanvasGroup>().blocksRaycasts = false;
        AdultDialogueUIReferences references = root.GetComponent<AdultDialogueUIReferences>();

        GameObject panel = CreateRect("DialoguePanel", root.transform, new Vector2(0.05f, 0f),
            new Vector2(0.95f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(0f, 155f));
        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0.06f, 0.09f, 0.13f, 0.94f);
        GameObject labelObject = CreateRect("AdultName", panel.transform, new Vector2(0f, 1f),
            new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-36f, 34f));
        TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
        label.font = TMP_Settings.defaultFontAsset;
        label.text = "Adulto";
        label.fontSize = 24f;
        label.color = new Color(0.42f, 0.83f, 0.94f);
        label.alignment = TextAlignmentOptions.Left;
        label.raycastTarget = false;

        GameObject textObject = CreateRect("DialogueText", panel.transform, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.offsetMin = new Vector2(18f, 16f);
        textRect.offsetMax = new Vector2(-18f, -50f);
        TextMeshProUGUI dialogueText = textObject.AddComponent<TextMeshProUGUI>();
        dialogueText.font = TMP_Settings.defaultFontAsset;
        dialogueText.fontSize = 23f;
        dialogueText.color = Color.white;
        dialogueText.alignment = TextAlignmentOptions.Left;
        dialogueText.textWrappingMode = TextWrappingModes.Normal;
        dialogueText.enableAutoSizing = true;
        dialogueText.fontSizeMin = 16f;
        dialogueText.fontSizeMax = 23f;
        dialogueText.overflowMode = TextOverflowModes.Overflow;
        dialogueText.raycastTarget = false;
        references.canvasGroup = root.GetComponent<CanvasGroup>();
        references.dialogueText = dialogueText;

        root.SetActive(false);
        try
        {
            PrefabUtility.SaveAsPrefabAsset(root, DialoguePrefabPath);
            AssetDatabase.SaveAssets();
            Debug.Log("Prefab editável de fala do Adulto criado em " + DialoguePrefabPath);
        }
        finally { Object.DestroyImmediate(root); }
    }

    private static GameObject CreateCanvas()
    {
        GameObject root = new GameObject("CraftingNpcUI", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = CreateRect("Panel", root.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(720f, 590f));
        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0.08f, 0.1f, 0.13f, 0.97f);

        CreateText("Title", panel.transform, "Posso ajudar?", 38f,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -52f), new Vector2(640f, 72f));
        CreateText("Message", panel.transform, "", 23f,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -112f), new Vector2(640f, 44f));

        GameObject screens = CreateRect("Screens", panel.transform, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        GameObject home = CreateRect("HomePanel", screens.transform, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        GameObject recipes = CreateRect("RecipesPanel", screens.transform, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        GameObject details = CreateRect("RecipeDetailsPanel", screens.transform, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        recipes.SetActive(false);
        details.SetActive(false);

        CreateButton(home.transform, "CraftButton", "Craftar", new Vector2(0f, -205f),
            new Vector2(340f, 64f), 25f);
        CreateButton(home.transform, "ExitButton", "Sair", new Vector2(0f, -295f),
            new Vector2(340f, 64f), 25f);

        for (int i = 0; i < 6; i++)
        {
            CreateButton(recipes.transform, "RecipeButton_" + i, "Receita " + (i + 1),
                new Vector2(0f, -170f - i * 51f), new Vector2(620f, 46f), 18f);
        }
        CreateButton(recipes.transform, "BackButton", "Voltar", new Vector2(0f, -520f),
            new Vector2(220f, 48f), 20f);

        CreateText("Ingredients", details.transform, "Materiais necessarios:", 23f,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -215f), new Vector2(600f, 220f));
        CreateButton(details.transform, "CraftButton", "Criar", new Vector2(0f, -415f),
            new Vector2(340f, 58f), 22f);
        CreateButton(details.transform, "BackButton", "Voltar", new Vector2(0f, -490f),
            new Vector2(220f, 48f), 20f);

        return root;
    }

    private static GameObject CreateButton(Transform parent, string name, string label,
        Vector2 position, Vector2 size, float fontSize)
    {
        GameObject buttonObject = CreateRect(name, parent,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), position, size);
        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.22f, 0.3f, 0.36f, 1f);
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = image.color;
        colors.highlightedColor = new Color(0.32f, 0.43f, 0.5f, 1f);
        colors.pressedColor = new Color(0.15f, 0.22f, 0.27f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.22f, 0.3f, 0.36f, 0.5f);
        button.colors = colors;

        GameObject labelObject = CreateRect("Label", buttonObject.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        TextMeshProUGUI text = labelObject.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.text = label;
        text.raycastTarget = false;
        text.margin = new Vector4(12f, 5f, 12f, 5f);
        text.enableAutoSizing = true;
        text.fontSizeMin = Mathf.Max(12f, fontSize * 0.7f);
        text.fontSizeMax = fontSize;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
        return buttonObject;
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, string value, float fontSize,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        GameObject textObject = CreateRect(name, parent, anchorMin, anchorMax, pivot, position, size);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.text = value;
        text.raycastTarget = false;
        text.enableAutoSizing = true;
        text.fontSizeMin = Mathf.Max(14f, fontSize * 0.72f);
        text.fontSizeMax = fontSize;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
        return text;
    }

    private static GameObject CreateRect(string name, Transform parent, Vector2 anchorMin,
        Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return obj;
    }
}

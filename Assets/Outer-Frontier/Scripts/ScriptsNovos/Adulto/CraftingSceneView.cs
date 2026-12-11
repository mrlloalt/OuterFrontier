using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Page 11 composition; the existing recipe and dialogue controls remain live.</summary>
public sealed class CraftingSceneView : MonoBehaviour
{
    [SerializeField] private GameObject interfacePrefab;
    [SerializeField] private Texture2D adultPortrait;
    [Header("Posição do Adulto (tela de 1920x1080)")]
    [Tooltip("Tamanho do Adulto. 1 = tamanho original da imagem (muito grande). Diminua para ele ficar menor.")]
    [SerializeField] private float portraitScale = 0.73f;
    [Tooltip("Posição X,Y do canto superior esquerdo da imagem do Adulto. Y maior = mais pra baixo.")]
    [SerializeField] private Vector2 portraitPosition = new Vector2(22f, 48f);
    [Tooltip("Pincelada dos botões. Arraste a sua aqui.")]
    [SerializeField] private Sprite optionBrush;
    [SerializeField] private Sprite dialogueBrush;
    [Tooltip("Cor do fundo da tela de craft. Alpha 0 = transparente, mostra o jogo atras. Aumente o alpha para escurecer.")]
    [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0f);

    [Header("Botões")]
    [SerializeField] private Color buttonTextColor = Color.white;

    [Header("Efeito de seleção (estilo do pause)")]
    [Tooltip("Ligado: botões com fundo preto; o selecionado fica com o fundo branco e o texto preto. Desligado: só o fundo preto, sem efeito.")]
    [SerializeField] private bool selectionStyle = true;
    [Tooltip("Pincelada usada como fundo dos botões: preta normalmente, branca no selecionado (ex: hud_selection_bar_white). Vazio = usa a Option Brush.")]
    [SerializeField] private Sprite selectedBrush;
    [SerializeField] private Color selectedTextColor = Color.black;
    [Tooltip("Aumento do botão selecionado (1 = sem aumento).")]
    [SerializeField] private float selectedScale = 1.08f;

    [Header("Fontes (vazio = fonte padrão)")]
    [Tooltip("Texto dos botões (menu e lista de receitas, alimentos e assuntos).")]
    [SerializeField] private TMP_FontAsset buttonFont;
    [Tooltip("Nome 'Adulto', falas, mensagem do topo e texto de detalhes.")]
    [SerializeField] private TMP_FontAsset textFont;
    private RectTransform page;
    private RectTransform canvasRect;
    private RectTransform conversationStrip;
    private Vector2 lastCanvasSize = Vector2.zero;
    private float lastPageScale = -1f;
    private static readonly Vector2 DesignSize = new Vector2(1920f, 1080f);

    // Fonte compartilhada com as falas do diálogo, inclusive quando definida no Inspector.
    public TMP_FontAsset DialogueFont => textFont != null ? textFont : TMP_Settings.defaultFontAsset;

    public GameObject CreateInterface()
    {
        if (interfacePrefab == null) interfacePrefab = Resources.Load<GameObject>("UI/CraftingNpcUI");
        if (adultPortrait == null) adultPortrait = Resources.Load<Texture2D>("UI/Crafting/AdultPortrait");
        if (optionBrush == null) optionBrush = Resources.Load<Sprite>("UI/Crafting/OptionBrush");
        if (dialogueBrush == null) dialogueBrush = Resources.Load<Sprite>("UI/Crafting/DialogueBrush");
        if (interfacePrefab == null) return null;

        GameObject root = Instantiate(interfacePrefab);
        root.name = "CraftingNpcCanvas";
        SceneManager.MoveGameObjectToScene(root, gameObject.scene);
        root.SetActive(false);
        CraftingNpcUIReferences ui = root.GetComponent<CraftingNpcUIReferences>();
        if (ui == null) { Destroy(root); return null; }
        canvasRect = root.GetComponent<RectTransform>();
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        // Disable the previous decorative containers, retaining their referenced controls below.
        for (int i = 0; i < root.transform.childCount; i++) root.transform.GetChild(i).gameObject.SetActive(false);
        Image backdrop = Image("SceneBackground", root.transform, null, backgroundColor);
        Stretch(backdrop.rectTransform);
        backdrop.raycastTarget = true;
        page = Rect("Page11", root.transform);
        page.anchorMin = page.anchorMax = new Vector2(0.5f, 0.5f);
        page.sizeDelta = DesignSize;

        RectTransform portraitRect = Rect("AdultPortrait", page);
        // Crop white export margins in the source asset so the character occupies the left third.
        Position(portraitRect, portraitPosition.x, portraitPosition.y, 1010f * portraitScale, 2466f * portraitScale);
        RawImage portrait = portraitRect.gameObject.AddComponent<RawImage>();
        portrait.texture = adultPortrait;
        portrait.uvRect = new Rect(0f, 0f, 1f, 1f);
        portrait.raycastTarget = false;

        ReparentPanel(ui.homePanel, page);
        Stretch(ui.homePanel.GetComponent<RectTransform>());
        Button[] choices = { ui.shareFoodButton, ui.craftButton, ui.questionsButton, ui.talkButton, ui.exitButton };
        string[] labels = { "Dividir a comida", "Craft", "Informações", "Conversar", "Até logo!" };
        for (int i = 0; i < choices.Length; i++)
        {
            Button button = choices[i];
            button.transform.SetParent(ui.homePanel.transform, false);
            button.gameObject.SetActive(true);
            Position(button.GetComponent<RectTransform>(), 924f, 58f + i * 118f, 940f, 98f);
            StyleButton(button, labels[i]);
        }

        ReparentPanel(ui.recipesPanel, page);
        Position(ui.recipesPanel.GetComponent<RectTransform>(), 920f, 38f, 960f, 610f);
        ReparentPanel(ui.recipeDetailsPanel, page);
        Position(ui.recipeDetailsPanel.GetComponent<RectTransform>(), 920f, 38f, 960f, 610f);
        foreach (GameObject panel in new[] { ui.recipesPanel, ui.recipeDetailsPanel })
        {
            Image panelImage = panel.GetComponent<Image>();
            if (panelImage == null) panelImage = panel.AddComponent<Image>();
            panelImage.enabled = true;
            panelImage.sprite = dialogueBrush;
            panelImage.color = Color.white;
        }
        if (selectionStyle)
            foreach (Button action in new[] { ui.recipeBackButton, ui.detailBackButton, ui.confirmButton })
                if (action != null) StyleAction(action);
        ui.messageText.transform.SetParent(page, false);
        ui.messageText.gameObject.SetActive(true);
        Position(ui.messageText.rectTransform, 950f, 15f, 900f, 50f);
        ui.messageText.color = Color.black;
        ui.messageText.fontSize = 30f;
        ui.messageText.enableAutoSizing = true;
        ui.messageText.fontSizeMin = 20f;
        ui.messageText.fontSizeMax = 30f;

        // Bind the live text through CraftingNpcUIReferences, independently of the layout hierarchy.
        RectTransform strip = Rect("ConversationStrip", root.transform);
        strip.SetParent(page, false);
        conversationStrip = strip;
        // The dialogue sits below the option rows and uses the brush's natural aspect ratio.
        Position(strip, 200f, 660f, 1530f, 380f);
        Image brush = strip.gameObject.AddComponent<Image>();
        brush.sprite = dialogueBrush;
        brush.color = Color.white;
        brush.raycastTarget = false;
        TMP_FontAsset font = choices[0].GetComponentInChildren<TextMeshProUGUI>(true).font;
        TextMeshProUGUI speaker = Text("Speaker", strip, "Adulto", font, 50f,
            new Vector2(189f, 26f), new Vector2(430f, 76f));
        speaker.alignment = TextAlignmentOptions.Left;
        RectTransform bubble = Rect("SpeechIcon", strip);
        Position(bubble, 104f, 36f, 56f, 56f);
        bubble.gameObject.AddComponent<CraftingSpeechBubble>().raycastTarget = false;
        TextMeshProUGUI dialogue = Text("DialogueText", strip, "Precisando de algo garoto?", TMP_Settings.defaultFontAsset, 46f,
            new Vector2(190f, 110f), new Vector2(1150f, 175f));
        dialogue.alignment = TextAlignmentOptions.Center;
        dialogue.textWrappingMode = TextWrappingModes.Normal;
        dialogue.overflowMode = TextOverflowModes.Overflow;
        dialogue.fontSizeMin = 24f;
        dialogue.fontSizeMax = 46f;
        if (textFont != null)
        {
            speaker.font = textFont;
            dialogue.font = textFont;
            ui.messageText.font = textFont;
            if (ui.detailText != null) ui.detailText.font = textFont;
        }
        ui.conversationText = dialogue;
        TuneScroll(ui.recipeScroll);
        TuneScroll(ui.detailScroll);
        if (ui.detailText != null)
        {
            ui.detailText.enableAutoSizing = false;
            ui.detailText.fontSize = 46f;
        }
        ui.messageText.fontSizeMin = 28f;
        ui.messageText.fontSizeMax = 40f;
        ui.messageText.fontSize = 40f;
        ui.homePanel.SetActive(true);
        ui.recipesPanel.SetActive(false);
        ui.recipeDetailsPanel.SetActive(false);
        strip.SetAsLastSibling();
        FitPage();
        return root;
    }

    private void LateUpdate() => FitPage();

    public void StyleGeneratedOptions(Transform content)
    {
        if (content == null) return;
        TuneScroll(content.GetComponentInParent<ScrollRect>());
        foreach (Button button in content.GetComponentsInChildren<Button>(true))
        {
            RectTransform rect = button.GetComponent<RectTransform>();
            float width = 880f;
            ScrollRect owner = button.GetComponentInParent<ScrollRect>();
            if (owner != null && owner.viewport != null && owner.viewport.rect.width > 100f)
                width = Mathf.Min(width, owner.viewport.rect.width - 70f);
            rect.sizeDelta = new Vector2(width, 104f);
            LayoutElement layout = button.GetComponent<LayoutElement>();
            if (layout == null) layout = button.gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = width;
            layout.minHeight = 104f;
            layout.preferredHeight = 104f;
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = optionBrush;
                image.color = Color.white;
                image.type = UnityEngine.UI.Image.Type.Simple;
            }
            ApplyButtonColors(button);
            if (selectionStyle) ApplySelectionStyle(button);
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label == null) continue;
            if (buttonFont != null) label.font = buttonFont;
            label.fontSize = 46f;
            label.fontSizeMin = 28f;
            label.fontSizeMax = 46f;
            label.enableAutoSizing = true;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Truncate;
            label.color = buttonTextColor;
            label.alignment = TextAlignmentOptions.Center;
            Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(40f, 6f);
            label.rectTransform.offsetMax = new Vector2(-40f, -6f);
        }
    }

    /// <summary>Rolagem mais solta: roda do mouse rápida, arrastar com inércia e pouca resistência.</summary>
    private static void TuneScroll(ScrollRect scroll)
    {
        if (scroll == null) return;
        scroll.scrollSensitivity = 20f;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.elasticity = 0.08f;
        scroll.inertia = true;
        scroll.decelerationRate = 0.12f;
        scroll.horizontal = false;
        scroll.vertical = true;
        if (EventSystem.current != null) EventSystem.current.pixelDragThreshold = 4;
    }

    public void SetInterfaceScale(float multiplier)
    {
        interfaceScaleMultiplier = Mathf.Clamp(multiplier, 0.4f, 1f);
        lastPageScale = -1f;
        FitPage();
    }

    private float interfaceScaleMultiplier = 1f;

    private void FitPage()
    {
        if (page == null || canvasRect == null) return;
        Vector2 canvasSize = canvasRect.rect.size;
        if (canvasSize.x <= 0f || canvasSize.y <= 0f) return;
        float scale = Mathf.Min(canvasSize.x / DesignSize.x, canvasSize.y / DesignSize.y) * interfaceScaleMultiplier;
        if (Mathf.Abs(scale - lastPageScale) < 0.0001f && canvasSize == lastCanvasSize) return;
        lastCanvasSize = canvasSize;
        lastPageScale = scale;
        page.localScale = new Vector3(scale, scale, 1f);
    }

    private static void ApplyButtonColors(Button button)
    {
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.72f, 0.83f, 0.88f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(0.5f, 0.68f, 0.76f);
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        button.colors = colors;
    }

    private void StyleButton(Button button, string label)
    {
        Image image = button.GetComponent<Image>();
        image.sprite = optionBrush;
        image.color = Color.white;
        image.type = UnityEngine.UI.Image.Type.Simple;
        image.preserveAspect = false;
        foreach (Outline outline in button.GetComponents<Outline>()) outline.enabled = false;
        ApplyButtonColors(button);
        TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>(true);
        text.text = label;
        Stretch(text.rectTransform);
        text.color = buttonTextColor;
        if (buttonFont != null) text.font = buttonFont;
        text.fontStyle = FontStyles.Normal;
        text.fontSize = 54f;
        text.enableAutoSizing = true;
        text.fontSizeMin = 34f;
        text.fontSizeMax = 54f;
        text.alignment = TextAlignmentOptions.Center;
        if (selectionStyle) ApplySelectionStyle(button);
    }

    private void StyleAction(Button button)
    {
        ApplySelectionStyle(button);
        TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label == null) return;
        label.color = buttonTextColor;
        if (buttonFont != null) label.font = buttonFont;
        label.enableAutoSizing = false;
        label.fontSize = 46f;
    }

    /// <summary>Botão com a pincelada preta; o selecionado fica com a mesma pincelada branca (e texto preto).</summary>
    private void ApplySelectionStyle(Button button)
    {
        Image image = button.GetComponent<Image>();
        if (image == null) return;
        image.sprite = selectedBrush != null ? selectedBrush : optionBrush;
        image.type = UnityEngine.UI.Image.Type.Simple;
        image.preserveAspect = false;
        image.raycastTarget = true;
        button.transition = Selectable.Transition.None;

        // remove a pincelada extra de versões anteriores
        Transform old = button.transform.Find("SelectionBrush");
        if (old != null) Destroy(old.gameObject);

        CraftingBrushButton effect = button.GetComponent<CraftingBrushButton>();
        if (effect == null) effect = button.gameObject.AddComponent<CraftingBrushButton>();
        effect.Setup(image, button.GetComponentInChildren<TextMeshProUGUI>(true),
            buttonTextColor, selectedTextColor, selectedScale);
    }

    private static void ReparentPanel(GameObject panel, Transform parent)
    {
        panel.transform.SetParent(parent, false);
        Image background = panel.GetComponent<Image>();
        if (background != null) background.enabled = false;
    }

    private static RectTransform Rect(string name, Transform parent)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static Image Image(string name, Transform parent, Sprite sprite, Color color)
    {
        Image image = Rect(name, parent).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI Text(string name, Transform parent, string value, TMP_FontAsset font,
        float size, Vector2 position, Vector2 dimensions)
    {
        RectTransform rect = Rect(name, parent);
        Position(rect, position.x, position.y, dimensions.x, dimensions.y);
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = Color.white;
        text.raycastTarget = false;
        text.enableAutoSizing = true;
        text.fontSizeMin = 26f;
        text.fontSizeMax = size;
        return text;
    }

    private static void Position(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        rect.localScale = Vector3.one;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }
}

internal sealed class CraftingSpeechBubble : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        UnityEngine.Rect rect = GetPixelAdjustedRect();
        Vector2 center = rect.center + new Vector2(0f, rect.height * 0.08f);
        Ellipse(vh, center, new Vector2(rect.width * 0.42f, rect.height * 0.34f), Color.white);
        int start = vh.currentVertCount;
        vh.AddVert(center + new Vector2(0f, -rect.height * 0.2f), Color.white, Vector2.zero);
        vh.AddVert(center + new Vector2(rect.width * 0.34f, -rect.height * 0.43f), Color.white, Vector2.zero);
        vh.AddVert(center + new Vector2(rect.width * 0.21f, -rect.height * 0.1f), Color.white, Vector2.zero);
        vh.AddTriangle(start, start + 1, start + 2);
        for (int i = -1; i <= 1; i++)
            Ellipse(vh, center + new Vector2(i * rect.width * 0.16f, 0f),
                Vector2.one * rect.width * 0.045f, Color.black);
    }

    private static void Ellipse(VertexHelper vh, Vector2 center, Vector2 radius, Color color)
    {
        int start = vh.currentVertCount;
        vh.AddVert(center, color, Vector2.zero);
        for (int i = 0; i <= 32; i++)
        {
            float angle = i * Mathf.PI * 2f / 32f;
            vh.AddVert(center + new Vector2(Mathf.Cos(angle) * radius.x, Mathf.Sin(angle) * radius.y), color, Vector2.zero);
            if (i > 0) vh.AddTriangle(start, start + i, start + i + 1);
        }
    }
}

/// <summary>Efeito de seleção do pause: pincelada no botão selecionado, texto muda de cor e o botão cresce um pouco.</summary>
internal sealed class CraftingBrushButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    private static readonly Color DisabledColor = new Color(0.45f, 0.45f, 0.45f, 1f);

    private Image brush;
    private TMP_Text label;
    private Color normalColor = Color.white;
    private Color selectedColor = Color.black;
    private float scaleFactor = 1.08f;
    private Selectable selectable;
    private RectTransform rect;
    private Vector3 baseScale = Vector3.one;
    private bool baseSaved;
    private bool selected;
    private bool shown;
    private bool interactableShown = true;

    public void Setup(Image selectionBrush, TMP_Text text, Color normal, Color selectedText, float scale)
    {
        brush = selectionBrush;
        label = text;
        normalColor = normal;
        selectedColor = selectedText;
        scaleFactor = Mathf.Max(1f, scale);
        selectable = GetComponent<Selectable>();
        rect = transform as RectTransform;
        SaveBase();
        Refresh();
    }

    private void SaveBase()
    {
        if (baseSaved || rect == null) return;
        baseScale = rect.localScale;
        baseSaved = true;
    }

    private void OnEnable()
    {
        selected = false;
        SaveBase();
        if (rect != null && baseSaved) rect.localScale = baseScale;
        Refresh();
    }

    private void OnDisable()
    {
        if (rect != null && baseSaved) rect.localScale = baseScale;
    }

    private void Update()
    {
        bool interactable = selectable == null || selectable.IsInteractable();
        bool on = selected && interactable;
        if (on != shown || interactable != interactableShown) Refresh();

        if (rect != null && baseSaved)
        {
            Vector3 target = shown ? new Vector3(baseScale.x * scaleFactor, baseScale.y * scaleFactor, baseScale.z) : baseScale;
            rect.localScale = Vector3.Lerp(rect.localScale, target, Time.unscaledDeltaTime * 15f);
        }
    }

    private void Refresh()
    {
        interactableShown = selectable == null || selectable.IsInteractable();
        shown = selected && interactableShown;
        if (brush != null) brush.color = shown ? Color.white : Color.black;
        if (label != null)
            label.color = !interactableShown ? DisabledColor : (shown ? selectedColor : normalColor);
    }

    public void OnSelect(BaseEventData eventData) { selected = true; Refresh(); }
    public void OnDeselect(BaseEventData eventData) { selected = false; Refresh(); }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (selectable != null && !selectable.IsInteractable()) return;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
    }
}
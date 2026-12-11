using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Dicas de controles enfileiradas no canto inferior direito. Coloque no mesmo objeto do HotbarController.
public class ControlHintsUI : MonoBehaviour
{
    [Header("Referências")]
    public HotbarController hotbar;
    [Tooltip("Opcional. Vazio = fonte padrão do TextMeshPro.")]
    public TMP_FontAsset font;

    [Header("Posição (base 1920x1080)")]
    [Tooltip("Distância da borda de baixo da tela.")]
    public float bottomMargin = 12f;
    [Tooltip("Distância da borda direita da tela.")]
    public float rightMargin = 20f;
    [Tooltip("Tamanho geral das dicas (1 = 100%).")]
    public float hintsScale = 0.8f;

    [Header("Visual")]
    public float iconSize = 34f;
    [Tooltip("Espaço entre uma dica e outra.")]
    public float itemSpacing = 28f;
    public float textSize = 20f;

    [Header("Comportamento")]
    [Tooltip("Se marcado, 'Usar' só aparece em itens que podem ser usados.")]
    public bool showUseOnlyForUsableItems = false;
    public string menuSceneName = "MainMenu";

    private sealed class Hint
    {
        public GameAction action;
        public RectTransform row;
        public Image icon;
        public TextMeshProUGUI key;
        public TextMeshProUGUI label;
        public bool visible;
    }

    private readonly List<Hint> hints = new List<Hint>();
    private readonly List<UnityEngine.Object> generated = new List<UnityEngine.Object>();
    private GameObject canvasRoot;
    private RectTransform panel;
    private Sprite keySprite;
    private readonly Sprite[] mouseSprites = new Sprite[3];
    private ItemType? lastItem;
    private bool dirty = true;
    private bool lastFlashlightOnlyMode;
    private bool hasAppliedHintMode;
    private bool lastWalkieHintVisible;

    void Awake()
    {
        if (hotbar == null) hotbar = GetComponent<HotbarController>();
        if (hotbar == null) hotbar = FindFirstObjectByType<HotbarController>();
        Build();
    }

    void OnEnable()
    {
        KeyBindings.OnBindingChanged += HandleBindingChanged;
        dirty = true;
    }

    void OnDisable()
    {
        KeyBindings.OnBindingChanged -= HandleBindingChanged;
        if (canvasRoot != null) canvasRoot.SetActive(false);
    }

    void OnDestroy()
    {
        foreach (UnityEngine.Object obj in generated) Destroy(obj);
        if (canvasRoot != null) Destroy(canvasRoot);
    }

    void HandleBindingChanged(GameAction action) => dirty = true;

    void LateUpdate()
    {
        bool introFinished = StoryIntroManager.HasFinishedIntro;
        bool insideCabin = SceneManager.GetActiveScene().name == "InHouse";
        bool walkieHintVisible = !insideCabin && StoryIntroManager.CabinExited && WalkieTalkieUI.CanUseWalkieTalkie;
        bool flashlightOnly = introFinished && !StoryIntroManager.CabinExited;
        bool show = introFinished
                    && SceneManager.GetActiveScene().name != menuSceneName
                    && !GameOverManager.IsGameOver && !PauseManager.IsPaused
                    && !InventoryUI.IsOpen && !WalkieTalkieUI.IsOpen && !CraftingNpc.IsMenuOpen && !StorageChest.IsChestOpen;

        if (canvasRoot.activeSelf != show) canvasRoot.SetActive(show);
        if (!show) return;

        ItemType? item = hotbar != null ? hotbar.SelectedItem : null;
        if (dirty || item != lastItem || !hasAppliedHintMode || flashlightOnly != lastFlashlightOnlyMode
            || walkieHintVisible != lastWalkieHintVisible)
            Refresh(item, flashlightOnly);

        lastWalkieHintVisible = walkieHintVisible;
    }

    void Build()
    {
        canvasRoot = new GameObject("ControlHintsCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasRoot.transform.SetParent(transform, false);

        Canvas canvas = canvasRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;

        CanvasScaler scaler = canvasRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        panel = NewRect("Panel", canvasRoot.transform);
        panel.anchorMin = panel.anchorMax = new Vector2(1f, 0f);
        panel.pivot = new Vector2(1f, 0f); // canto inferior direito

        keySprite = CreateKeySprite();
        for (int i = 0; i < mouseSprites.Length; i++) mouseSprites[i] = CreateMouseSprite(i);

        // Ordem da esquerda para a direita
        AddHint(GameAction.HotbarUse, "Usar");
        AddHint(GameAction.HotbarDrop, "Dropar");
        AddHint(GameAction.Inventory, "Inventário");
        AddHint(GameAction.Flashlight, "Lanterna");
        AddHint(GameAction.WalkieTalkie, "Walkie-talkie");
        AddHint(GameAction.Pause, "Pause");
    }

    void AddHint(GameAction action, string text)
    {
        Hint hint = new Hint { action = action };
        hint.row = NewRect(text, panel);
        Anchor(hint.row);

        RectTransform iconRect = NewRect("Icon", hint.row);
        Anchor(iconRect);
        hint.icon = iconRect.gameObject.AddComponent<Image>();
        hint.icon.raycastTarget = false;

        hint.key = NewText("Key", iconRect, Color.black, textSize * 0.9f, TextAlignmentOptions.Center);
        RectTransform keyRect = hint.key.rectTransform;
        keyRect.anchorMin = Vector2.zero; keyRect.anchorMax = Vector2.one;
        keyRect.offsetMin = keyRect.offsetMax = Vector2.zero;

        hint.label = NewText("Label", hint.row, Color.white, textSize, TextAlignmentOptions.MidlineLeft);
        Anchor(hint.label.rectTransform);
        hint.label.text = text;

        hints.Add(hint);
    }

    void Refresh(ItemType? item, bool flashlightOnly)
    {
        lastItem = item;
        lastFlashlightOnlyMode = flashlightOnly;
        hasAppliedHintMode = true;
        dirty = false;

        float rowHeight = iconSize * 1.15f;
        float x = 0f;

        // Coloca as dicas visíveis lado a lado
        foreach (Hint hint in hints)
        {
            hint.visible = IsVisible(hint.action, item, flashlightOnly);
            hint.row.gameObject.SetActive(hint.visible);
            if (!hint.visible) continue;

            KeyBinding binding = KeyBindings.Get(hint.action);
            RectTransform iconRect = hint.icon.rectTransform;

            if (binding.isMouse)
            {
                hint.icon.sprite = mouseSprites[Mathf.Clamp(binding.mouseButton, 0, 2)];
                hint.icon.type = Image.Type.Simple;
                hint.key.text = "";
                iconRect.sizeDelta = new Vector2(rowHeight * 0.75f, rowHeight);
            }
            else
            {
                string keyName = binding.DisplayName();
                hint.icon.sprite = keySprite;
                hint.icon.type = Image.Type.Sliced;
                hint.key.text = keyName;
                float width = Mathf.Max(iconSize, hint.key.GetPreferredValues(keyName).x + 16f);
                iconRect.sizeDelta = new Vector2(width, iconSize);
            }

            float iconWidth = iconRect.sizeDelta.x;
            float labelWidth = hint.label.GetPreferredValues(hint.label.text).x;
            float totalWidth = iconWidth + 8f + labelWidth;

            hint.row.anchoredPosition = new Vector2(x, 0f);
            hint.row.sizeDelta = new Vector2(totalWidth, rowHeight);

            iconRect.anchoredPosition = new Vector2(0f, (rowHeight - iconRect.sizeDelta.y) * 0.5f);

            hint.label.rectTransform.anchoredPosition = new Vector2(iconWidth + 8f, 0f);
            hint.label.rectTransform.sizeDelta = new Vector2(labelWidth, rowHeight);

            x += totalWidth + itemSpacing;
        }

        panel.sizeDelta = new Vector2(Mathf.Max(0f, x - itemSpacing), rowHeight);
        panel.anchoredPosition = new Vector2(-rightMargin, bottomMargin);
        panel.localScale = Vector3.one * hintsScale;
    }

    bool IsVisible(GameAction action, ItemType? item, bool flashlightOnly)
    {
        if (flashlightOnly) return action == GameAction.Flashlight;

        switch (action)
        {
            case GameAction.HotbarUse:
                return item.HasValue && (!showUseOnlyForUsableItems || IsUsable(item.Value));
            case GameAction.HotbarDrop:
                return item.HasValue && item.Value != ItemType.Key;
            case GameAction.Inventory:
                return true;
            case GameAction.WalkieTalkie:
                return ! (SceneManager.GetActiveScene().name == "InHouse")
                       && StoryIntroManager.CabinExited && WalkieTalkieUI.CanUseWalkieTalkie;
            default:
                return true; // Lanterna e Pause
        }
    }

    // Mesmos itens tratados em HotbarController.UseSelected
    static bool IsUsable(ItemType item)
    {
        return item == ItemType.Battery || item == ItemType.MedicalKit || item == ItemType.Jacket
               || item == ItemType.WarmDrink || item == ItemType.OxygenTank;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    static void Anchor(RectTransform rect)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
    }

    TextMeshProUGUI NewText(string name, Transform parent, Color color, float size, TextAlignmentOptions alignment)
    {
        TextMeshProUGUI text = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.color = color;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    // ---------- Desenho dos ícones por código (não precisa de imagens) ----------

    // Quadradinho branco de cantos arredondados
    Sprite CreateKeySprite()
    {
        Texture2D texture = CreateTexture(64, 64, (x, y) => Coverage(RoundedBox(x, y, 32f, 32f, 16f)));
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 200f,
                                      0, SpriteMeshType.FullRect, new Vector4(24, 24, 24, 24));
        generated.Add(sprite);
        return sprite;
    }

    // Mouse com contorno branco, interior transparente e só o botão usado pintado
    Sprite CreateMouseSprite(int button)
    {
        const float line = 6f;
        const float split = 6f; // altura da linha que separa os botões

        Texture2D texture = CreateTexture(96, 128, (x, y) =>
        {
            float body = RoundedBox(x, y, 46f, 62f, 40f);
            float inside = Coverage(body);
            float outline = inside - Coverage(body + line);

            float horizontal = Coverage(Mathf.Abs(y - split) - line * 0.5f);
            float vertical = y > split ? Coverage(Mathf.Abs(x) - line * 0.5f) : 0f;

            float fill = 0f;
            if (button == 0 && y > split && x < 0f) fill = 1f;
            else if (button == 1 && y > split && x > 0f) fill = 1f;
            else if (button == 2) fill = Coverage(RoundedBox(x, y - 32f, 10f, 18f, 10f));

            float details = Mathf.Max(horizontal, vertical, fill);
            return Mathf.Max(outline, Mathf.Min(inside, details));
        });

        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 96, 128), new Vector2(0.5f, 0.5f), 100f);
        generated.Add(sprite);
        return sprite;
    }

    // alpha recebe coordenadas a partir do centro da imagem
    Texture2D CreateTexture(int width, int height, Func<float, float, float> alpha)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[width * height];

        for (int py = 0; py < height; py++)
            for (int px = 0; px < width; px++)
            {
                float a = Mathf.Clamp01(alpha(px + 0.5f - width * 0.5f, py + 0.5f - height * 0.5f));
                pixels[py * width + px] = new Color(1f, 1f, 1f, a);
            }

        texture.SetPixels(pixels);
        texture.Apply();
        generated.Add(texture);
        return texture;
    }

    static float Coverage(float distance) => Mathf.Clamp01(0.5f - distance);

    // Distância até a borda de um retângulo arredondado (negativa dentro)
    static float RoundedBox(float x, float y, float halfWidth, float halfHeight, float radius)
    {
        float qx = Mathf.Abs(x) - (halfWidth - radius);
        float qy = Mathf.Abs(y) - (halfHeight - radius);
        float outsideX = Mathf.Max(qx, 0f);
        float outsideY = Mathf.Max(qy, 0f);
        return Mathf.Sqrt(outsideX * outsideX + outsideY * outsideY) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
    }
}
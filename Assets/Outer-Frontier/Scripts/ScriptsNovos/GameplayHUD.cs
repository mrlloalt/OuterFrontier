using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;

[DisallowMultipleComponent]
public class GameplayHUD : MonoBehaviour
{
    public const float ReferenceWidth = 2400f;
    public const float ReferenceHeight = 1350f;
    public const float ReferenceMatch = 0.5f;

    [System.Serializable]
    public class SegmentedBar
    {
        public Image[] fills;
        public void SetPercent(float percent)
        {
            if (fills == null || fills.Length == 0) return;
            percent = Mathf.Clamp01(percent);
            int count = fills.Length;
            for (int i = 0; i < count; i++)
            {
                Image fill = fills[i];
                if (fill == null) continue;
                float segment = Mathf.Clamp01(percent * count - i);
                fill.fillAmount = segment;
                fill.enabled = segment > 0.001f;
            }
        }
    }

    [Header("Barras (3 fitas cada)")]
    public SegmentedBar oxygen = new SegmentedBar();
    public SegmentedBar cold = new SegmentedBar();
    public SegmentedBar hunger = new SegmentedBar();
    public SegmentedBar sanity = new SegmentedBar();

    [Header("Retrato do player (dentro do anel)")]
    public Image portrait;
    public Image staminaRing;

    [Header("Hotbar")]
    public Image[] slotFrames;
    public Image[] slotIcons;

    [Header("Nome do Item (Estilo Minecraft)")]
    public TMP_Text activeItemNameText;
    public float nameDisplayDuration = 2f;
    public float nameFadeDuration = 1f;

    [Tooltip("-1 = nenhum slot selecionado (todos brancos).")]
    public int selectedSlot = -1;

    [Range(0f, 1f)] public float unselectedAlpha = 0.55f;

    [Header("Visibilidade")]
    public CanvasGroup canvasGroup;
    public bool hideDuringGameOver = true;
    public string[] hiddenInScenes = { "MainMenu" };

    [Header("Idle Fade (Cena Segura)")]
    public bool enableIdleFadeInHouse = true;
    public string safeSceneName = "InHouse";
    public float idleTimeToShow = 3f;
    public float fadeSpeed = 2f;

    private PlayerOxygen playerOxygen;
    private PlayerWarmth playerWarmth;
    private PlayerHunger playerHunger;
    private PlayerSanity playerSanity;
    private PlayerMovement playerMovement;

    private float nextLookupTime;
    private bool inHiddenScene;
    private float nameTimer = 0f;
    private bool canShowHUD = false;

    private float idleTimer = 0f;
    private float targetAlpha = 0f;

    // Notificação Central (Lanterna)
    private TMP_Text centerNotificationText;
    private CanvasGroup centerNotificationGroup;
    private float centerNotificationTimer = 0f;

    // Notificação Canto Superior Direito (Oxigênio Vazio)
    private TMP_Text topRightNotificationText;
    private CanvasGroup topRightNotificationGroup;
    private float topRightNotificationTimer = 0f;

    void Awake()
    {
        ForceCanvasScale();
        SetupHotbarShortcutButtons();
        AlignStaminaRingToPortrait();
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();

        oxygen.SetPercent(1f);
        cold.SetPercent(1f);
        hunger.SetPercent(1f);
        sanity.SetPercent(1f);

        RefreshSlots();
        UpdateSceneVisibility(SceneManager.GetActiveScene());

        if (activeItemNameText != null)
        {
            Color c = activeItemNameText.color;
            c.a = 0f;
            activeItemNameText.color = c;
        }
    }

    void SetupHotbarShortcutButtons()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup != null)
        {
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        Transform hotbar = transform.Find("Hotbar");
        if (hotbar == null) return;

        SetupShortcutButton(hotbar.Find("BackpackIcon"), OpenInventoryFromIcon);
        SetupShortcutButton(hotbar.Find("RadioIcon"), OpenCommunicatorFromIcon);
    }

    void SetupShortcutButton(Transform target, UnityEngine.Events.UnityAction action)
    {
        if (target == null) return;
        Image image = target.GetComponent<Image>();
        if (image == null) return;

        image.raycastTarget = true;
        Button button = target.GetComponent<Button>();
        if (button == null) button = target.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
    }

    void AlignStaminaRingToPortrait()
    {
        if (portrait == null || staminaRing == null) return;

        RectTransform portraitHolder = portrait.rectTransform.parent as RectTransform;
        if (portraitHolder == null) return;
        RectTransform panel = portraitHolder.parent as RectTransform;
        RectTransform ring = staminaRing.rectTransform;
        if (panel == null || ring == null) return;

        Vector3 centerWorld = portraitHolder.TransformPoint(portraitHolder.rect.center);
        ring.transform.SetParent(panel, false);
        ring.anchorMin = ring.anchorMax = new Vector2(0.5f, 0.5f);
        ring.pivot = new Vector2(0.5f, 0.5f);
        Vector3 centerInPanel = panel.InverseTransformPoint(centerWorld);
        ring.anchoredPosition = new Vector2(centerInPanel.x - panel.rect.center.x - 18f, centerInPanel.y - panel.rect.center.y + 18f);
        ring.sizeDelta = portraitHolder.rect.size + new Vector2(35f, 35f);
        staminaRing.raycastTarget = false;
        ring.SetSiblingIndex(Mathf.Min(portraitHolder.GetSiblingIndex() + 1, panel.childCount - 1));
    }

    void Start()
    {
        if (canvasGroup != null) canvasGroup.alpha = 0f;
        StartCoroutine(WaitForFade());
    }

    IEnumerator WaitForFade()
    {
        yield return null;
        if (FadeManager.Instance != null && FadeManager.Instance.fadeImage != null)
        {
            while (FadeManager.Instance.fadeImage.color.a > 0.9f)
            {
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSeconds(1.5f);
        }

        canShowHUD = true;
    }

    void ForceCanvasScale()
    {
        CanvasScaler scaler = GetComponent<CanvasScaler>();
        if (scaler == null) return;
        Vector2 target = new Vector2(ReferenceWidth, ReferenceHeight);
        bool changed = scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize ||
                       scaler.referenceResolution != target ||
                       scaler.screenMatchMode != CanvasScaler.ScreenMatchMode.MatchWidthOrHeight ||
                       !Mathf.Approximately(scaler.matchWidthOrHeight, ReferenceMatch);
        if (!changed) return;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = target;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = ReferenceMatch;
    }

    void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ForceCanvasScale();
        AlignStaminaRingToPortrait();
        UpdateSceneVisibility(scene);

        playerOxygen = null;
        playerWarmth = null;
        playerHunger = null;
        playerSanity = null;
        playerMovement = null;
        nextLookupTime = 0f;
        idleTimer = 0f;

        if (activeItemNameText != null)
        {
            Color c = activeItemNameText.color;
            c.a = 0f;
            activeItemNameText.color = c;
        }
    }

    void OnValidate() { RefreshSlots(); }

    void Update()
    {
        FindPlayerStats();

        UpdateCenterNotification();
        UpdateTopRightNotification();

        bool inCabinBeforeFirstExit = SceneManager.GetActiveScene().name == safeSceneName && !StoryIntroManager.CabinExited;

        bool isUiBlocking = !canShowHUD ||
                            inHiddenScene ||
                            inCabinBeforeFirstExit ||
                            (hideDuringGameOver && GameOverManager.IsGameOver) ||
                            InventoryUI.IsOpen ||
                            WalkieTalkieUI.IsOpen ||
                            CraftingNpc.IsMenuOpen ||
                            PauseManager.IsPaused ||
                            SimpleDialogueUI.IsOpen ||
                            StorageChest.IsChestOpen;

        float desiredAlpha = isUiBlocking ? 0f : 1f;

        bool inSafeZone = enableIdleFadeInHouse && SceneManager.GetActiveScene().name == safeSceneName;

        if (!isUiBlocking && inSafeZone)
        {
            if (playerMovement != null && playerMovement.IsMoving)
            {
                idleTimer = 0f;
                desiredAlpha = 0f;
            }
            else
            {
                idleTimer += Time.unscaledDeltaTime;
                if (idleTimer < idleTimeToShow)
                    desiredAlpha = 0f;
            }
        }
        else
        {
            idleTimer = 0f;
        }

        if (canvasGroup != null)
        {
            targetAlpha = desiredAlpha;
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, Time.unscaledDeltaTime * fadeSpeed);
        }

        if (isUiBlocking) return;

        if (playerOxygen != null) oxygen.SetPercent(Percent(playerOxygen.currentOxygen, playerOxygen.maxOxygen));
        if (playerWarmth != null) cold.SetPercent(Percent(playerWarmth.currentWarmth, playerWarmth.maxWarmth));
        if (playerHunger != null) hunger.SetPercent(Percent(playerHunger.currentHunger, playerHunger.maxHunger));
        if (playerSanity != null) sanity.SetPercent(Percent(playerSanity.currentSanity, playerSanity.maxSanity));

        if (playerMovement != null && staminaRing != null)
            staminaRing.fillAmount = playerMovement.currentStamina / playerMovement.maxStamina;

        UpdateItemNameFade();
    }

    // --- NOTIFICAÇÃO CENTRAL (Lanterna) ---
    public void ShowCenterNotification(string text)
    {
        if (centerNotificationText == null)
        {
            GameObject go = new GameObject("FlashlightNotification",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(TextMeshProUGUI), typeof(CanvasGroup));
            go.layer = LayerMask.NameToLayer("UI");

            Canvas notificationCanvas = go.GetComponent<Canvas>();
            notificationCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            notificationCanvas.sortingOrder = 300;

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 195f);
            rect.sizeDelta = new Vector2(1400f, 100f);

            centerNotificationText = go.GetComponent<TextMeshProUGUI>();
            centerNotificationText.font = activeItemNameText != null && activeItemNameText.font != null
                ? activeItemNameText.font
                : TMP_Settings.defaultFontAsset;
            centerNotificationText.fontSize = 48f;
            centerNotificationText.fontStyle = FontStyles.Bold;
            centerNotificationText.color = Color.white;
            centerNotificationText.alignment = TextAlignmentOptions.Center;
            centerNotificationText.textWrappingMode = TextWrappingModes.NoWrap;
            centerNotificationText.raycastTarget = false;

            centerNotificationGroup = go.GetComponent<CanvasGroup>();
            centerNotificationGroup.blocksRaycasts = false;
            centerNotificationGroup.interactable = false;
            centerNotificationGroup.alpha = 0f;
        }

        centerNotificationText.text = text;
        centerNotificationTimer = 3f;
        centerNotificationGroup.alpha = 1f;
    }

    void UpdateCenterNotification()
    {
        if (centerNotificationGroup == null) return;

        if (centerNotificationTimer > 0f)
        {
            centerNotificationTimer -= Time.unscaledDeltaTime;
            if (centerNotificationTimer < 1f)
                centerNotificationGroup.alpha = centerNotificationTimer;
        }
        else if (centerNotificationGroup.alpha > 0f)
        {
            centerNotificationGroup.alpha = 0f;
        }
    }

    // --- NOTIFICAÇÃO CANTO SUPERIOR DIREITO (Oxigênio Vazio) ---
    public void ShowTopRightNotification(string text, TMP_FontAsset customFont = null)
    {
        if (topRightNotificationText == null)
        {
            GameObject go = new GameObject("TopRightNotification",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(TextMeshProUGUI), typeof(CanvasGroup));
            go.layer = LayerMask.NameToLayer("UI");

            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);

            // Posicionado abaixo da UI de Quest para não sobrepor
            rt.anchoredPosition = new Vector2(-50f, -250f);
            rt.sizeDelta = new Vector2(600f, 100f);

            topRightNotificationText = go.GetComponent<TextMeshProUGUI>();
            topRightNotificationText.fontSize = 36f;
            topRightNotificationText.fontStyle = FontStyles.Bold;
            topRightNotificationText.color = Color.white;
            topRightNotificationText.alignment = TextAlignmentOptions.TopRight;
            topRightNotificationText.textWrappingMode = TextWrappingModes.Normal;
            topRightNotificationText.raycastTarget = false;

            topRightNotificationGroup = go.GetComponent<CanvasGroup>();
            topRightNotificationGroup.blocksRaycasts = false;
            topRightNotificationGroup.interactable = false;
            topRightNotificationGroup.alpha = 0f;
        }

        // Aplica a fonte customizada se fornecida
        if (customFont != null)
            topRightNotificationText.font = customFont;
        else if (activeItemNameText != null && activeItemNameText.font != null)
            topRightNotificationText.font = activeItemNameText.font;
        else
            topRightNotificationText.font = TMP_Settings.defaultFontAsset;

        topRightNotificationText.text = text;
        topRightNotificationTimer = 3f;
        topRightNotificationGroup.alpha = 1f;
    }

    void UpdateTopRightNotification()
    {
        if (topRightNotificationGroup == null) return;

        if (topRightNotificationTimer > 0f)
        {
            topRightNotificationTimer -= Time.unscaledDeltaTime;
            if (topRightNotificationTimer < 1f)
                topRightNotificationGroup.alpha = topRightNotificationTimer;
        }
        else if (topRightNotificationGroup.alpha > 0f)
        {
            topRightNotificationGroup.alpha = 0f;
        }
    }

    void UpdateItemNameFade()
    {
        if (activeItemNameText == null) return;
        if (nameTimer > 0f)
        {
            nameTimer -= Time.unscaledDeltaTime;
            if (nameTimer < nameFadeDuration)
            {
                Color c = activeItemNameText.color;
                c.a = nameTimer / nameFadeDuration;
                activeItemNameText.color = c;
            }
        }
    }

    public void ShowItemName(string itemName)
    {
        if (activeItemNameText == null) return;
        if (string.IsNullOrEmpty(itemName))
        {
            nameTimer = 0f;
            Color c = activeItemNameText.color;
            c.a = 0f;
            activeItemNameText.color = c;
            activeItemNameText.text = "";
            return;
        }
        activeItemNameText.text = itemName;
        nameTimer = nameDisplayDuration;
        Color col = activeItemNameText.color;
        col.a = 1f;
        activeItemNameText.color = col;
    }

    public void OpenInventoryFromIcon()
    {
        if (PauseManager.IsPaused || GameOverManager.IsGameOver ||
            WalkieTalkieUI.IsOpen || QuestJournalOverlay.IsOpen ||
            CraftingNpc.IsMenuOpen || StorageChest.IsChestOpen) return;

        InventoryUI inventoryUI = FindFirstObjectByType<InventoryUI>();
        if (inventoryUI != null)
            inventoryUI.ToggleInventory();
    }

    public void OpenCommunicatorFromIcon()
    {
        WalkieTalkieUI communicator = FindFirstObjectByType<WalkieTalkieUI>();
        if (communicator != null)
            communicator.ToggleFromHUD();
    }

    void FindPlayerStats()
    {
        if (playerOxygen != null && playerWarmth != null && playerHunger != null && playerSanity != null && playerMovement != null) return;
        if (Time.unscaledTime < nextLookupTime) return;
        nextLookupTime = Time.unscaledTime + 0.5f;

        if (playerOxygen == null) playerOxygen = FindFirstObjectByType<PlayerOxygen>();
        if (playerWarmth == null) playerWarmth = FindFirstObjectByType<PlayerWarmth>();
        if (playerHunger == null) playerHunger = FindFirstObjectByType<PlayerHunger>();
        if (playerSanity == null) playerSanity = FindFirstObjectByType<PlayerSanity>();
        if (playerMovement == null) playerMovement = FindFirstObjectByType<PlayerMovement>();
    }

    static float Percent(float current, float max) => max <= 0f ? 1f : Mathf.Clamp01(current / max);

    void UpdateSceneVisibility(Scene scene)
    {
        inHiddenScene = false;
        if (hiddenInScenes == null) return;
        for (int i = 0; i < hiddenInScenes.Length; i++)
            if (scene.name == hiddenInScenes[i]) { inHiddenScene = true; return; }
    }

    public void SelectSlot(int index) { selectedSlot = index; RefreshSlots(); }

    public void SetSlotIcon(int index, Sprite sprite)
    {
        if (slotIcons == null || index < 0 || index >= slotIcons.Length) return;
        Image icon = slotIcons[index];
        if (icon == null) return;
        icon.sprite = sprite;
        icon.enabled = sprite != null;
    }

    public void SetPortrait(Sprite sprite)
    {
        if (portrait == null) return;
        portrait.sprite = sprite;
        portrait.enabled = sprite != null;
    }

    void RefreshSlots()
    {
        if (slotFrames == null) return;
        for (int i = 0; i < slotFrames.Length; i++)
        {
            if (slotFrames[i] == null) continue;
            bool dim = selectedSlot >= 0 && i != selectedSlot;
            Color color = slotFrames[i].color;
            color.a = dim ? unselectedAlpha : 1f;
            slotFrames[i].color = color;
        }
    }
}
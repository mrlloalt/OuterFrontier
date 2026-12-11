using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Aviso "Novo objetivo" no estilo Bendy: uma faixa desce do canto superior direito,
/// fica alguns segundos e sobe de volta. Aparece sozinho quando o objetivo atual da missão muda.
/// Não precisa colocar em cena (cria sozinho). Para chamar à mão: ObjectiveBanner.Show("texto").
/// </summary>
public sealed class ObjectiveBanner : MonoBehaviour
{
    // Ajustes rápidos (tela de referência 2880x1260)
    private const float BannerWidth = 860f;
    private const float BannerHeight = 190f;
    private const float RightMargin = 50f;
    private const float TopMargin = 40f;
    private const float SlideInTime = 0.7f;
    private const float HoldTime = 4.5f;
    private const float SlideOutTime = 0.55f;
    private const float StartDelayAfterLoad = 2.6f;

    private static ObjectiveBanner instance;
    private static bool shownFresh;

    private readonly Queue<string> queue = new Queue<string>();
    private CanvasGroup group;
    private RectTransform banner;
    private TextMeshProUGUI objectiveText;
    private string lastKey;
    private float suppressUntil;
    private bool playing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        shownFresh = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (instance != null) return;
        GameObject go = new GameObject("ObjectiveBanner");
        DontDestroyOnLoad(go);
        go.AddComponent<ObjectiveBanner>();
    }

    public static void Show(string text)
    {
        if (instance != null && !string.IsNullOrWhiteSpace(text)) instance.queue.Enqueue(text);
    }

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        BuildUI();
    }

    private void OnEnable()
    {
        QuestManager.OnChanged += OnQuestChanged;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        QuestManager.OnChanged -= OnQuestChanged;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Start()
    {
        lastKey = CurrentKey();
        suppressUntil = Time.unscaledTime + StartDelayAfterLoad;
    }

    // ------------------------------------------------------------------
    //  Detecção de "novo objetivo"
    // ------------------------------------------------------------------
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive) return;
        if (scene.name == SaveManager.MenuSceneName) { shownFresh = false; return; }
        lastKey = CurrentKey();
        suppressUntil = Time.unscaledTime + StartDelayAfterLoad;
        StartCoroutine(ShowFreshStart());
    }

    // Jogo novo: mostra o primeiro objetivo uma vez, depois da tela carregar
    private IEnumerator ShowFreshStart()
    {
        yield return new WaitForSecondsRealtime(StartDelayAfterLoad + 0.2f);
        if (shownFresh || !JournalIsFresh()) yield break;
        shownFresh = true;
        string text = CurrentObjectiveText();
        if (!string.IsNullOrEmpty(text)) queue.Enqueue(text);
    }

    private void OnQuestChanged()
    {
        string key = CurrentKey();
        if (key == lastKey) return;
        lastKey = key;
        if (Time.unscaledTime < suppressUntil) return;            // carregando save / trocando de cena
        if (key == "done" || key.EndsWith(":end")) return;        // nada novo para mostrar
        string text = CurrentObjectiveText();
        if (!string.IsNullOrEmpty(text)) queue.Enqueue(text);
    }

    private static string CurrentKey()
    {
        QuestJournal journal = QuestManager.Journal;
        QuestData quest = journal.ActiveQuest;
        if (quest == null) return "done";
        foreach (QuestData.Objective objective in quest.objectives)
            if (journal.GetCount(quest, objective) < objective.RequiredAmount) return quest.questId + ":" + objective.id;
        return quest.questId + ":end";
    }

    private static string CurrentObjectiveText()
    {
        QuestJournal journal = QuestManager.Journal;
        QuestData quest = journal.ActiveQuest;
        if (quest == null) return null;
        foreach (QuestData.Objective objective in quest.objectives)
            if (journal.GetCount(quest, objective) < objective.RequiredAmount) return objective.description;
        return quest.title;
    }

    private static bool JournalIsFresh()
    {
        QuestJournal journal = QuestManager.Journal;
        foreach (QuestData quest in journal.Quests)
        {
            if (journal.IsComplete(quest)) return false;
            foreach (QuestData.Objective objective in quest.objectives)
                if (journal.GetCount(quest, objective) > 0) return false;
        }
        return journal.Quests.Count > 0;
    }

    // ------------------------------------------------------------------
    //  Interface
    // ------------------------------------------------------------------
    private void BuildUI()
    {
        GameObject root = new GameObject("ObjectiveBannerCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        root.layer = LayerMask.NameToLayer("UI");
        root.transform.SetParent(transform, false);
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(2880f, 1260f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        // O UIScaleNormalizer forca 1280x720 em todo canvas; o override mantem a escala do HUD (2880x1260)
        UICanvasScaleOverride scaleOverride = root.AddComponent<UICanvasScaleOverride>();
        scaleOverride.referenceResolution = new Vector2(2880f, 1260f);
        scaleOverride.match = 0.5f;
        scaler.matchWidthOrHeight = 0.5f;
        group = root.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        banner = NewRect("Banner", root.transform);
        banner.anchorMin = banner.anchorMax = new Vector2(1f, 1f);
        banner.pivot = new Vector2(1f, 1f);
        banner.sizeDelta = new Vector2(BannerWidth, BannerHeight);
        banner.anchoredPosition = HiddenPosition();

        Sprite brush = Resources.Load<Sprite>("UI/Quests/HeaderBrush");
        if (brush == null) brush = QuestUIArt.RoundedBox();
        Image bg = banner.gameObject.AddComponent<Image>();
        bg.sprite = brush;
        bg.color = new Color(0f, 0f, 0f, 0.97f);
        bg.raycastTarget = false;

        TextMeshProUGUI heading = NewText("Titulo", banner, "NOVO OBJETIVO", 40f, new Color(0.86f, 0.3f, 0.25f), TextAlignmentOptions.Left);
        heading.rectTransform.anchorMin = new Vector2(0f, 1f);
        heading.rectTransform.anchorMax = new Vector2(1f, 1f);
        heading.rectTransform.pivot = new Vector2(0.5f, 1f);
        heading.rectTransform.sizeDelta = new Vector2(-110f, 52f);
        heading.rectTransform.anchoredPosition = new Vector2(0f, -26f);

        objectiveText = NewText("Objetivo", banner, "", 58f, Color.white, TextAlignmentOptions.TopLeft);
        objectiveText.rectTransform.anchorMin = Vector2.zero;
        objectiveText.rectTransform.anchorMax = Vector2.one;
        objectiveText.rectTransform.offsetMin = new Vector2(55f, 28f);
        objectiveText.rectTransform.offsetMax = new Vector2(-55f, -82f);
        objectiveText.enableAutoSizing = true;
        objectiveText.fontSizeMin = 32f;
        objectiveText.fontSizeMax = 58f;
        objectiveText.textWrappingMode = TextWrappingModes.Normal;
        objectiveText.overflowMode = TextOverflowModes.Ellipsis;
    }

    private static Vector2 HiddenPosition() => new Vector2(-RightMargin, BannerHeight + 80f);
    private static Vector2 ShownPosition() => new Vector2(-RightMargin, -TopMargin);

    private TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions alignment)
    {
        RectTransform rect = NewRect(name, parent);
        TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        TMP_FontAsset font = FindGameFont();
        if (font != null) tmp.font = font;
        return tmp;
    }

    private static TMP_FontAsset cachedFont;
    private static TMP_FontAsset FindGameFont()
    {
        if (cachedFont != null) return cachedFont;
        TMP_FontAsset resource = Resources.Load<TMP_FontAsset>("UI/Quests/QuestFont");
        if (resource != null) return cachedFont = resource;
        GameplayHUD hud = FindFirstObjectByType<GameplayHUD>();
        if (hud != null && hud.activeItemNameText != null) cachedFont = hud.activeItemNameText.font;
        return cachedFont;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    // ------------------------------------------------------------------
    //  Animação: desce do canto superior direito, fica, e sobe de volta
    // ------------------------------------------------------------------
    private void Update()
    {
        bool hidden = SceneManager.GetActiveScene().name == SaveManager.MenuSceneName || GameOverManager.IsGameOver || PauseManager.IsPaused;
        if (group != null) group.alpha = hidden ? 0f : 1f;

        if (playing || queue.Count == 0 || hidden) return;
        StartCoroutine(Play(queue.Dequeue()));
    }

    private IEnumerator Play(string text)
    {
        playing = true;
        objectiveText.text = text;
        Vector2 from = HiddenPosition();
        Vector2 to = ShownPosition();

        // entra de cima para baixo, com um leve balanço de papel
        for (float t = 0f; t < SlideInTime; t += Time.unscaledDeltaTime)
        {
            float k = t / SlideInTime;
            float eased = 1f - Mathf.Pow(1f - k, 3f);
            float overshoot = Mathf.Sin(k * Mathf.PI) * 0.04f;
            banner.anchoredPosition = Vector2.LerpUnclamped(from, to, eased + overshoot);
            banner.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(k * Mathf.PI * 2f) * 1.6f * (1f - k));
            yield return null;
        }
        banner.anchoredPosition = to;
        banner.localRotation = Quaternion.identity;

        yield return new WaitForSecondsRealtime(HoldTime);

        // sai de baixo para cima
        for (float t = 0f; t < SlideOutTime; t += Time.unscaledDeltaTime)
        {
            float k = t / SlideOutTime;
            float eased = k * k * k;
            banner.anchoredPosition = Vector2.Lerp(to, from, eased);
            yield return null;
        }
        banner.anchoredPosition = from;
        yield return new WaitForSecondsRealtime(0.35f);
        playing = false;
    }
}

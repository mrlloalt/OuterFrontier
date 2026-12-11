using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Monta o menu de pause na DIREITA da tela: faixa preta de cima a baixo, logo do jogo no lugar
/// do "PAUSADO", objetivo atual, dica e os botoes.
///
/// O PauseSaveMenu adiciona este componente sozinho. So coloque no objeto PauseMenu pelo
/// Inspector se quiser ajustar os valores abaixo.
///
/// O objetivo e a dica vem do sistema de quests (QuestManager). Para forcar um texto
/// por codigo (ignora as quests):
///     PauseRightLayout.SetObjective("Va ate o Bunker Sul", "Leve a lanterna.");
/// </summary>
public class PauseRightLayout : MonoBehaviour
{
    [Header("Faixa preta")]
    public float panelWidth = 420f;
    [Tooltip("Quanto o fundo passa para fora da tela (em cima, embaixo e na direita) para esconder as bordas.")]
    public float backgroundBleed = 60f;
    [Tooltip("Empurra o conteudo para o lado (positivo = direita).")]
    public float contentOffsetX = 8f;

    [Header("Logo (vazio = Resources/UI/Pause)")]
    public Sprite logo;
    public Sprite logoUnderline;
    public float logoWidth = 370f;
    public float logoY = 270f;
    public float underlineWidth = 260f;
    public Vector2 underlineOffset = new Vector2(-45f, -57f);

    [Header("Objetivo e dica")]
    public bool showObjective = true;
    [TextArea] public string defaultObjective = "Sobreviva e encontre um jeito de voltar para casa.";
    [TextArea] public string defaultTip = "Leve comida para o Adulto antes que a fome dele acabe.";

    [Header("Fontes (vazio = mesma fonte do titulo do pause)")]
    public TMP_FontAsset objectiveFont;
    public TMP_FontAsset tipFont;

    [Header("Botoes")]
    public float firstButtonY = -5f;
    public float buttonSpacing = 52f;
    [Tooltip("Usado quando objetivo e dica estao desligados.")]
    public float firstButtonYWithoutObjective = 110f;
    public float spacingWithoutObjective = 62f;
    public float hintY = -300f;

    static PauseRightLayout instance;
    static string currentObjective;
    static string currentTip;

    TMP_Text objectiveText;
    TMP_Text tipText;
    bool built;

    void OnEnable()
    {
        QuestManager.OnChanged += RefreshTexts;
        RefreshTexts();
    }

    void OnDisable()
    {
        QuestManager.OnChanged -= RefreshTexts;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        currentObjective = null;
        currentTip = null;
    }

    public static void SetObjective(string objective, string tip)
    {
        currentObjective = objective;
        currentTip = tip;
        if (instance != null) instance.RefreshTexts();
    }

    public void Build(RectTransform menuPanel)
    {
        if (built || menuPanel == null) return;
        built = true;
        instance = this;

        if (logo == null) logo = Resources.Load<Sprite>("UI/Pause/OuterFrontier_Logo");
        if (logoUnderline == null) logoUnderline = Resources.Load<Sprite>("UI/Pause/OuterFrontier_LogoUnderline");

        // A raiz precisa ocupar a tela toda para o painel encostar na borda
        RectTransform root = transform as RectTransform;
        if (root != null)
        {
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
        }

        // Guarda os elementos antes de mexer no layout
        List<Button> buttons = new List<Button>();
        foreach (Transform child in menuPanel)
        {
            Button button = child.GetComponent<Button>();
            if (button != null) buttons.Add(button);
        }
        buttons.Sort((a, b) => b.transform.localPosition.y.CompareTo(a.transform.localPosition.y));

        TMP_Text title = null;
        TMP_Text hint = null;
        foreach (TMP_Text text in menuPanel.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.GetComponentInParent<Button>(true) != null) continue;
            string value = text.text.Trim().ToUpperInvariant();
            if (value.StartsWith("PAUSAD") || text.name == "Title") title = text;
            else if (value.StartsWith("ESC") || text.name == "Hint") hint = text;
        }

        // Faixa na direita, de cima a baixo
        Place(menuPanel, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
            Vector2.zero, new Vector2(panelWidth, 0f));
        BuildBackground(menuPanel);

        // Logo no lugar do "PAUSADO"
        if (logo != null)
        {
            if (title != null) title.gameObject.SetActive(false);
            AddImage("Logo", menuPanel, logo, logoWidth, new Vector2(contentOffsetX, logoY));
            if (logoUnderline != null)
                AddImage("LogoUnderline", menuPanel, logoUnderline, underlineWidth,
                    new Vector2(contentOffsetX, logoY) + underlineOffset);
        }
        else
        {
            Debug.LogWarning("PauseRightLayout: logo nao encontrada em Resources/UI/Pause.", this);
            if (title != null) MoveTo(title.rectTransform, logoY);
        }

        if (showObjective)
        {
            TMP_FontAsset baseFont = title != null ? title.font : TMP_Settings.defaultFontAsset;
            TMP_FontAsset fontObjective = objectiveFont != null ? objectiveFont : baseFont;
            TMP_FontAsset fontTip = tipFont != null ? tipFont : baseFont;
            Color grey = new Color(0.6f, 0.6f, 0.6f, 1f);

            AddText("ObjectiveHeader", menuPanel, fontObjective, "OBJETIVO ATUAL", 15f, grey, 166f, 22f);
            objectiveText = AddText("ObjectiveText", menuPanel, fontObjective, "", 21f, Color.white, 130f, 50f);
            AddText("TipHeader", menuPanel, fontTip, "DICA", 15f, grey, 88f, 22f);
            tipText = AddText("TipText", menuPanel, fontTip, "", 17f, new Color(0.82f, 0.82f, 0.82f, 1f), 54f, 46f);
            RefreshTexts();
        }

        float y = showObjective ? firstButtonY : firstButtonYWithoutObjective;
        float spacing = showObjective ? buttonSpacing : spacingWithoutObjective;
        foreach (Button button in buttons)
        {
            MoveTo((RectTransform)button.transform, y);
            y -= spacing;
        }

        if (hint != null) MoveTo(hint.rectTransform, hintY);
    }

    /// <summary>Objetivo = primeiro objetivo pendente da missao ativa. Dica = descricao da missao.</summary>
    void RefreshTexts()
    {
        if (objectiveText == null && tipText == null) return;

        string objective = defaultObjective;
        string tip = defaultTip;

        QuestJournal journal = QuestManager.Journal;
        QuestData quest = journal.ActiveQuest;
        if (quest != null)
        {
            objective = quest.title;
            foreach (QuestData.Objective item in quest.objectives)
            {
                int count = journal.GetCount(quest, item);
                if (count >= item.RequiredAmount) continue;
                objective = item.RequiredAmount > 1
                    ? item.description + " (" + count + "/" + item.RequiredAmount + ")"
                    : item.description;
                break;
            }
            if (!string.IsNullOrWhiteSpace(quest.description)) tip = quest.description;
        }
        else if (journal.Quests.Count > 0)
        {
            objective = "Todas as missões concluídas";
        }

        // SetObjective() manual tem prioridade
        if (objectiveText != null) objectiveText.text = currentObjective ?? objective;
        if (tipText != null) tipText.text = currentTip ?? tip;
    }

    /// <summary>Troca o fundo original por um que cobre a altura toda.</summary>
    void BuildBackground(RectTransform menuPanel)
    {
        Image original = menuPanel.GetComponent<Image>();
        if (original == null || original.sprite == null)
        {
            float largest = 0f;
            foreach (Transform child in menuPanel)
            {
                Image image = child.GetComponent<Image>();
                if (image == null || image.sprite == null || child.GetComponent<Selectable>() != null) continue;
                Vector2 size = SizeOf((RectTransform)child);
                float area = Mathf.Abs(size.x * size.y);
                if (area > largest) { largest = area; original = image; }
            }
        }

        RectTransform rect = NewRect("FundoDireita", menuPanel);
        rect.SetAsFirstSibling();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(0f, -backgroundBleed);
        rect.offsetMax = new Vector2(backgroundBleed, backgroundBleed);

        Image background = rect.gameObject.AddComponent<Image>();
        background.raycastTarget = false;
        if (original != null && original.sprite != null)
        {
            background.sprite = original.sprite;
            background.color = original.color;
            original.enabled = false;
        }
        else background.color = new Color(0f, 0f, 0f, 0.95f);
    }

    void MoveTo(RectTransform rect, float y)
    {
        Vector2 center = new Vector2(0.5f, 0.5f);
        Place(rect, center, center, center, new Vector2(contentOffsetX, y), SizeOf(rect));
    }

    static Vector2 SizeOf(RectTransform rect)
    {
        return rect.anchorMin == rect.anchorMax ? rect.sizeDelta : rect.rect.size;
    }

    static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void AddImage(string name, Transform parent, Sprite sprite, float width, Vector2 position)
    {
        RectTransform rect = NewRect(name, parent);
        Vector2 center = new Vector2(0.5f, 0.5f);
        float height = width * sprite.rect.height / sprite.rect.width;
        Place(rect, center, center, center, position, new Vector2(width, height));

        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    TMP_Text AddText(string name, Transform parent, TMP_FontAsset font, string value, float size,
        Color color, float y, float height)
    {
        RectTransform rect = NewRect(name, parent);
        Vector2 center = new Vector2(0.5f, 0.5f);
        Place(rect, center, center, center, new Vector2(contentOffsetX, y), new Vector2(panelWidth - 80f, height));

        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = value;
        text.color = color;
        text.fontSize = size;
        text.enableAutoSizing = true;
        text.fontSizeMin = size * 0.7f;
        text.fontSizeMax = size;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }
}
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

public class OptionGroup : MonoBehaviour
{
    [System.Serializable]
    public class IntEvent : UnityEvent<int> { }

    [Tooltip("Opção escolhida quando não há nada salvo (0 = primeiro filho).")]
    [SerializeField] int defaultIndex = 0;

    [Tooltip("Chave do PlayerPrefs (ex: gfx_quality). Vazio = não salva.")]
    [SerializeField] string prefsKey = "";

    [SerializeField] Color normalColor = Color.white;
    [SerializeField] Color selectedColor = Color.black;

    [Header("Highlight (Hover do mouse OU foco do teclado)")]
    [SerializeField] Color highlightColor = new Color(0.62f, 0.62f, 0.62f, 1f);
    [SerializeField] float highlightScaleMultiplier = 1.08f;
    [SerializeField] float highlightScaleSpeed = 12f;

    [Tooltip("Disparado quando o jogador ESCOLHE a opção (clique ou Enter).")]
    public IntEvent onChanged;

    struct Item
    {
        public Button button;
        public Image brush;
        public Graphic label;
        public RectTransform rect;
        public Vector3 baseScale;
        public bool hovered;
        public bool focused;
    }

    Item[] items;
    int selectedIndex = -1;

    void Awake()
    {
        int count = transform.childCount;
        items = new Item[count];

        for (int i = 0; i < count; i++)
        {
            Transform t = transform.GetChild(i);
            Item it = new Item();

            it.button = t.GetComponent<Button>();

            Transform b = t.Find("Brush");
            if (b != null)
            {
                it.brush = b.GetComponent<Image>();
                if (it.brush != null) it.brush.raycastTarget = false;
            }

            it.label = t.GetComponentInChildren<TMP_Text>();

            RectTransform rt = t as RectTransform;
            if (rt != null)
            {
                it.rect = rt;
                it.baseScale = rt.localScale;
            }

            items[i] = it;

            int idx = i;
            if (it.button != null)
            {
                // O Unity dispara onClick automaticamente com clique do mouse ou Enter no teclado.
                it.button.onClick.AddListener(() => Select(idx, true));
            }

            OptionEntry relay = t.gameObject.GetComponent<OptionEntry>();
            if (relay == null) relay = t.gameObject.AddComponent<OptionEntry>();

            relay.onHoverEnter = () => { items[idx].hovered = true; ApplyColor(idx); };
            relay.onHoverExit = () => { items[idx].hovered = false; ApplyColor(idx); };
            relay.onSelect = () => { items[idx].focused = true; ApplyColor(idx); };
            relay.onDeselect = () => { items[idx].focused = false; ApplyColor(idx); };
        }
    }

    void OnEnable()
    {
        int saved = string.IsNullOrEmpty(prefsKey)
            ? defaultIndex
            : PlayerPrefs.GetInt(prefsKey, defaultIndex);

        Select(saved, false);

        if (items != null)
        {
            for (int i = 0; i < items.Length; i++)
            {
                items[i].hovered = false;
                items[i].focused = false;
                if (items[i].rect != null) items[i].rect.localScale = items[i].baseScale;
                ApplyColor(i);
            }
        }
    }

    void Update()
    {
        if (items == null) return;

        for (int i = 0; i < items.Length; i++)
        {
            if (items[i].rect == null) continue;

            bool highlighted = items[i].hovered || items[i].focused;
            Vector3 target = highlighted
                ? items[i].baseScale * highlightScaleMultiplier
                : items[i].baseScale;

            items[i].rect.localScale = Vector3.Lerp(
                items[i].rect.localScale, target,
                Time.unscaledDeltaTime * highlightScaleSpeed);
        }
    }

    void ApplyColor(int index)
    {
        if (items[index].label == null) return;

        Color c;
        if (index == selectedIndex) c = selectedColor;
        else if (items[index].hovered || items[index].focused) c = highlightColor;
        else c = normalColor;

        items[index].label.color = c;

        if (items[index].brush != null)
            items[index].brush.enabled = (index == selectedIndex);
    }

    public void Select(int index, bool notify)
    {
        if (items == null || items.Length == 0) return;

        index = Mathf.Clamp(index, 0, items.Length - 1);
        selectedIndex = index;

        for (int i = 0; i < items.Length; i++)
        {
            ApplyColor(i);
        }

        if (notify)
        {
            if (!string.IsNullOrEmpty(prefsKey))
                PlayerPrefs.SetInt(prefsKey, index);

            if (onChanged != null) onChanged.Invoke(index);
        }
    }
}
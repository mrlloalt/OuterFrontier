using UnityEngine;
using UnityEngine.UI;

public class BrightnessBoxes : MonoBehaviour
{
    [SerializeField] Sprite emptySprite;
    [SerializeField] Sprite checkedSprite;

    [Tooltip("Nível inicial quando não há nada salvo (1 a número de caixas).")]
    [SerializeField] int defaultLevel = 2;

    [Tooltip("Chave do PlayerPrefs. Vazio = não salva.")]
    [SerializeField] string prefsKey = "gfx_brightness";

    [Header("Highlight (Hover do mouse OU foco do teclado)")]
    [SerializeField] Color normalColor = Color.white;
    [SerializeField] Color highlightColor = new Color(0.62f, 0.62f, 0.62f, 1f);
    [SerializeField] float highlightScaleMultiplier = 1.08f;
    [SerializeField] float highlightScaleSpeed = 12f;

    public OptionGroup.IntEvent onChanged;

    struct Box
    {
        public Image image;
        public RectTransform rect;
        public Vector3 baseScale;
        public bool hovered;
        public bool focused;
    }

    Box[] boxes;
    int selectedLevel = -1;

    void Awake()
    {
        int count = transform.childCount;
        boxes = new Box[count];

        for (int i = 0; i < count; i++)
        {
            Transform t = transform.GetChild(i);
            Box b = new Box();

            b.image = t.GetComponent<Image>();

            RectTransform rt = t as RectTransform;
            if (rt != null)
            {
                b.rect = rt;
                b.baseScale = rt.localScale;
            }

            Button btn = t.GetComponent<Button>();
            if (btn != null)
            {
                int level = i + 1;
                btn.onClick.AddListener(() => SetLevel(level, true));
            }

            OptionEntry relay = t.gameObject.GetComponent<OptionEntry>();
            if (relay == null) relay = t.gameObject.AddComponent<OptionEntry>();

            int idx = i;
            relay.onHoverEnter = () => { boxes[idx].hovered = true; ApplyVisual(idx); };
            relay.onHoverExit = () => { boxes[idx].hovered = false; ApplyVisual(idx); };
            relay.onSelect = () => { boxes[idx].focused = true; ApplyVisual(idx); };
            relay.onDeselect = () => { boxes[idx].focused = false; ApplyVisual(idx); };

            boxes[i] = b;
        }
    }

    void OnEnable()
    {
        int saved = string.IsNullOrEmpty(prefsKey)
            ? defaultLevel
            : PlayerPrefs.GetInt(prefsKey, defaultLevel);

        SetLevel(saved, false);

        if (boxes != null)
        {
            for (int i = 0; i < boxes.Length; i++)
            {
                boxes[i].hovered = false;
                boxes[i].focused = false;
                if (boxes[i].rect != null) boxes[i].rect.localScale = boxes[i].baseScale;
                ApplyVisual(i);
            }
        }
    }

    void Update()
    {
        if (boxes == null) return;

        for (int i = 0; i < boxes.Length; i++)
        {
            if (boxes[i].rect == null) continue;

            bool highlighted = boxes[i].hovered || boxes[i].focused;
            Vector3 targetScale = highlighted
                ? boxes[i].baseScale * highlightScaleMultiplier
                : boxes[i].baseScale;

            boxes[i].rect.localScale = Vector3.Lerp(
                boxes[i].rect.localScale, targetScale,
                Time.unscaledDeltaTime * highlightScaleSpeed);

            if (boxes[i].image != null)
            {
                Color targetColor = highlighted ? highlightColor : normalColor;
                boxes[i].image.color = Color.Lerp(
                    boxes[i].image.color, targetColor,
                    Time.unscaledDeltaTime * highlightScaleSpeed);
            }
        }
    }

    void ApplyVisual(int index)
    {
        if (boxes == null || index < 0 || index >= boxes.Length) return;

        bool highlighted = boxes[index].hovered || boxes[index].focused;
        if (boxes[index].image != null)
            boxes[index].image.color = highlighted ? highlightColor : normalColor;
    }

    public void SetLevel(int level, bool notify)
    {
        if (boxes == null || boxes.Length == 0) return;

        level = Mathf.Clamp(level, 1, boxes.Length);
        selectedLevel = level;

        for (int i = 0; i < boxes.Length; i++)
        {
            if (boxes[i].image != null)
                boxes[i].image.sprite = (i < level) ? checkedSprite : emptySprite;
        }

        if (notify)
        {
            if (!string.IsNullOrEmpty(prefsKey))
                PlayerPrefs.SetInt(prefsKey, level);

            if (onChanged != null) onChanged.Invoke(level);
        }
    }
}
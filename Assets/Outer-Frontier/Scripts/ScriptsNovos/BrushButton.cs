using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;
using TMPro;
using System.Collections;

[RequireComponent(typeof(Selectable))]
public class BrushButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerDownHandler
{
    [Header("Referências")]
    [SerializeField] Image brush;
    [SerializeField] Graphic label;

    [Header("Cores do texto")]
    [SerializeField] Color normalColor = Color.white;
    [SerializeField] Color selectedColor = Color.black;
    [SerializeField] Color disabledColor = new Color(0.45f, 0.45f, 0.45f, 1f);

    [Header("Pulinho ao selecionar")]
    [SerializeField] float selectedScale = 1.1f;
    [SerializeField] float selectedYOffset = 10f;
    [SerializeField] float animationSpeed = 15f;

    [Header("Efeito de Clique")]
    [SerializeField] float clickScale = 0.85f;
    [SerializeField] Color clickColor = new Color(0.7f, 0.7f, 0.7f, 1f);
    [SerializeField] float clickDownDuration = 0.05f;
    [SerializeField] float clickUpDuration = 0.15f;

    [Header("Opcional (abas de Configurações)")]
    [FormerlySerializedAs("keepHighlightWhileActive")]
    [SerializeField] GameObject keepHighlightWhileInside;

    public static bool SelectionLocked { get; set; } = false;

    Selectable selectable;
    bool selected;
    bool shown;
    bool interactableShown = true;

    RectTransform rect;
    Vector2 basePos;
    Vector3 baseScale;
    bool baseSaved;

    private float clickPulse = 1f;
    private Color originalBrushColor = Color.white;
    private Coroutine clickCoroutine;

    void Reset()
    {
        Transform b = transform.Find("Brush");
        if (b != null) brush = b.GetComponent<Image>();
        label = GetComponentInChildren<TMP_Text>();
        if (label == null) label = GetComponentInChildren<Text>();
    }

    void Awake()
    {
        selectable = GetComponent<Selectable>();
        if (brush != null)
        {
            brush.raycastTarget = false;
            originalBrushColor = brush.color;
        }
        rect = transform as RectTransform;
    }

    void OnEnable()
    {
        selected = false;
        SaveBase();
        if (rect != null && baseSaved)
        {
            rect.anchoredPosition = basePos;
            rect.localScale = baseScale;
        }
        clickPulse = 1f;
        if (brush != null) brush.color = originalBrushColor;
        Apply(Compute());
    }

    void OnDisable()
    {
        if (rect != null && baseSaved)
        {
            rect.anchoredPosition = basePos;
            rect.localScale = baseScale;
        }
        if (clickCoroutine != null)
        {
            StopCoroutine(clickCoroutine);
            clickCoroutine = null;
        }
        clickPulse = 1f;
        if (brush != null) brush.color = originalBrushColor;
    }

    void SaveBase()
    {
        if (rect == null || baseSaved) return;
        basePos = rect.anchoredPosition;
        baseScale = rect.localScale;
        baseSaved = true;
    }

    void Update()
    {
        // OTIMIZADO: só consulta o EventSystem se necessário.
        // - Se tem keepHighlightWhileInside, precisa checar a cada frame.
        // - Se não, só precisa checar quando "selected" mudou ou interatividade mudou.
        bool inter = selectable == null || selectable.IsInteractable();
        bool needsEventSystemCheck = keepHighlightWhileInside != null;
        bool selectionChanged = selected != shown;

        if (needsEventSystemCheck || selectionChanged || inter != interactableShown)
        {
            bool on = Compute();
            if (on != shown || inter != interactableShown) Apply(on);
        }

        if (rect != null && baseSaved)
        {
            Vector3 targetScale = shown ? new Vector3(baseScale.x * selectedScale, baseScale.y * selectedScale, baseScale.z) : baseScale;
            targetScale *= clickPulse;
            Vector2 targetPos = shown ? basePos + new Vector2(0f, selectedYOffset) : basePos;
            rect.localScale = Vector3.Lerp(rect.localScale, targetScale, Time.unscaledDeltaTime * animationSpeed);
            rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition, targetPos, Time.unscaledDeltaTime * animationSpeed);
        }
    }

    bool Compute()
    {
        if (selectable != null && !selectable.IsInteractable()) return false;
        if (selected) return true;

        if (keepHighlightWhileInside != null)
        {
            EventSystem es = EventSystem.current;
            if (es != null)
            {
                GameObject current = es.currentSelectedGameObject;
                if (current != null && current.transform.IsChildOf(keepHighlightWhileInside.transform))
                    return true;
            }
        }
        return false;
    }

    void Apply(bool on)
    {
        shown = on;
        interactableShown = selectable == null || selectable.IsInteractable();
        if (brush != null) brush.enabled = on;
        if (label != null)
            label.color = !interactableShown ? disabledColor : (on ? selectedColor : normalColor);
    }

    public void OnSelect(BaseEventData eventData) { selected = true; RefreshNow(); }
    public void OnDeselect(BaseEventData eventData) { selected = false; RefreshNow(); }

    void RefreshNow()
    {
        if (!isActiveAndEnabled) return;
        bool on = Compute();
        if (on != shown) Apply(on);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (SelectionLocked) return;
        if (selectable != null && !selectable.IsInteractable()) return;
        if (EventSystem.current != null)   // NOVO: null check
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (selectable != null && !selectable.IsInteractable()) return;
        if (clickCoroutine != null) StopCoroutine(clickCoroutine);
        clickCoroutine = StartCoroutine(ClickPulseRoutine());
    }

    IEnumerator ClickPulseRoutine()
    {
        float t = 0f;
        while (t < clickDownDuration)
        {
            t += Time.unscaledDeltaTime;
            clickPulse = Mathf.Lerp(1f, clickScale, t / clickDownDuration);
            if (brush != null && brush.enabled)
                brush.color = Color.Lerp(originalBrushColor, clickColor, t / clickDownDuration);
            yield return null;
        }

        t = 0f;
        while (t < clickUpDuration)
        {
            t += Time.unscaledDeltaTime;
            clickPulse = Mathf.Lerp(clickScale, 1f, t / clickUpDuration);
            if (brush != null && brush.enabled)
                brush.color = Color.Lerp(clickColor, originalBrushColor, t / clickUpDuration);
            yield return null;
        }

        clickPulse = 1f;
        if (brush != null) brush.color = originalBrushColor;
        clickCoroutine = null;
    }
}
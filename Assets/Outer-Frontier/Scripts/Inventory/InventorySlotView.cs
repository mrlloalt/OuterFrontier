using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Click and drag/drop behavior for one generated inventory slot.</summary>
public sealed class InventorySlotView : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    [Header("Elementos visuais configuráveis no prefab")]
    [SerializeField] private Image background;
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI itemLabel;
    [SerializeField] private TextMeshProUGUI quantityLabel;
    [SerializeField] private TextMeshProUGUI numberLabel;
    [SerializeField] private Color selectedColor = new Color(0.48f, 0.32f, 0.17f, 1f);
    [SerializeField] private Color emptyColor = new Color(0.09f, 0.11f, 0.13f, 0.74f);

    private InventoryUI owner;
    private Color normalColor;
    private ItemType? item;
    private int index;
    private bool isEquipmentSlot;
    private Color colorBeforeDrag;
    private GameObject dragVisual;
    private RectTransform dragVisualRect;
    private Canvas rootCanvas;
    private CanvasGroup slotCanvasGroup;

    internal bool IsEquipmentSlot => isEquipmentSlot;
    internal bool HasItem => item.HasValue;
    internal int SlotIndex => index;
    internal ItemType Item => item.GetValueOrDefault();

    public void Configure(InventoryUI ui, Image image, bool equipmentSlot = false, int equipmentNumber = 0)
    {
        owner = ui;
        if (background == null) background = image;
        if (background != null) normalColor = background.color;
        isEquipmentSlot = equipmentSlot;

        EnsureIconImage();

        slotCanvasGroup = GetComponent<CanvasGroup>();
        if (slotCanvasGroup == null) slotCanvasGroup = gameObject.AddComponent<CanvasGroup>();
        slotCanvasGroup.blocksRaycasts = true;
        slotCanvasGroup.interactable = true;

        if (background != null) background.raycastTarget = true;
        if (iconImage != null) iconImage.raycastTarget = false;
        if (itemLabel != null) itemLabel.raycastTarget = false;
        if (quantityLabel != null) quantityLabel.raycastTarget = false;
        if (numberLabel != null) numberLabel.text = equipmentNumber.ToString();
        if (numberLabel != null) numberLabel.raycastTarget = false;
    }

    private void EnsureIconImage()
    {
        if (iconImage != null) return;

        Transform existing = transform.Find("ItemIcon");
        if (existing != null)
        {
            iconImage = existing.GetComponent<Image>();
            return;
        }

        GameObject iconGO = new GameObject("ItemIcon", typeof(RectTransform), typeof(Image));
        iconGO.transform.SetParent(transform, false);
        iconGO.transform.SetSiblingIndex(1); // Fica acima do fundo e abaixo dos textos

        RectTransform rt = iconGO.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(10f, 10f);
        rt.offsetMax = new Vector2(-10f, -10f);

        iconImage = iconGO.GetComponent<Image>();
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        iconImage.enabled = false;
    }

    public void SetItem(ItemType type, int count, string displayName, int slotIndex, bool selected)
    {
        EnsureIconImage();
        item = type;
        index = slotIndex;

        var def = ItemDatabase.Get(type);
        Sprite sprite = def != null ? def.icon : null;
        string finalName = (def != null && !string.IsNullOrWhiteSpace(def.displayName)) ? def.displayName : displayName;

        if (sprite != null && iconImage != null)
        {
            iconImage.sprite = sprite;
            iconImage.enabled = true;
            itemLabel.text = ""; // Esconde o texto quando há ícone 2D
        }
        else
        {
            if (iconImage != null) iconImage.enabled = false;
            itemLabel.text = finalName; // Mostra texto caso o ícone ainda não tenha sido cadastrado
        }

        quantityLabel.text = "× " + count;
        background.color = selected ? selectedColor : normalColor;
    }

    public void SetEmpty(int slotIndex, string emptyLabel = "")
    {
        EnsureIconImage();
        item = null;
        index = slotIndex;
        if (iconImage != null)
        {
            iconImage.sprite = null;
            iconImage.enabled = false;
        }
        itemLabel.text = emptyLabel;
        quantityLabel.text = "";
        background.color = emptyColor;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!item.HasValue || owner == null) return;

        owner.SelectItem(item.Value);

        if (eventData.button == PointerEventData.InputButton.Right && ItemContextMenu.Instance != null)
        {
            ItemContextMenu.Instance.Show(this, eventData.position);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        // Ignora botão direito/meio e impede criar cópia duplicada
        if (eventData.button != PointerEventData.InputButton.Left || !item.HasValue || dragVisual != null)
            return;

        colorBeforeDrag = background.color;
        slotCanvasGroup.alpha = 0.25f;
        background.color = new Color(colorBeforeDrag.r, colorBeforeDrag.g, colorBeforeDrag.b, 0.45f);
        CreateDragVisual(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || dragVisual == null)
            return;

        UpdateDragVisualPosition(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        CleanupDragVisual();
        if (owner != null) owner.UpdateUI();
    }

    private void OnDisable()
    {
        // Destrói o preview se o inventário ou baú fechar durante um arraste
        CleanupDragVisual();
    }

    private void CleanupDragVisual()
    {
        if (item.HasValue && background != null) background.color = colorBeforeDrag;
        if (slotCanvasGroup != null) slotCanvasGroup.alpha = 1f;
        if (dragVisual != null)
        {
            Destroy(dragVisual);
            dragVisual = null;
        }
        dragVisualRect = null;
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        InventorySlotView source = eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<InventorySlotView>() : null;
        if (source != null && source.item.HasValue && owner != null) owner.HandleSlotDrop(source, this);
    }

    private void CreateDragVisual(PointerEventData eventData)
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        rootCanvas = canvas != null ? canvas.rootCanvas : null;
        if (rootCanvas == null) return;

        dragVisual = Instantiate(gameObject, rootCanvas.transform, false);
        dragVisual.name = "DraggedItemPreview";
        InventorySlotView copiedBehavior = dragVisual.GetComponent<InventorySlotView>();
        if (copiedBehavior != null) Destroy(copiedBehavior);
        CanvasGroup canvasGroup = dragVisual.GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = dragVisual.AddComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
        canvasGroup.alpha = 1f;

        Image ghostImage = dragVisual.GetComponent<Image>();
        if (ghostImage != null)
        {
            ghostImage.raycastTarget = false;
            Color ghostColor = colorBeforeDrag;
            ghostColor.a = 0.98f;
            ghostImage.color = ghostColor;
        }

        dragVisualRect = dragVisual.GetComponent<RectTransform>();
        RectTransform sourceRect = GetComponent<RectTransform>();
        dragVisualRect.anchorMin = new Vector2(0.5f, 0.5f);
        dragVisualRect.anchorMax = new Vector2(0.5f, 0.5f);
        dragVisualRect.pivot = new Vector2(0.5f, 0.5f);
        dragVisualRect.sizeDelta = sourceRect.rect.size;
        dragVisualRect.localScale = Vector3.one;
        UpdateDragVisualPosition(eventData);
    }

    private void UpdateDragVisualPosition(PointerEventData eventData)
    {
        if (dragVisualRect == null || rootCanvas == null) return;
        RectTransform canvasRect = rootCanvas.transform as RectTransform;
        Camera eventCamera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
        if (canvasRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, eventData.position, eventCamera, out Vector2 localPoint))
            dragVisualRect.anchoredPosition = localPoint;
    }
}
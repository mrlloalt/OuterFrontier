using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Slider))]
public class VolumeSlider : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler // Escuta o clique e a soltura
{
    [Header("Canal")]
    [Tooltip("Master = Volume Geral | Music = Volume da Música | Sfx = Volume dos efeitos sonoros")]
    [SerializeField] VolumeChannel channel = VolumeChannel.Master;

    [Header("Texto")]
    [SerializeField] string title = "Volume Geral";
    [SerializeField] TMP_Text label;

    [Header("Áudio")]
    [Tooltip("MainAudioMixer. Necessário para Music e Sfx.")]
    [SerializeField] AudioMixer mixer;

    [Header("Feedback Visual")]
    [SerializeField] Color handleNormalColor = Color.white;
    [SerializeField] Color handleHoverColor = new Color(0.62f, 0.62f, 0.62f, 1f);
    [SerializeField] float handleHoverScaleMultiplier = 1.2f;
    [SerializeField] float handleHoverSpeed = 12f;

    Slider slider;
    Image handleImage;
    Vector3 handleBaseScale;

    // Controla o visual apenas pelo mouse
    bool hovered;
    bool isDragging;

    // O visual fica ativo APENAS se o mouse estiver em cima OU se estiver arrastando
    bool Highlighted => hovered || isDragging;

    void Awake()
    {
        slider = GetComponent<Slider>();

        if (slider.handleRect != null)
        {
            handleImage = slider.handleRect.GetComponent<Image>();
            handleBaseScale = slider.handleRect.localScale;
        }
    }

    void OnEnable()
    {
        slider.onValueChanged.AddListener(OnChanged);
        slider.SetValueWithoutNotify(VolumeSettings.Load(channel));
        RefreshLabel(slider.value);

        hovered = false;
        isDragging = false;
        if (slider.handleRect != null) slider.handleRect.localScale = handleBaseScale;
        if (handleImage != null) handleImage.color = handleNormalColor;
    }

    void OnDisable()
    {
        slider.onValueChanged.RemoveListener(OnChanged);

        hovered = false;
        isDragging = false;
        if (slider.handleRect != null) slider.handleRect.localScale = handleBaseScale;
        if (handleImage != null) handleImage.color = handleNormalColor;
    }

    void Update()
    {
        if (slider.handleRect == null) return;

        Vector3 targetScale = Highlighted
            ? handleBaseScale * handleHoverScaleMultiplier
            : handleBaseScale;

        slider.handleRect.localScale = Vector3.Lerp(
            slider.handleRect.localScale, targetScale,
            Time.unscaledDeltaTime * handleHoverSpeed);

        if (handleImage != null)
        {
            Color target = Highlighted ? handleHoverColor : handleNormalColor;
            handleImage.color = Color.Lerp(
                handleImage.color, target,
                Time.unscaledDeltaTime * handleHoverSpeed);
        }
    }

    // --- Eventos de Mouse ---
    public void OnPointerEnter(PointerEventData e) => hovered = true;
    public void OnPointerExit(PointerEventData e) => hovered = false;

    public void OnPointerDown(PointerEventData e) => isDragging = true;
    public void OnPointerUp(PointerEventData e) => isDragging = false;
    // -----------------------

    void OnChanged(float val)
    {
        RefreshLabel(val);
        VolumeSettings.Apply(channel, val, mixer);
        VolumeSettings.Save(channel, val);
    }

    void RefreshLabel(float val)
    {
        if (label != null)
            label.text = title + " (" + Mathf.RoundToInt(val * 100f) + "%)";
    }
}
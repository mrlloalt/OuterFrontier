using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Barra fina que mostra a carga da lanterna.
/// Aparece quando a lanterna está ligada; quando desliga, fica visível
/// por alguns segundos e some com fade.
///
/// A cor vai ficando vermelha gradualmente conforme a bateria cai.
/// </summary>
public class BatteryBarUI : MonoBehaviour
{
    [Header("Referências")]
    [Tooltip("Image do preenchimento (Type = Filled, Horizontal).")]
    public Image fill;

    [Tooltip("Lanterna do player. Se vazio, procura no Player ao iniciar.")]
    public Flashlight flashlight;

    [Header("Cores")]
    public Color normalColor = new Color(0.92f, 0.86f, 0.55f, 1f);
    public Color lowColor = new Color(0.85f, 0.28f, 0.2f, 1f);

    [Range(0f, 1f)]
    [Tooltip("Percentual onde a cor já está totalmente vermelha.")]
    public float criticalThreshold = 0.2f;

    [Range(0f, 1f)]
    [Tooltip("Percentual onde a cor COMEÇA a puxar pro vermelho. " +
             "Ex: 0.5 = a partir de 50% já vai mudando gradualmente.")]
    public float colorTransitionStart = 0.5f;

    [Header("Piscar quando baixa")]
    public bool blinkWhenLow = true;
    public float blinkSpeed = 6f;

    [Header("Visibilidade")]
    [Tooltip("Tempo que a barra fica visível depois de desligar a lanterna.")]
    public float lingerAfterOff = 2f;

    public float fadeInDuration = 0.2f;
    public float fadeOutDuration = 0.5f;

    CanvasGroup canvasGroup;
    float hideTimer;
    bool wasOn;

    void Awake()
    {
        if (flashlight == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                flashlight = player.GetComponent<Flashlight>();
        }

        if (fill != null)
        {
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        }

        // CanvasGroup controla o fade
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        // Começa invisível
        hideTimer = 0f;
        wasOn = false;
    }

    void Update()
    {
        if (fill == null || flashlight == null) return;

        // Atualiza fill e cor sempre (mesmo invisível)
        float pct = flashlight.BatteryPercent;
        fill.fillAmount = pct;
        UpdateColor(pct);

        // Visibilidade
        UpdateVisibility();
    }

    // =========================================================
    // COR
    // =========================================================

    void UpdateColor(float pct)
    {
        // Transição gradual de normalColor (100%) pra lowColor (0%)
        float t = Mathf.InverseLerp(
            0f,
            Mathf.Max(0.0001f, colorTransitionStart),
            pct
        );

        Color targetColor = Color.Lerp(lowColor, normalColor, t);

        // Piscar quando já passou do crítico
        if (blinkWhenLow && pct <= criticalThreshold)
        {
            float blink = 0.5f + 0.5f * Mathf.Sin(Time.time * blinkSpeed);
            targetColor.a = Mathf.Lerp(0.4f, 1f, blink);
        }

        fill.color = targetColor;
    }

    // =========================================================
    // VISIBILIDADE
    // =========================================================

    void UpdateVisibility()
    {
        bool isOn = flashlight.IsOn;

        if (isOn)
        {
            // Lanterna ligada: sempre visível
            hideTimer = lingerAfterOff;
            FadeTo(1f, fadeInDuration);
            wasOn = true;
        }
        else
        {
            if (wasOn && hideTimer > 0f)
            {
                // Contando o tempo de linger - fica visível
                hideTimer -= Time.unscaledDeltaTime;
                FadeTo(1f, fadeInDuration);
            }
            else
            {
                // Linger acabou: fade out
                FadeTo(0f, fadeOutDuration);
                wasOn = false;
            }
        }
    }

    void FadeTo(float target, float duration)
    {
        if (canvasGroup == null) return;

        if (duration <= 0f)
        {
            canvasGroup.alpha = target;
            return;
        }

        float step = Time.unscaledDeltaTime / duration;
        canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, target, step);
    }
}
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class BossWarningOverlay : MonoBehaviour
{
    [Header("Vinheta")]
    public Image vignette;
    public Sprite vignetteSprite;

    [Header("Progressão")]
    public float duration = 0f;

    [Tooltip("Escala no INÍCIO (buraco grande).")]
    public float startScale = 8f;

    [Tooltip("Escala no FIM (buraco pequeno, mais perto do centro).")]
    public float endScale = 2f; // Diminuído de 3f para 2f para fechar mais o cerco

    [Header("Comportamento ao Esconder")]
    [Tooltip("Escala da vinheta quando o jogador está escondido (mantém o cerco fechado).")]
    public float hidingScale = 3f;

    [Tooltip("Velocidade que a vinheta se ajusta ao esconder/sair.")]
    public float visualChangeSpeed = 2f;

    [Header("Pulso (batimento)")]
    public float pulseBPM = 72f;
    [Range(0f, 0.3f)] public float pulseScaleAmount = 0.05f;
    [Range(0f, 0.5f)] public float pulseAlphaAmount = 0.15f;

    [Header("Alert Icon (!!!)")]
    public RectTransform alertRoot;
    public Vector3 alertWorldOffset = new Vector3(0f, 2.5f, 0f);
    public float alertBobAmount = 0.15f;
    public float alertBobSpeed = 3f;

    [Header("Fade in/out")]
    public float fadeInDuration = 0.4f;
    public float fadeOutDuration = 0.6f;

    CanvasGroup canvasGroup;
    Canvas parentCanvas;
    RectTransform canvasRect;
    Transform player;
    Camera cam;

    bool active = false;
    float progress = 0f;
    float currentBaseScale;
    float effectiveDuration = 10f;
    Coroutine fadeCoroutine;

    void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null)
            canvasRect = parentCanvas.GetComponent<RectTransform>();

        SetupVignette();

        if (alertRoot != null)
            alertRoot.gameObject.SetActive(false);

        cam = Camera.main;
        currentBaseScale = startScale;
    }

    void SetupVignette()
    {
        if (vignette == null) return;

        if (vignetteSprite != null)
            vignette.sprite = vignetteSprite;
        else if (vignette.sprite == null)
            vignette.sprite = GenerateVignetteSprite();

        RectTransform vRect = vignette.rectTransform;
        vRect.anchorMin = new Vector2(0.5f, 0.5f);
        vRect.anchorMax = new Vector2(0.5f, 0.5f);
        vRect.pivot = new Vector2(0.5f, 0.5f);
        vRect.anchoredPosition = Vector2.zero;

        vignette.raycastTarget = false;
        vignette.color = new Color(0f, 0f, 0f, 1f);
    }

    void Update()
    {
        if (!active) return;

        UpdateProgress();
        UpdateVignette();
        UpdateAlert();
    }

    void UpdateProgress()
    {
        // O timer lógico sempre avança
        float normalSpeed = effectiveDuration > 0f ? 1f / effectiveDuration : 1f;
        progress = Mathf.MoveTowards(progress, 1f, Time.deltaTime * normalSpeed);

        // Se estiver escondido, a vinheta se mantém em um tamanho fixo (hidingScale).
        // Se não, ela cresce de startScale até endScale.
        float targetScale = HidingSpot.PlayerIsHiding
            ? hidingScale
            : Mathf.Lerp(startScale, endScale, progress);

        currentBaseScale = Mathf.MoveTowards(currentBaseScale, targetScale, visualChangeSpeed * Time.deltaTime);
    }

    void UpdateVignette()
    {
        if (vignette == null) return;

        float canvasDiag = canvasRect != null
            ? canvasRect.rect.size.magnitude * 1.2f
            : Mathf.Sqrt(Screen.width * Screen.width + Screen.height * Screen.height) * 1.2f;

        float hb = HeartbeatPattern(Time.time);
        float scaleWithPulse = currentBaseScale * (1f + hb * pulseScaleAmount);

        vignette.rectTransform.sizeDelta = new Vector2(
            canvasDiag * scaleWithPulse,
            canvasDiag * scaleWithPulse
        );

        float alpha = 1f - (hb * pulseAlphaAmount);
        vignette.color = new Color(0f, 0f, 0f, alpha);
    }

    void UpdateAlert()
    {
        if (alertRoot == null) return;

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
            else return;
        }

        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Vector3 worldPos = player.position + alertWorldOffset;
        Vector3 screenPos = cam.WorldToScreenPoint(worldPos);

        if (screenPos.z <= 0f)
        {
            if (alertRoot.gameObject.activeSelf)
                alertRoot.gameObject.SetActive(false);
            return;
        }

        float bob = Mathf.Sin(Time.time * alertBobSpeed) * alertBobAmount;
        screenPos.y += bob;

        Vector2 localPoint;

        if (parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, screenPos, null, out localPoint
            );
        }
        else
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, screenPos, parentCanvas.worldCamera, out localPoint
            );
        }

        alertRoot.anchoredPosition = localPoint;

        if (!alertRoot.gameObject.activeSelf)
            alertRoot.gameObject.SetActive(true);
    }

    float HeartbeatPattern(float t)
    {
        if (pulseBPM <= 0f) return 0f;

        float beatPeriod = 60f / pulseBPM;
        float phase = (t % beatPeriod) / beatPeriod;

        float lub = Mathf.Exp(-Mathf.Pow((phase - 0f) * 15f, 2f));
        float dub = 0.7f * Mathf.Exp(-Mathf.Pow((phase - 0.25f) * 15f, 2f));

        return Mathf.Clamp01(lub + dub);
    }

    public void ShowWarning()
    {
        if (active) return;
        gameObject.SetActive(true);
        active = true;
        progress = 0f;
        currentBaseScale = startScale;

        effectiveDuration = duration > 0f
            ? duration
            : (BossEncounterManager.Instance != null
                ? BossEncounterManager.Instance.warningDuration
                : 10f);

        if (alertRoot != null) alertRoot.gameObject.SetActive(true);

        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);   // NOVO
        fadeCoroutine = StartCoroutine(FadeIn());                  // NOVO
    }

    public void HideWarning()
    {
        if (!active) return;
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);   // NOVO
        fadeCoroutine = StartCoroutine(FadeOutAndHide());          // NOVO
    }

    IEnumerator FadeIn()
    {
        float t = 0f;
        while (t < fadeInDuration)
        {
            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Clamp01(t / fadeInDuration);
            yield return null;
        }
        canvasGroup.alpha = 1f;
        fadeCoroutine = null;   // NOVO
    }

    IEnumerator FadeOutAndHide()
    {
        float startAlpha = canvasGroup.alpha;
        float t = 0f;
        while (t < fadeOutDuration)
        {
            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, t / fadeOutDuration);
            yield return null;
        }
        canvasGroup.alpha = 0f;
        active = false;
        progress = 0f;
        if (alertRoot != null) alertRoot.gameObject.SetActive(false);
        fadeCoroutine = null;   // NOVO
    }

    public static Sprite GenerateVignetteSprite(
        int size = 512,
        float innerRadius = 0.06f,
        float outerRadius = 0.18f
    )
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float maxDist = size / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 pos = new Vector2(x + 0.5f, y + 0.5f);
                float dist = Vector2.Distance(pos, center) / maxDist;

                float alpha = Mathf.SmoothStep(
                    0f, 1f,
                    Mathf.InverseLerp(innerRadius, outerRadius, dist)
                );

                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
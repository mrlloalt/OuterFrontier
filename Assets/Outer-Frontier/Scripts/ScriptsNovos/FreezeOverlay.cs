using UnityEngine;
using UnityEngine.UI;

// Coloque num objeto vazio com RectTransform esticado na tela toda (filho do Canvas do HUD).
// Arraste os 6 sprites hud_congelamento_0..5 (em ordem) para o campo Stages.
// O gelo cresce das bordas/cantos até o centro conforme o calor cai.
public class FreezeOverlay : MonoBehaviour
{
    [Header("Referências")]
    public PlayerWarmth playerWarmth;
    [Tooltip("Sprites em ordem: 0 = aparece primeiro (cantos), último = mais perto do centro.")]
    public Sprite[] stages;

    [Header("Efeito")]
    [Range(0f, 1f)] public float startAtWarmth = 0.6f;
    [Range(0f, 1f)] public float fullAtWarmth = 0.05f;
    [Range(0f, 1f)] public float maxAlpha = 1f;
    public float fadeSpeed = 0.6f;

    [Header("Pulsação")]
    public float pulseAmount = 0.07f;
    public float pulseSpeed = 1.5f;

    Image[] layers;
    float progress;

    void Awake()
    {
        layers = new Image[stages.Length];
        for (int i = 0; i < stages.Length; i++)
        {
            var go = new GameObject("Frost_" + i, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = stages[i];
            img.raycastTarget = false;
            img.color = new Color(1, 1, 1, 0);
            layers[i] = img;
        }
        if (playerWarmth == null) playerWarmth = FindFirstObjectByType<PlayerWarmth>();
    }

    void Update()
    {
        if (playerWarmth == null) { playerWarmth = FindFirstObjectByType<PlayerWarmth>(); return; }

        float ratio = playerWarmth.currentWarmth / playerWarmth.maxWarmth;
        float target = Mathf.Clamp01(Mathf.InverseLerp(startAtWarmth, fullAtWarmth, ratio));
        progress = Mathf.MoveTowards(progress, target, fadeSpeed * Time.unscaledDeltaTime);

        float pulse = progress > 0.8f
            ? 1f - pulseAmount * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed))
            : 1f;

        int n = layers.Length;
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Clamp01(progress * n - i) * maxAlpha * pulse;
            layers[i].color = new Color(1, 1, 1, a);
        }
    }
}

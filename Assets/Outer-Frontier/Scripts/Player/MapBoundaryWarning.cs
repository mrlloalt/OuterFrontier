using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class MapBoundaryWarning : MonoBehaviour
{
    [Header("Limites da SampleScene (posições das paredes invisíveis)")]
    [SerializeField] private float minX = -42202f;
    [SerializeField] private float maxX = 39615f;
    [SerializeField] private float minZ = -18364f;

    [Header("Aviso e penalidade")]
    [SerializeField] private int warningBlinks = 3;
    [SerializeField] private float blinkHalfDuration = 0.25f;
    [SerializeField] private float returnTime = 5f;
    [SerializeField] private string warningMessage = "PERIGO: VOCÊ ESTÁ SAINDO DA ÁREA SEGURA!";

    private PlayerWarmth playerWarmth;
    private Coroutine boundaryRoutine;
    private TextMeshProUGUI warningText;
    private Canvas warningCanvas;
    private bool isOutside;

    private void Awake()
    {
        playerWarmth = GetComponent<PlayerWarmth>();
        CreateWarningUI();
    }

    private void Update()
    {
        bool outsideNow = transform.position.x < minX ||
                          transform.position.x > maxX ||
                          transform.position.z < minZ;

        if (outsideNow == isOutside) return;

        isOutside = outsideNow;
        if (isOutside)
        {
            if (boundaryRoutine != null) StopCoroutine(boundaryRoutine);
            boundaryRoutine = StartCoroutine(OutOfBoundsRoutine());
        }
        else
        {
            if (boundaryRoutine != null)
            {
                StopCoroutine(boundaryRoutine);
                boundaryRoutine = null;
            }

            if (warningCanvas != null) warningCanvas.enabled = false;
        }
    }

    private IEnumerator OutOfBoundsRoutine()
    {
        if (warningCanvas == null || warningText == null) yield break;

        warningCanvas.enabled = true;
        warningText.text = warningMessage;

        // Pisca somente o aviso, três vezes. A tela e o personagem não piscam.
        for (int i = 0; i < warningBlinks; i++)
        {
            warningText.enabled = true;
            yield return new WaitForSeconds(blinkHalfDuration);
            warningText.enabled = false;
            yield return new WaitForSeconds(blinkHalfDuration);
        }

        // Depois das piscadas, o aviso permanece estável enquanto o calor acaba.
        warningText.enabled = true;
        float remaining = returnTime;

        while (remaining > 0f && isOutside)
        {
            float delta = Time.deltaTime;
            remaining -= delta;

            if (playerWarmth != null)
            {
                playerWarmth.currentWarmth = Mathf.MoveTowards(
                    playerWarmth.currentWarmth, 0f,
                    (playerWarmth.maxWarmth / Mathf.Max(returnTime, 0.01f)) * delta);
            }

            warningText.text = warningMessage + "\nRETORNE À ÁREA SEGURA — " +
                               Mathf.CeilToInt(Mathf.Max(0f, remaining)) + "s";
            yield return null;
        }

        if (isOutside)
        {
            if (playerWarmth != null) playerWarmth.currentWarmth = 0f;
            if (GameOverManager.Instance != null)
                GameOverManager.Instance.ShowGameOver();
        }

        boundaryRoutine = null;
    }

    private void CreateWarningUI()
    {
        GameObject canvasObject = new GameObject(
            "MapBoundaryWarningCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster), typeof(CanvasGroup), typeof(TextMeshProUGUI));

        canvasObject.layer = LayerMask.NameToLayer("UI");
        warningCanvas = canvasObject.GetComponent<Canvas>();
        warningCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        warningCanvas.sortingOrder = 310;
        warningCanvas.enabled = false;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GraphicRaycaster raycaster = canvasObject.GetComponent<GraphicRaycaster>();
        raycaster.enabled = false;

        CanvasGroup group = canvasObject.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        RectTransform rect = canvasObject.GetComponent<RectTransform>();
        // Fica logo acima da hotbar, próximo à linha de bateria da lanterna.
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 275f);
        rect.sizeDelta = new Vector2(1700f, 150f);

        warningText = canvasObject.GetComponent<TextMeshProUGUI>();
        CraftingSceneView dialogueView = FindAnyObjectByType<CraftingSceneView>();
        warningText.font = dialogueView != null && dialogueView.DialogueFont != null
            ? dialogueView.DialogueFont
            : TMP_Settings.defaultFontAsset;
        warningText.fontSize = 42f;
        warningText.fontStyle = FontStyles.Bold;
        warningText.color = new Color(1f, 0.18f, 0.12f, 1f);
        warningText.alignment = TextAlignmentOptions.Center;
        warningText.textWrappingMode = TextWrappingModes.Normal;
        warningText.raycastTarget = false;
        warningText.enabled = true;
    }

    private void OnDestroy()
    {
        if (boundaryRoutine != null) StopCoroutine(boundaryRoutine);
        if (warningCanvas != null) Destroy(warningCanvas.gameObject);
    }
}

using System.Collections;
using TMPro;
using UnityEngine;

public class SimpleDialogueUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    [Header("Referências")]
    public CraftingSceneView sceneView;

    [Header("Configurações")]
    public float typingSpeed = 0.03f;
    public float fadeDuration = 0.5f;

    private CanvasGroup canvasGroup;
    private TextMeshProUGUI dialogueText;
    private GameObject uiInstance;
    private bool isTyping;
    private bool canAdvance;
    private string currentFullText = string.Empty;
    private Coroutine typingCoroutine;
    private Coroutine fadeCoroutine;

    private void Awake()
    {
        SetupUI();
        Hide();
    }

    private void SetupUI()
    {
        if (sceneView == null) sceneView = GetComponentInParent<CraftingSceneView>();
        if (sceneView == null) sceneView = FindAnyObjectByType<CraftingSceneView>();
        if (sceneView == null)
        {
            Debug.LogError("[SimpleDialogueUI] CraftingSceneView não encontrado.", this);
            return;
        }

        uiInstance = sceneView.CreateInterface();
        if (uiInstance == null)
        {
            Debug.LogError("[SimpleDialogueUI] Não foi possível criar a interface de diálogo.", this);
            return;
        }

        CraftingNpcUIReferences uiRefs = uiInstance.GetComponent<CraftingNpcUIReferences>();
        if (uiRefs != null && uiRefs.homePanel != null)
            uiRefs.homePanel.SetActive(false);

        canvasGroup = uiInstance.GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = uiInstance.AddComponent<CanvasGroup>();

        if (uiRefs != null)
        {
            dialogueText = uiRefs.conversationText;
            if (dialogueText != null)
            {
                dialogueText.text = string.Empty;
                dialogueText.fontSize = 46f;
            }
        }

        if (dialogueText == null)
            Debug.LogError("[SimpleDialogueUI] O campo conversationText não foi criado pela interface.", this);
    }

    public void Show(bool fadeIn = false)
    {
        if (uiInstance == null || canvasGroup == null || dialogueText == null)
        {
            Debug.LogError("[SimpleDialogueUI] Show chamado sem uma UI válida.", this);
            return;
        }

        StopFade();
        IsOpen = true;
        uiInstance.SetActive(true);
        canvasGroup.alpha = fadeIn ? 0f : 1f;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;

        if (fadeIn)
            fadeCoroutine = StartCoroutine(FadeRoutine(0f, 1f, 0.25f));
    }

    public void Hide()
    {
        StopFade();
        StopTyping();
        IsOpen = false;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        if (uiInstance != null)
            uiInstance.SetActive(false);
    }

    public void SetText(string text)
    {
        if (dialogueText == null) return;

        StopTyping();
        currentFullText = text ?? string.Empty;
        canAdvance = false;
        isTyping = true;
        typingCoroutine = StartCoroutine(TypeText());
    }

    private IEnumerator TypeText()
    {
        dialogueText.text = string.Empty;

        foreach (char character in currentFullText)
        {
            dialogueText.text += character;
            yield return WaitUnpaused(Mathf.Max(0f, typingSpeed));
        }

        typingCoroutine = null;
        isTyping = false;
        canAdvance = true;
    }

    // O primeiro toque apenas completa a digitação. O próximo avança a fala.
    public bool TryAdvance()
    {
        if (!IsOpen || PauseManager.IsPaused || dialogueText == null) return false;

        if (isTyping)
        {
            StopTyping();
            dialogueText.text = currentFullText;
            canAdvance = true;
            return false;
        }

        if (!canAdvance) return false;

        canAdvance = false;
        return true;
    }

    public void FadeOut()
    {
        if (canvasGroup == null) return;
        StopFade();
        fadeCoroutine = StartCoroutine(FadeRoutine(canvasGroup.alpha, 0f));
    }

    public void FadeIn()
    {
        if (uiInstance == null || canvasGroup == null) return;
        StopFade();
        uiInstance.SetActive(true);
        IsOpen = true;
        fadeCoroutine = StartCoroutine(FadeRoutine(canvasGroup.alpha, 1f));
    }

    private IEnumerator FadeRoutine(float start, float end, float durationOverride = -1f)
    {
        canvasGroup.blocksRaycasts = end > 0f;
        canvasGroup.interactable = end > 0f;

        float duration = Mathf.Max(0.01f, durationOverride > 0f ? durationOverride : fadeDuration);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (!PauseManager.IsPaused)
                elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(start, end, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        canvasGroup.alpha = end;
        if (end <= 0f)
        {
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }
        fadeCoroutine = null;
    }

    private IEnumerator WaitUnpaused(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (!PauseManager.IsPaused)
                elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private void StopTyping()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }
        isTyping = false;
    }

    private void StopFade()
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }
    }

    private void OnDestroy()
    {
        if (uiInstance != null)
            Destroy(uiInstance);
        if (IsOpen) IsOpen = false;
    }
}
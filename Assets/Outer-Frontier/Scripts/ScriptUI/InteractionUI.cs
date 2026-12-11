using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class InteractionUI : MonoBehaviour
{
    public static InteractionUI Instance;

    [Header("Referências da UI")]
    public GameObject promptObject;
    public TMP_Text promptText;
    public TMP_Text actionText;
    public UnityEngine.UI.Image cooldownFill;

    [Header("Configurações")]
    public Vector3 offset = new Vector3(0f, 2f, 0f);

    [Header("Flutuação (Bobbing)")]
    public float bobSpeed = 3f;
    public float bobAmount = 10f;

    private List<IInteractable> nearbyInteractables = new List<IInteractable>();
    private IInteractable currentInteractable;
    private Transform currentTarget;

    private UnityEngine.UI.Image mainRingImage;
    private CanvasGroup promptCanvasGroup;
    private bool isForcedHidden = false;
    private Coroutine fadeCoroutine;

    private Camera mainCamera;
    private RectTransform parentCanvasRect;
    private Transform playerTransform;
    private Canvas parentCanvas;
    private Camera canvasCamera;

    void Awake()
    {
        Instance = this;
        mainCamera = Camera.main;

        if (promptObject != null)
        {
            parentCanvas = promptObject.GetComponentInParent<Canvas>();
            if (parentCanvas != null)
            {
                parentCanvasRect = parentCanvas.GetComponent<RectTransform>();
                canvasCamera = parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? null
                    : parentCanvas.worldCamera;
            }

            mainRingImage = promptObject.GetComponent<UnityEngine.UI.Image>();
            promptCanvasGroup = promptObject.GetComponent<CanvasGroup>();
            if (promptCanvasGroup == null)
                promptCanvasGroup = promptObject.AddComponent<CanvasGroup>();
        }

        if (promptText == null && promptObject != null)
            promptText = promptObject.GetComponentInChildren<TMP_Text>(true);
    }

    void Start()
    {
        HidePrompt();
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) playerTransform = player.transform;
    }

    void Update()
    {
        if (isForcedHidden) return;

        if (PauseManager.IsPaused || InventoryUI.IsOpen || WalkieTalkieUI.IsOpen || CraftingNpc.IsMenuOpen || SimpleDialogueUI.IsOpen)
        {
            StopCurrentHold();
            HidePrompt();
            return;
        }

        UpdateClosestTarget();

        if (currentTarget != null && currentInteractable != null)
        {
            // Verifica se é um objeto de segurar (ex: Ponto de Oxigênio)
            if (currentInteractable is IHoldInteractable holdTarget)
            {
                if (KeyBindings.GetDown(GameAction.Interact)) holdTarget.OnHoldStart();
                if (KeyBindings.GetHeld(GameAction.Interact)) holdTarget.OnHoldUpdate();
                if (KeyBindings.GetUp(GameAction.Interact)) holdTarget.OnHoldEnd();
            }
            else
            {
                // Interação normal (apertar uma vez)
                if (KeyBindings.GetDown(GameAction.Interact))
                {
                    currentInteractable.Interact();
                }
            }
        }
    }

    void UpdateClosestTarget()
    {
        if (nearbyInteractables.Count == 0)
        {
            StopCurrentHold();
            HidePrompt();
            return;
        }

        if (playerTransform == null) return;

        IInteractable closest = null;
        float closestDistance = Mathf.Infinity;

        for (int i = nearbyInteractables.Count - 1; i >= 0; i--)
        {
            if (nearbyInteractables[i] as MonoBehaviour == null)
                nearbyInteractables.RemoveAt(i);
        }

        foreach (var interactable in nearbyInteractables)
        {
            MonoBehaviour mb = interactable as MonoBehaviour;
            if (mb == null || !mb.gameObject.activeInHierarchy) continue;

            float dist = Vector3.Distance(playerTransform.position, mb.transform.position);
            if (dist < closestDistance)
            {
                closestDistance = dist;
                closest = interactable;
            }
        }

        if (closest != null)
        {
            if (currentInteractable != closest)
            {
                StopCurrentHold(); // Se trocou de alvo, cancela o hold do antigo
                currentInteractable = closest;
                currentTarget = closest.GetInteractionTransform();
            }

            // Atualiza o texto do botão (E, ou a porcentagem)
            if (promptText != null)
            {
                string newPrompt = currentInteractable is IHoldInteractable hold ? hold.GetPromptText() : KeyBindings.Get(GameAction.Interact).DisplayName();
                if (promptText.text != newPrompt) promptText.text = newPrompt;
            }

            if (actionText != null)
            {
                string newActionName = currentInteractable.GetInteractionName();
                if (actionText.text != newActionName) actionText.text = newActionName;
            }

            if (cooldownFill != null)
            {
                float progress = currentInteractable.GetCooldownProgress();
                cooldownFill.enabled = progress < 1f;
                cooldownFill.fillAmount = progress;

                if (mainRingImage != null)
                    mainRingImage.enabled = progress >= 1f;
            }
        }
        else
        {
            StopCurrentHold();
            HidePrompt();
        }
    }

    void StopCurrentHold()
    {
        if (currentInteractable is IHoldInteractable holdTarget)
        {
            holdTarget.OnHoldEnd();
        }
    }

    void LateUpdate()
    {
        if (isForcedHidden) return;

        if (PauseManager.IsPaused || InventoryUI.IsOpen || WalkieTalkieUI.IsOpen || CraftingNpc.IsMenuOpen) return;

        if (currentTarget != null && promptObject != null && mainCamera != null && parentCanvasRect != null)
        {
            Vector3 worldPos = currentTarget.position + offset;
            Vector3 screenPos = mainCamera.WorldToScreenPoint(worldPos);

            if (screenPos.z > 0)
            {
                if (!promptObject.activeSelf) promptObject.SetActive(true);

                Vector2 localPoint;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    parentCanvasRect, screenPos, canvasCamera, out localPoint
                );

                float bobY = Mathf.Sin(Time.unscaledTime * bobSpeed) * bobAmount;
                promptObject.GetComponent<RectTransform>().localPosition = localPoint + new Vector2(0f, bobY);
            }
            else
            {
                if (promptObject.activeSelf) promptObject.SetActive(false);
            }
        }
    }

    public void ForceHidePrompt(float fadeDuration)
    {
        StopCurrentHold();
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        isForcedHidden = true;
        fadeCoroutine = StartCoroutine(FadeOutPromptRoutine(fadeDuration));
    }

    public void ResetForceHide()
    {
        isForcedHidden = false;
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }
        if (promptCanvasGroup != null) promptCanvasGroup.alpha = 1f;
    }

    IEnumerator FadeOutPromptRoutine(float duration)
    {
        if (promptObject == null || promptCanvasGroup == null) yield break;

        float startAlpha = promptCanvasGroup.alpha;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            promptCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, t / duration);
            yield return null;
        }

        promptCanvasGroup.alpha = 0f;
        promptObject.SetActive(false);

        currentTarget = null;
        currentInteractable = null;
    }

    public void AddNearby(IInteractable target)
    {
        if (!nearbyInteractables.Contains(target))
            nearbyInteractables.Add(target);
    }

    public void RemoveNearby(IInteractable target)
    {
        if (currentInteractable == target) StopCurrentHold();
        if (nearbyInteractables.Contains(target))
            nearbyInteractables.Remove(target);
    }

    public bool IsRegistered(IInteractable target)
    {
        return nearbyInteractables.Contains(target);
    }

    public void HidePrompt()
    {
        if (isForcedHidden) return;

        currentTarget = null;
        currentInteractable = null;
        if (promptObject != null) promptObject.SetActive(false);
        if (actionText != null) actionText.text = "";
        if (cooldownFill != null) cooldownFill.enabled = false;

        if (mainRingImage != null) mainRingImage.enabled = true;
    }
}
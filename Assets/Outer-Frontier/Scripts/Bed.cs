using System.Collections;
using UnityEngine;

public class Bed : MonoBehaviour, IInteractable
{
    [Header("Configuração")]
    public float interactionDistance = 2f;

    [Header("Fade")]
    public CanvasGroup fadeCanvas;
    public float fadeDuration = 0.5f;
    public float blackScreenDuration = 0.3f;

    private Transform player;
    private PlayerSanity playerSanity;
    private PlayerWarmth playerWarmth;
    private PlayerMovement playerMovement;

    private bool playerNearby = false;
    private bool sleeping = false;
    private bool registeredInUI = false;

    void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
            playerSanity = playerObject.GetComponent<PlayerSanity>();
            playerWarmth = playerObject.GetComponent<PlayerWarmth>();
            playerMovement = playerObject.GetComponent<PlayerMovement>();
        }

        if (fadeCanvas != null)
        {
            fadeCanvas.alpha = 0f;
            fadeCanvas.blocksRaycasts = false;
        }
    }

    public Transform GetInteractionTransform() => transform;

    public string GetInteractionName() => "Dormir";

    // NOVO: Cama não tem delay
    public float GetCooldownProgress() => 1f;

    void Update()
    {
        if (sleeping || player == null) return;

        float distance = Vector3.Distance(transform.position, player.position);
        playerNearby = distance <= interactionDistance;

        if (playerNearby && !registeredInUI)
        {
            if (InteractionUI.Instance != null) InteractionUI.Instance.AddNearby(this);
            registeredInUI = true;
        }
        else if (!playerNearby && registeredInUI)
        {
            if (InteractionUI.Instance != null) InteractionUI.Instance.RemoveNearby(this);
            registeredInUI = false;
        }
    }

    public void Interact()
    {
        if (!sleeping && playerNearby)
        {
            StartCoroutine(Sleep());
        }
    }

    IEnumerator Sleep()
    {
        sleeping = true;

        if (InteractionUI.Instance != null) InteractionUI.Instance.HidePrompt();
        if (playerMovement != null) playerMovement.enabled = false;

        yield return StartCoroutine(Fade(1f));
        yield return new WaitForSeconds(blackScreenDuration);

        if (playerSanity != null) playerSanity.ResetSanity();
        if (playerWarmth != null) playerWarmth.ResetWarmth();

        yield return StartCoroutine(Fade(0f));

        if (playerMovement != null) playerMovement.enabled = true;
        sleeping = false;
    }

    IEnumerator Fade(float targetAlpha)
    {
        if (fadeCanvas == null) yield break;

        float startAlpha = fadeCanvas.alpha;
        float elapsed = 0f;

        fadeCanvas.blocksRaycasts = true;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float percentage = elapsed / fadeDuration;
            fadeCanvas.alpha = Mathf.Lerp(startAlpha, targetAlpha, percentage);
            yield return null;
        }

        fadeCanvas.alpha = targetAlpha;

        if (targetAlpha == 0f) fadeCanvas.blocksRaycasts = false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);
    }
}
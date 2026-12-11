using UnityEngine;

public class HidingSpot : MonoBehaviour, IInteractable
{
    [Header("Referências")]
    public Transform hideSpot;
    public Transform bossSpawnPoint;

    [Header("Configuração")]
    public float exitCooldown = 2f;
    [Tooltip("Tempo após sair até poder se esconder de novo.")]
    public float enterCooldown = 2f;

    private bool playerInRange = false;
    public static bool PlayerIsHiding = false;
    public static Transform CurrentBossSpawnPoint;

    private bool isHiding = false;
    private float cooldownTimer = 0f;
    private float enterTimer = 0f;

    private Renderer[] playerRenderers;
    private PlayerMovement player;
    private Animator playerAnimator;
    private Vector3 originalPosition;
    private bool originalKinematic;          // NOVO
    private bool savedKinematic;             // NOVO

    void Awake()
    {
        PlayerIsHiding = false; isHiding = false;
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null) playerRenderers = playerObject.GetComponentsInChildren<Renderer>(true);
    }

    void Update()
    {
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
        if (enterTimer > 0f) enterTimer -= Time.deltaTime;
    }

    public Transform GetInteractionTransform() => transform;
    public string GetInteractionName() => isHiding ? "Sair do Esconderijo" : "Se Esconder";

    public float GetCooldownProgress()
    {
        if (!isHiding)
        {
            if (enterTimer <= 0f) return 1f;
            return 1f - Mathf.Clamp01(enterTimer / enterCooldown);
        }
        return 1f - Mathf.Clamp01(cooldownTimer / exitCooldown);
    }

    public void Interact()
    {
        if (!isHiding)
        {
            if (enterTimer > 0f) return;
            EnterHide();
        }
        else
        {
            if (cooldownTimer > 0f) return;
            if (BossEncounterManager.Instance != null && BossEncounterManager.Instance.BossIsSearching) return;
            ExitHide();
        }
    }

    void EnterHide()
    {
        if (player == null) return;
        isHiding = true; PlayerIsHiding = true; CurrentBossSpawnPoint = bossSpawnPoint;
        originalPosition = player.transform.position;

        cooldownTimer = exitCooldown;

        if (hideSpot != null) player.transform.position = hideSpot.position;

        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            savedKinematic = rb.isKinematic;
            rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
        }
        if (playerAnimator != null) playerAnimator.SetFloat("Speed", 0f);
        if (InteractionUI.Instance != null) InteractionUI.Instance.HidePrompt();
        if (playerRenderers != null) foreach (Renderer r in playerRenderers) r.enabled = false;
    }

    void ExitHide()
    {
        if (player == null) return;
        isHiding = false; PlayerIsHiding = false;
        enterTimer = enterCooldown;
        player.transform.position = originalPosition;

        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = savedKinematic;

        if (playerAnimator != null) playerAnimator.SetFloat("Speed", 0f);   // NOVO
        if (playerRenderers != null) foreach (Renderer r in playerRenderers) r.enabled = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = true;
        player = other.GetComponentInParent<PlayerMovement>();
        if (player != null) playerAnimator = player.animator;
        if (InteractionUI.Instance != null) InteractionUI.Instance.AddNearby(this);
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = false;
        if (InteractionUI.Instance != null) InteractionUI.Instance.RemoveNearby(this);
    }

    public static void ResetHidingState()
    {
        PlayerIsHiding = false; CurrentBossSpawnPoint = null;
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            foreach (Renderer r in playerObject.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            Rigidbody rb = playerObject.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = false;
        }
    }
}
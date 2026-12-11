using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movimento")]
    public float walkSpeed = 1000f;
    public float runSpeed = 2000f;
    public float rotationSpeed = 15f;

    [Header("Física e Gravidade")]
    public float extraGravity = 2000f;
    public LayerMask groundLayer;
    public float groundCheckDistance = 0.2f;
    public float groundCheckRadius = 0.3f;

    [Header("Colisão com Obstáculos")]
    public LayerMask obstacleLayer;
    public float wallCheckDistance = 2f;
    [Tooltip("Ângulo máximo (em graus) que o player consegue subir. Recomendado: 30 ou menos.")]
    public float maxSlopeAngle = 30f;

    [Header("Câmera")]
    public Transform cameraTransform;

    [Header("Fome")]
    public PlayerHunger hunger;

    [Header("Animação")]
    public Animator animator;
    public GameObject lanternVisual;

    [Header("Ajuste da Lanterna na Mão")]
    [Range(-0.1f, 0.1f)] public float lanternForwardOffset = 0.066f;
    [Range(-0.1f, 0.1f)] public float lanternRightOffset = -0.042f;
    [Range(-0.1f, 0.1f)] public float lanternVerticalOffset = -0.1f;
    [Tooltip("Gire a lanterna nos eixos X, Y e Z para ela ficar em pé na mão.")]
    public Vector3 lanternHandLocalEulerAngles = new Vector3(90f, 40f, 0f);

    [Header("Estamina")]
    public float maxStamina = 100f;
    public float currentStamina;
    public float staminaDrainRate = 150f;
    public float staminaRegenRate = 100f;
    public float regenDelay = 1.5f;
    [Range(0f, 1f)] public float minStaminaToRunPercent = 0.5f;

    [Header("Configuração")]
    public string safeSceneName = "InHouse";

    public bool IsExhausted { get; private set; } = false;
    public static bool CanRun { get; set; } = true;
    public static bool ControlsLocked { get; private set; }

    private static PlayerMovement activePlayer;
    private Flashlight playerFlashlight;
    private bool isDead;
    private bool hasSpeedParameter;
    private bool hasLanternParameter;
    private bool hasDeathParameter;
    private bool hardLockApplied;
    private bool wasKinematicBeforeLock;
    private bool wasRootMotionBeforeLock;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetControlState()
    {
        CanRun = true;
        ControlsLocked = false;
        activePlayer = null;
    }

    public static void SetControlsLocked(bool locked)
    {
        ControlsLocked = locked;
        if (activePlayer == null) return;

        if (locked)
            activePlayer.ApplyHardMovementLock();
        else
            activePlayer.ReleaseHardMovementLock();
    }

    private void ApplyHardMovementLock()
    {
        StopMovement();
        if (rb == null) return;

        if (!hardLockApplied)
        {
            wasKinematicBeforeLock = rb.isKinematic;
            wasRootMotionBeforeLock = animator != null && animator.applyRootMotion;
            hardLockApplied = true;
        }

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;
        if (animator != null) animator.applyRootMotion = false;
    }

    private void ReleaseHardMovementLock()
    {
        if (!hardLockApplied || rb == null) return;

        rb.isKinematic = wasKinematicBeforeLock;
        if (animator != null) animator.applyRootMotion = wasRootMotionBeforeLock;
        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        hardLockApplied = false;
    }

    public bool IsMoving => moveDirection.magnitude >= 0.1f;

    private float regenTimer;
    private Rigidbody rb;
    private Collider playerCollider;
    private Vector3 moveDirection;
    private bool isGrounded;
    private bool isRunning;
    private float currentSpeed;
    private bool isHittingWall;
    private Vector3 wallNormal = Vector3.zero;

    void Awake()
    {
        activePlayer = this;
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
    }

    void OnDestroy()
    {
        if (activePlayer == this) activePlayer = null;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        playerCollider = GetComponent<Collider>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        currentStamina = maxStamina;
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
        playerFlashlight = GetComponent<Flashlight>();
        CacheAnimatorParameters();
        AttachLanternVisualToHand();
        SetLanternState(playerFlashlight != null && playerFlashlight.IsOn, false);

        if (ControlsLocked)
            ApplyHardMovementLock();
    }

    void OnDisable()
    {
        StopMovement();
    }

    public void StopMovement()
    {
        moveDirection = Vector3.zero;
        isRunning = false;
        currentSpeed = 0f;

        if (rb != null && !rb.isKinematic) rb.linearVelocity = Vector3.zero;
        if (animator != null && animator.isActiveAndEnabled && hasSpeedParameter)
            animator.SetFloat("Speed", 0f);
    }

    void Update()
    {
        if (ControlsLocked)
        {
            StopMovement();
            return;
        }

        if (InventoryUI.IsOpen || CraftingNpc.IsMenuOpen || PauseManager.IsPaused || HidingSpot.PlayerIsHiding ||
            SimpleDialogueUI.IsOpen || WalkieTalkieUI.IsOpen)
        {
            moveDirection = Vector3.zero; isRunning = false; currentSpeed = 0f;
            if (rb != null && !rb.isKinematic) rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            UpdateAnimator();
            HandleStamina();
            return;
        }

        HandleInput();
        CheckGrounded();
        CheckWall();
        UpdateAnimator();
        HandleStamina();
    }

    void LateUpdate()
    {
        if (lanternVisual != null && lanternVisual.activeSelf)
        {
            UpdateLanternTransform();
        }
    }

    void HandleInput()
    {
        float horizontal = 0f;
        float vertical = 0f;

        if (KeyBindings.GetHeld(GameAction.MoveForward)) vertical += 1f;
        if (KeyBindings.GetHeld(GameAction.MoveBack)) vertical -= 1f;
        if (KeyBindings.GetHeld(GameAction.MoveRight)) horizontal += 1f;
        if (KeyBindings.GetHeld(GameAction.MoveLeft)) horizontal -= 1f;

        bool wantsToRun = KeyBindings.GetHeld(GameAction.Run) && !IsExhausted && CanRun;

        Vector3 inputDir = new Vector3(horizontal, 0f, vertical).normalized;
        bool isMoving = inputDir.magnitude >= 0.1f;

        isRunning = wantsToRun && isMoving;

        if (isMoving && cameraTransform != null)
        {
            Vector3 camForward = cameraTransform.forward; Vector3 camRight = cameraTransform.right;
            camForward.y = 0f; camRight.y = 0f; camForward.Normalize(); camRight.Normalize();
            moveDirection = (camForward * vertical + camRight * horizontal).normalized;
        }
        else moveDirection = Vector3.zero;

        currentSpeed = isRunning ? runSpeed : walkSpeed;
    }

    void HandleStamina()
    {
        bool inSafeZone = SceneManager.GetActiveScene().name == safeSceneName;
        if (inSafeZone)
        {
            if (currentStamina < maxStamina)
            {
                currentStamina = maxStamina;
                IsExhausted = false;
            }
            return;
        }

        if (isRunning && moveDirection.magnitude >= 0.1f)
        {
            currentStamina -= staminaDrainRate * Time.deltaTime;
            regenTimer = regenDelay;
            if (currentStamina <= 0f) { currentStamina = 0f; IsExhausted = true; }
        }
        else
        {
            if (regenTimer > 0f) regenTimer -= Time.deltaTime;
            else if (currentStamina < maxStamina)
            {
                currentStamina += staminaRegenRate * Time.deltaTime;
                if (IsExhausted && currentStamina >= (maxStamina * minStaminaToRunPercent)) IsExhausted = false;
            }
        }
        currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);
    }

    void FixedUpdate()
    {
        if (ControlsLocked || HidingSpot.PlayerIsHiding) return;
        rb.AddForce(Vector3.down * extraGravity, ForceMode.Acceleration);
        MoveCharacter();
    }

    void MoveCharacter()
    {
        float currentYVelocity = Mathf.Min(rb.linearVelocity.y, 0f);

        if (moveDirection.magnitude >= 0.1f)
        {
            Vector3 targetVelocity = moveDirection * currentSpeed;

            if (isHittingWall)
            {
                targetVelocity = Vector3.ProjectOnPlane(targetVelocity, wallNormal);
            }

            float yVel = isHittingWall ? 0f : currentYVelocity;

            rb.linearVelocity = new Vector3(targetVelocity.x, yVel, targetVelocity.z);

            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(moveDirection), rotationSpeed * Time.deltaTime);
        }
        else
        {
            rb.linearVelocity = new Vector3(0f, currentYVelocity, 0f);
        }
    }

    void CheckWall()
    {
        isHittingWall = false;
        wallNormal = Vector3.zero;

        if (moveDirection.magnitude < 0.1f || playerCollider == null) return;

        float radius = playerCollider.bounds.extents.x * 0.8f;
        Vector3 origin = new Vector3(transform.position.x, playerCollider.bounds.min.y + radius, transform.position.z);

        if (Physics.SphereCast(origin, radius, moveDirection, out RaycastHit hit, wallCheckDistance * 10f, obstacleLayer))
        {
            float angle = Vector3.Angle(Vector3.up, hit.normal);

            if (angle > maxSlopeAngle)
            {
                isHittingWall = true;
                wallNormal = hit.normal;
            }
        }
    }

    void UpdateAnimator()
    {
        if (animator == null || !animator.isActiveAndEnabled || !hasSpeedParameter) return;

        bool movingForAnimation = moveDirection.sqrMagnitude >= 0.01f;
        float animationSpeed = !movingForAnimation ? 0f : (isRunning ? 1f : 0.5f);

        animator.SetFloat("Speed", animationSpeed);
    }

    void CacheAnimatorParameters()
    {
        hasSpeedParameter = HasAnimatorParameter("Speed", AnimatorControllerParameterType.Float);
        hasLanternParameter = HasAnimatorParameter("HasLantern", AnimatorControllerParameterType.Bool);
        hasDeathParameter = HasAnimatorParameter("Die", AnimatorControllerParameterType.Trigger);
    }

    bool HasAnimatorParameter(string parameterName, AnimatorControllerParameterType type)
    {
        if (animator == null) return false;
        foreach (AnimatorControllerParameter parameter in animator.parameters)
            if (parameter.name == parameterName && parameter.type == type) return true;
        return false;
    }

    void AttachLanternVisualToHand()
    {
        if (animator == null || lanternVisual == null) return;

        Transform hand = null;
        if (animator.avatar != null && animator.avatar.isValid && animator.avatar.isHuman)
            hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);

        if (hand == null) hand = FindBoneBySuffix(animator.transform, "LeftHand");

        if (hand == null && animator.avatar != null && animator.avatar.isHuman)
            hand = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);

        if (hand == null) hand = animator.transform;

        if (lanternVisual.transform.parent != hand)
            lanternVisual.transform.SetParent(hand, true);

        UpdateLanternTransform();
    }

    void UpdateLanternTransform()
    {
        if (animator == null || lanternVisual == null) return;

        Bounds visualBounds;
        float visualHeight = TryGetRendererBounds(animator.gameObject, out visualBounds) ? visualBounds.size.y : 1f;

        Vector3 worldOffset = animator.transform.forward * (visualHeight * lanternForwardOffset)
            + animator.transform.right * (visualHeight * lanternRightOffset)
            + animator.transform.up * (visualHeight * lanternVerticalOffset);

        lanternVisual.transform.localPosition = Vector3.zero;
        lanternVisual.transform.position = lanternVisual.transform.parent.position + worldOffset;
        lanternVisual.transform.localRotation = Quaternion.Euler(lanternHandLocalEulerAngles);
    }

    static Transform FindBoneBySuffix(Transform root, string suffix)
    {
        if (root.name.EndsWith(suffix, System.StringComparison.OrdinalIgnoreCase)) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindBoneBySuffix(root.GetChild(i), suffix);
            if (found != null) return found;
        }
        return null;
    }

    static bool TryGetRendererBounds(GameObject root, out Bounds bounds)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        bool found = false;
        bounds = new Bounds(root.transform.position, Vector3.zero);
        foreach (Renderer renderer in renderers)
        {
            if (!renderer.enabled) continue;
            if (!found) { bounds = renderer.bounds; found = true; }
            else bounds.Encapsulate(renderer.bounds);
        }
        return found;
    }

    public void SetLanternState(bool isOn, bool playPickupAnimation = true)
    {
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
        if (!hasSpeedParameter && animator != null) CacheAnimatorParameters();

        if (isOn) AttachLanternVisualToHand();

        if (lanternVisual != null)
        {
            bool showLantern = isOn && !isDead;
            lanternVisual.SetActive(showLantern);
            foreach (Renderer renderer in lanternVisual.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = showLantern;
        }

        // Muda o estado do Animator na hora, sem esperar trigger
        if (animator != null && hasLanternParameter)
        {
            animator.SetBool("HasLantern", isOn && !isDead);
        }
    }

    public void PlayDeathAnimation()
    {
        if (isDead) return;
        isDead = true;
        StopMovement();
        Flashlight flashlight = GetComponent<Flashlight>();
        if (flashlight != null) flashlight.TurnOff();
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
        if (animator != null)
        {
            if (!hasDeathParameter) CacheAnimatorParameters();
            if (hasLanternParameter) animator.SetBool("HasLantern", false);
            if (hasDeathParameter) animator.SetTrigger("Die");
        }
        if (lanternVisual != null) lanternVisual.SetActive(false);
    }

    void CheckGrounded()
    {
        isGrounded = Physics.CheckSphere(
            transform.position + Vector3.down * (groundCheckDistance * 100f),
            groundCheckRadius * 100f,
            groundLayer
        );
    }
}
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class EnemyAISimple : MonoBehaviour
{
    public enum EnemyState { Patrol, Chase, FleeFire }

    // NOVO: registro estático pro PlayerSanity consultar sem FindObjectsByType
    public static readonly List<EnemyAISimple> All = new List<EnemyAISimple>();

    [Header("Patrulha Sem NavMesh")]
    public float patrolRadius = 10f;
    public float moveSpeed = 3.5f;
    public float turnSpeed = 12f;
    public float waitTimeAtPoint = 1.5f;
    public float stoppingDistance = 3f;

    [Header("Visão e Perseguição")]
    public float detectionRadius = 8f;
    public LayerMask obstacleMask;

    [Header("Proteção da Fogueira")]
    public Light fireLight;

    [Header("Área de Patrulha")]
    public BoxCollider patrolArea;

    [Header("Sanidade")]
    public PlayerSanity playerSanity;
    public float maxSanitySpeedMultiplier = 1.2f;

    private Rigidbody rb;
    private Transform playerTransform;
    private Vector3 startPosition, targetPosition;
    private float waitTimer;
    private bool isWaiting = false;
    private float patrolMoveTimer = 0f;
    public float maxPatrolMoveTime = 8f;
    private EnemyState currentState = EnemyState.Patrol;
    private Vector3 patrolDirection = Vector3.zero;
    public float patrolTurnSmoothness = 2.5f;
    private bool playerKilled = false;
    private bool insideFireZone = false;
    private FireDangerZone currentFireZone;
    public float fireDangerMargin = 1.5f;

    void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
        playerKilled = false;   // NOVO: resetar em respawn/reativação
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        startPosition = transform.position;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) playerTransform = player.transform;
        else Debug.LogWarning("[EnemyAI] Player não encontrado no Start — vai buscar quando colidir.", this);
        SetNewTargetPosition();
    }

    void Update()
    {
        if (playerTransform == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerTransform = player.transform;
            return;
        }
        bool canSeePlayer = CheckSightToPlayer();
        if (canSeePlayer) { currentState = EnemyState.Chase; isWaiting = false; }
        else if (currentState == EnemyState.Chase && !canSeePlayer)
        {
            currentState = EnemyState.Patrol;
            patrolDirection = Vector3.zero;   // NOVO: resetar direção de patrulha
            SetNewTargetPosition();
        }
        if (currentState == EnemyState.Patrol && insideFireZone) { SetNewTargetPosition(); isWaiting = false; }
    }

    float GetCurrentMoveSpeed()
    {
        if (playerSanity == null) return moveSpeed;
        float sanityPercentage = playerSanity.currentSanity / playerSanity.maxSanity;
        float multiplier = Mathf.Lerp(maxSanitySpeedMultiplier, 1f, sanityPercentage);
        return moveSpeed * multiplier;
    }

    void FixedUpdate()
    {
        switch (currentState)
        {
            case EnemyState.Patrol: PatrolMove(); break;
            case EnemyState.Chase: ChaseMove(); break;
            case EnemyState.FleeFire: FleeFireMove(); break;
        }
    }

    bool CheckSightToPlayer()
    {
        if (HidingSpot.PlayerIsHiding) return false;
        if (fireLight != null)
        {
            float distanceToFire = Vector3.Distance(playerTransform.position, fireLight.transform.position);
            if (distanceToFire <= fireLight.range) return false;
        }
        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
        if (distanceToPlayer <= detectionRadius)
        {
            Vector3 directionToPlayer = (playerTransform.position - transform.position).normalized;
            if (!Physics.Raycast(transform.position + Vector3.up, directionToPlayer, distanceToPlayer, obstacleMask)) return true;
        }
        return false;
    }

    void PatrolMove()
    {
        if (isWaiting)
        {
            rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, new Vector3(0f, rb.linearVelocity.y, 0f), Time.fixedDeltaTime * 10f);
            waitTimer += Time.fixedDeltaTime;
            if (waitTimer >= waitTimeAtPoint) { SetNewTargetPosition(); isWaiting = false; waitTimer = 0f; }
            return;
        }
        patrolMoveTimer += Time.fixedDeltaTime;
        if (patrolMoveTimer >= maxPatrolMoveTime) { SetNewTargetPosition(); patrolMoveTimer = 0f; isWaiting = false; return; }
        MoveTowards(targetPosition);
        Vector3 flatCurrent = new Vector3(transform.position.x, 0f, transform.position.z);
        Vector3 flatTarget = new Vector3(targetPosition.x, 0f, targetPosition.z);
        if (Vector3.Distance(flatCurrent, flatTarget) <= stoppingDistance) isWaiting = true;
    }

    void ChaseMove() { MoveTowards(playerTransform.position); }

    void FleeFireMove()
    {
        if (currentFireZone == null) return;
        Vector3 directionAway = transform.position - currentFireZone.transform.position;
        directionAway.y = 0f;
        float distanceToFire = directionAway.magnitude;
        if (distanceToFire > currentFireZone.GetComponent<Collider>().bounds.extents.magnitude + 2f) { currentState = EnemyState.Patrol; SetNewTargetPosition(); return; }
        if (directionAway.sqrMagnitude > 0.1f)
        {
            directionAway.Normalize();
            Vector3 fleeTargetPosition = currentFireZone.transform.position + directionAway * (currentFireZone.GetComponent<Collider>().bounds.extents.magnitude + 2f);
            MoveTowards(fleeTargetPosition);
        }
    }

    void MoveTowards(Vector3 destination)
    {
        Vector3 direction = destination - transform.position; direction.y = 0f;
        if (direction.sqrMagnitude > 0.1f)
        {
            direction.Normalize();
            if (currentState == EnemyState.Patrol)
            {
                if (patrolDirection.sqrMagnitude < 0.01f) patrolDirection = direction;
                patrolDirection = Vector3.Slerp(patrolDirection, direction, patrolTurnSmoothness * Time.fixedDeltaTime);
                direction = patrolDirection.normalized;
            }
            Vector3 targetVelocity = direction * GetCurrentMoveSpeed();
            rb.linearVelocity = new Vector3(targetVelocity.x, rb.linearVelocity.y, targetVelocity.z);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, Quaternion.LookRotation(direction), turnSpeed * Time.fixedDeltaTime));
        }
    }

    // CORRIGIDO: usa cache estático (era FindObjectsByType dentro de loop, O(n²))
    bool IsInsideFireDangerZone(Vector3 position)
    {
        for (int i = 0; i < FireDangerZone.All.Count; i++)
        {
            FireDangerZone zone = FireDangerZone.All[i];
            if (zone == null) continue;
            Collider zoneCollider = zone.GetComponent<Collider>();
            if (zoneCollider == null) continue;
            if (Vector3.Distance(position, zoneCollider.ClosestPoint(position)) <= fireDangerMargin) return true;
        }
        return false;
    }

    bool IsPathInsideFireDangerZone(Vector3 destination)
    {
        Vector3 start = transform.position;
        float distance = Vector3.Distance(start, destination);
        int checks = Mathf.CeilToInt(distance / 1f);
        for (int i = 1; i <= checks; i++)
        {
            Vector3 point = Vector3.Lerp(start, destination, (float)i / checks);
            if (IsInsideFireDangerZone(point)) return true;
        }
        return false;
    }

    void SetNewTargetPosition()
    {
        const int maxAttempts = 30;
        for (int i = 0; i < maxAttempts; i++)
        {
            Vector3 randomPosition;
            if (patrolArea != null)
            {
                Bounds bounds = patrolArea.bounds;
                randomPosition = new Vector3(Random.Range(bounds.min.x, bounds.max.x), transform.position.y, Random.Range(bounds.min.z, bounds.max.z));
            }
            else
            {
                Vector2 randomCircle = Random.insideUnitCircle * patrolRadius;
                randomPosition = startPosition + new Vector3(randomCircle.x, 0f, randomCircle.y);
            }
            if (!IsInsideFireDangerZone(randomPosition) && !IsPathInsideFireDangerZone(randomPosition))
            {
                targetPosition = randomPosition; patrolMoveTimer = 0f; return;
            }
        }
        targetPosition = transform.position;
    }

    private void OnTriggerEnter(Collider other) { if (other.CompareTag("Player")) KillPlayer(); }
    private void OnCollisionEnter(Collision collision) { if (collision.gameObject.CompareTag("Player")) KillPlayer(); }

    void KillPlayer()
    {
        if (playerKilled || HidingSpot.PlayerIsHiding) return;
        if (GameOverManager.IsGameOver) return;
        if (SceneLoader.Instance != null && SceneLoader.Instance.IsTransitioning) return;
        if (PauseManager.IsPaused) return;   // NOVO: não mata em pausa

        playerKilled = true;
        if (GameOverManager.Instance != null) GameOverManager.Instance.ShowGameOver();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red; Gizmos.DrawWireSphere(transform.position, detectionRadius);
        Gizmos.color = Color.cyan; Vector3 center = Application.isPlaying ? startPosition : transform.position;
        Gizmos.DrawWireSphere(center, patrolRadius);
    }

    public void EnterFireZone(FireDangerZone fireZone)
    {
        insideFireZone = true; currentFireZone = fireZone;
        currentState = EnemyState.FleeFire; isWaiting = false;
    }

    public void ExitFireZone(FireDangerZone fireZone)
    {
        if (currentFireZone == fireZone) { insideFireZone = false; currentFireZone = null; }
    }
}
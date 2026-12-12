using UnityEngine;

public class PlayerSanity : MonoBehaviour
{
    [Header("Sanidade")]
    public float maxSanity = 100f;
    public float currentSanity;

    [Header("Status")]
    [Tooltip("Ativado automaticamente quando o inimigo chega perto")]
    public bool isNearCreature = false;

    [Header("Detecção de Criatura")]
    [Tooltip("Distância em que a criatura começa a afetar a sanidade.")]
    public float creatureDetectionRadius = 10f;
    public float detectionCheckInterval = 0.5f; // Checa a cada 0.5s para não pesar no processamento
    private float nextDetectionCheck;

    [Header("Taxas Base (Por Minuto)")]
    public float normalLoss = 2f;
    public float nearCreatureLoss = 4f;
    public float hidingAndNearCreatureLoss = 7f;

    [Header("Recuperação Extra")]
    public Light fireLight;
    public float fireSanityRecovery = 5f;

    [Header("Referências")]
    public SanityBarUI sanityBar;
    public Flashlight flashlight;

    void Start()
    {
        currentSanity = maxSanity;

        if (flashlight == null) flashlight = GetComponent<Flashlight>();

        UpdateSanityBar();
    }

    void Update()
    {
        if (GameOverManager.IsGameOver) return;

        // Checa a proximidade da criatura de tempo em tempo
        if (Time.time >= nextDetectionCheck)
        {
            nextDetectionCheck = Time.time + detectionCheckInterval;
            CheckCreatureProximity();
        }

        float currentRate = 0f;

        // Lógica de Cálculo de Sanidade baseada nas condições
        if (isNearCreature)
        {
            if (HidingSpot.PlayerIsHiding)
                currentRate = hidingAndNearCreatureLoss;
            else
                currentRate = nearCreatureLoss;
        }
        else
        {
            bool isFlashlightOn = flashlight != null && flashlight.IsOn;

            if (isFlashlightOn)
                currentRate = 0f;
            else
                currentRate = normalLoss;
        }

        // Aplica a mudança
        currentSanity -= (currentRate / 60f) * Time.deltaTime;
        currentSanity = Mathf.Clamp(currentSanity, 0f, maxSanity);
        UpdateSanityBar();

        // Recuperação na fogueira
        if (fireLight != null)
        {
            float distanceToFire = Vector3.Distance(transform.position, fireLight.transform.position);
            if (distanceToFire <= fireLight.range)
            {
                RecoverSanity(fireSanityRecovery * Time.deltaTime);
            }
        }

        if (currentSanity <= 0f)
        {
            OnSanityZero();
        }
    }

    void CheckCreatureProximity()
    {
        isNearCreature = false;

        // Procura todos os inimigos na cena. 
        // (Se você tiver um sistema de lista de inimigos depois, pode trocar aqui).
        EnemyAISimple[] enemies = FindObjectsByType<EnemyAISimple>(FindObjectsSortMode.None);

        foreach (var enemy in enemies)
        {
            if (enemy == null) continue;

            // Ignora se o inimigo estiver desativado
            if (!enemy.gameObject.activeInHierarchy) continue;

            float distance = Vector3.Distance(transform.position, enemy.transform.position);
            if (distance <= creatureDetectionRadius)
            {
                isNearCreature = true;
                break; // Se achou um perto, não precisa checar os outros
            }
        }
    }

    public void LoseSanity(float amount)
    {
        if (GameOverManager.IsGameOver) return;
        currentSanity = Mathf.Clamp(currentSanity - amount, 0f, maxSanity);
        UpdateSanityBar();
    }

    public void RecoverSanity(float amount)
    {
        if (GameOverManager.IsGameOver) return;
        currentSanity = Mathf.Clamp(currentSanity + amount, 0f, maxSanity);
        UpdateSanityBar();
    }

    void OnSanityZero()
    {
        currentSanity = 0f;
    }

    void UpdateSanityBar()
    {
        if (sanityBar != null) sanityBar.SetSanity(currentSanity, maxSanity);
    }

    public void ResetSanity()
    {
        currentSanity = maxSanity;
        isNearCreature = false;
        UpdateSanityBar();
    }
}
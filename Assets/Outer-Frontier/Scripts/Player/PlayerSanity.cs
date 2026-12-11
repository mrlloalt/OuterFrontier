using UnityEngine;

public class PlayerSanity : MonoBehaviour
{
    [Header("Sanidade")]
    public float maxSanity = 100f;
    public float currentSanity;

    [Header("Status")]
    public bool isNearCreature = false;

    [Header("Detecção de Criatura")]
    public float creatureDetectionRadius = 10f;
    public float detectionCheckInterval = 0.5f;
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

        if (Time.time >= nextDetectionCheck)
        {
            nextDetectionCheck = Time.time + detectionCheckInterval;
            CheckCreatureProximity();
        }

        float currentRate = 0f;
        if (isNearCreature)
        {
            if (HidingSpot.PlayerIsHiding) currentRate = hidingAndNearCreatureLoss;
            else currentRate = nearCreatureLoss;
        }
        else
        {
            bool isFlashlightOn = flashlight != null && flashlight.IsOn;
            currentRate = isFlashlightOn ? 0f : normalLoss;
        }

        currentSanity -= (currentRate / 60f) * Time.deltaTime;
        currentSanity = Mathf.Clamp(currentSanity, 0f, maxSanity);
        UpdateSanityBar();

        if (fireLight != null)
        {
            float distanceToFire = Vector3.Distance(transform.position, fireLight.transform.position);
            if (distanceToFire <= fireLight.range) RecoverSanity(fireSanityRecovery * Time.deltaTime);
        }

        if (currentSanity <= 0f) OnSanityZero();
    }

    // CORRIGIDO: usa cache estático (era FindObjectsByType a cada 0.5s)
    void CheckCreatureProximity()
    {
        isNearCreature = false;

        for (int i = 0; i < EnemyAISimple.All.Count; i++)
        {
            EnemyAISimple enemy = EnemyAISimple.All[i];
            if (enemy == null) continue;
            if (!enemy.gameObject.activeInHierarchy) continue;

            float distance = Vector3.Distance(transform.position, enemy.transform.position);
            if (distance <= creatureDetectionRadius)
            {
                isNearCreature = true;
                break;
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

    void OnSanityZero() { currentSanity = 0f; }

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
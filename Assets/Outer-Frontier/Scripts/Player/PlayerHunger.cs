using UnityEngine;

public class PlayerHunger : MonoBehaviour
{
    [Header("Fome")]
    public float maxHunger = 100f;
    public float currentHunger;

    [Header("Taxas")]
    public float drainPerMinute = 3f;
    public float costPerAction = 1f;

    [Header("Referências")]
    public HungerBarUI hungerBar;
    public PlayerSanity playerSanity;

    [Header("Efeitos da Fome")]
    public float lowHungerSanityLoss = 2f;
    public float criticalHungerSanityLoss = 15f;

    private bool hungerDeathTriggered = false;
    private static float savedHunger = 100f;
    private static bool hasSavedHunger = false;

    void Start()
    {
        if (hasSavedHunger) currentHunger = savedHunger;
        else { currentHunger = maxHunger; savedHunger = currentHunger; hasSavedHunger = true; }

        if (playerSanity == null) playerSanity = GetComponent<PlayerSanity>();

        UpdateHungerBar();
    }

    void Update()
    {
        if (GameOverManager.IsGameOver) return;

        currentHunger -= (drainPerMinute / 60f) * Time.deltaTime;
        currentHunger = Mathf.Clamp(currentHunger, 0f, maxHunger);

        savedHunger = currentHunger;

        HandleHungerEffects();
        UpdateHungerBar();
    }

    public void OnAction()
    {
        currentHunger = Mathf.Clamp(currentHunger - costPerAction, 0f, maxHunger);
        savedHunger = currentHunger;
        UpdateHungerBar();
    }

    void HandleHungerEffects()
    {
        if (playerSanity == null) return;

        if (currentHunger > 50f) return;

        if (currentHunger >= 25f)
        {
            playerSanity.LoseSanity(lowHungerSanityLoss * Time.deltaTime);
            return;
        }

        if (currentHunger > 0f)
        {
            playerSanity.LoseSanity(criticalHungerSanityLoss * Time.deltaTime);
            return;
        }

        if (currentHunger <= 0f && !hungerDeathTriggered)
        {
            hungerDeathTriggered = true;
            if (GameOverManager.Instance != null) GameOverManager.Instance.ShowGameOver();
        }
    }

    public void RestoreHunger(float amount)
    {
        currentHunger = Mathf.Clamp(currentHunger + amount, 0f, maxHunger);
        savedHunger = currentHunger;
        hungerDeathTriggered = false;
        UpdateHungerBar();
    }

    public void ResetHunger()
    {
        currentHunger = maxHunger;
        savedHunger = maxHunger;
        hasSavedHunger = true;
        hungerDeathTriggered = false;
        UpdateHungerBar();
    }

    void UpdateHungerBar()
    {
        if (hungerBar != null) hungerBar.SetHunger(currentHunger, maxHunger);
    }

    public static void ResetSavedHunger()
    {
        savedHunger = 100f;
        hasSavedHunger = false;
    }
}
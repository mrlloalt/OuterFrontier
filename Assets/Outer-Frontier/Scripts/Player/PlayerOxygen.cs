using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerOxygen : MonoBehaviour
{
    [Header("Oxigênio")]
    public float maxOxygen = 150f;
    public float currentOxygen;

    [Header("Taxas")]
    public float drainPerMinute = 4f;
    public float hidingDrainMultiplier = 1.5f;

    [Header("Efeito na Sanidade")]
    public float oxygenSanityLoss = 5f;

    [Header("Referências")]
    public OxygenBarUI oxygenBar;
    public PlayerSanity playerSanity;

    [Header("Configuração")]
    public string safeSceneName = "InHouse";

    private bool hasDied = false;

    void Start()
    {
        currentOxygen = maxOxygen;
        if (playerSanity == null) playerSanity = GetComponent<PlayerSanity>();
        UpdateOxygenBar();
    }

    void Update()
    {
        if (hasDied) return;

        bool inSafeZone = SceneManager.GetActiveScene().name == safeSceneName;

        if (inSafeZone)
        {
            if (currentOxygen != maxOxygen)
            {
                currentOxygen = maxOxygen;
                UpdateOxygenBar();
            }
            return;
        }

        float currentDrain = drainPerMinute / 60f;

        if (HidingSpot.PlayerIsHiding)
        {
            currentDrain *= hidingDrainMultiplier;
        }

        currentOxygen -= currentDrain * Time.deltaTime;
        currentOxygen = Mathf.Clamp(currentOxygen, 0f, maxOxygen);

        UpdateOxygenBar();

        float oxygenPercentage = currentOxygen / maxOxygen;

        if (oxygenPercentage <= 0.30f && playerSanity != null)
        {
            playerSanity.LoseSanity(oxygenSanityLoss * Time.deltaTime);
        }

        if (currentOxygen <= 0f)
        {
            DieFromOxygen();
        }
    }

    void DieFromOxygen()
    {
        if (hasDied) return;
        hasDied = true;

        if (GameOverManager.Instance != null) GameOverManager.Instance.ShowGameOver();
    }

    void UpdateOxygenBar()
    {
        if (oxygenBar != null) oxygenBar.SetOxygen(currentOxygen, maxOxygen);
    }

    public void ResetOxygen()
    {
        currentOxygen = maxOxygen;
        hasDied = false;
        UpdateOxygenBar();
    }

    public void RestoreOxygen(float amount)
    {
        currentOxygen = Mathf.Clamp(currentOxygen + amount, 0f, maxOxygen);
        UpdateOxygenBar();
    }
}
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerWarmth : MonoBehaviour
{
    [Header("Frio")]
    public float maxWarmth = 150f;
    public float currentWarmth;

    [Header("Status")]
    public bool hasJacket = false;

    [Header("Taxas (Por Minuto)")]
    public float coldRateWithoutJacket = 4f;
    public float coldRateWithJacket = 2.5f;
    public float warmRate = 15f;

    [Header("Efeito do Frio na Sanidade")]
    public float coldSanityLoss = 5f;

    [Header("Configuração")]
    public string safeSceneName = "InHouse";

    [Header("Referências")]
    public WarmthBarUI warmthBar;
    public PlayerSanity playerSanity;

    private bool isNearFire = false;
    private bool hasDied = false;

    void Start()
    {
        currentWarmth = maxWarmth;
        if (playerSanity == null) playerSanity = GetComponent<PlayerSanity>();
        UpdateWarmthBar();
    }

    void Update()
    {
        if (hasDied || HidingSpot.PlayerIsHiding) return;

        bool inSafeZone = SceneManager.GetActiveScene().name == safeSceneName;

        if (inSafeZone)
        {
            currentWarmth = maxWarmth;
        }
        else if (isNearFire)
        {
            currentWarmth += warmRate * Time.deltaTime;
        }
        else
        {
            float currentRate = hasJacket ? coldRateWithJacket : coldRateWithoutJacket;
            currentWarmth -= (currentRate / 60f) * Time.deltaTime;
        }

        currentWarmth = Mathf.Clamp(currentWarmth, 0f, maxWarmth);

        UpdateWarmthBar();

        if (!inSafeZone && currentWarmth / maxWarmth <= 0.30f && playerSanity != null)
        {
            playerSanity.LoseSanity(coldSanityLoss * Time.deltaTime);
        }

        if (currentWarmth <= 0f && !inSafeZone)
        {
            DieFromCold();
        }
    }

    void DieFromCold()
    {
        if (hasDied) return;
        hasDied = true;
        if (GameOverManager.Instance != null) GameOverManager.Instance.ShowGameOver();
    }

    void UpdateWarmthBar()
    {
        if (warmthBar != null) warmthBar.SetWarmth(currentWarmth, maxWarmth);
    }

    public void SetNearFire(bool value) { isNearFire = value; }

    public void ResetWarmth()
    {
        currentWarmth = maxWarmth;
        hasDied = false;
        UpdateWarmthBar();
    }

    public void RestoreWarmth(float amount)
    {
        currentWarmth = Mathf.Clamp(currentWarmth + amount, 0f, maxWarmth);
        UpdateWarmthBar();
    }
}
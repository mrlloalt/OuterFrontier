using UnityEngine;

public class Flashlight : MonoBehaviour
{
    [Header("Bateria")]
    public float maxBattery = 100f;
    public float currentBattery;

    [Header("Status")]
    public bool hasUpgrade = false;
    public static bool CanUse { get; set; } = true; 

    [Header("Taxas (Por Minuto)")]
    public float drainRateNormal = 10f;
    public float drainRateUpgraded = 6.67f;

    [Header("Perda de Força (Visual)")]
    [Range(0f, 1f)] public float lowBatteryThreshold = 0.20f;
    public bool dimWhenLow = true;
    [Range(0f, 1f)] public float minFlickerIntensity = 0.15f;
    public float flickerSpeed = 8f;

    [Header("Luz")]
    public Light spotLight;

    [Header("Fallback (só se spotLight vazio)")]
    public float lightRange = 25f;
    public float spotAngle = 55f;
    public float intensity = 3f;
    public Color lightColor = new Color(1f, 0.96f, 0.83f);

    public bool IsOn { get; private set; }
    public float BatteryPercent => maxBattery > 0f ? Mathf.Clamp01(currentBattery / maxBattery) : 0f;

    PlayerInventory inventory;
    PlayerMovement playerMovement;
    float baseIntensity;
    float flickerTimer;

    void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        playerMovement = GetComponent<PlayerMovement>();
        currentBattery = maxBattery;

        if (spotLight == null) CreateDefaultLight();

        baseIntensity = spotLight.intensity;
        spotLight.enabled = false;
        IsOn = false;
    }

    void CreateDefaultLight()
    {
        GameObject holder = new GameObject("FlashlightLight");
        holder.transform.SetParent(transform, false);

        GameObject lightGO = new GameObject("Light");
        lightGO.transform.SetParent(holder.transform, false);

        spotLight = lightGO.AddComponent<Light>();
        spotLight.type = LightType.Spot;
        spotLight.range = lightRange;
        spotLight.spotAngle = spotAngle;
        spotLight.intensity = intensity;
        spotLight.color = lightColor;
        spotLight.shadows = LightShadows.Soft;
    }

    void Update()
    {
        if (GameOverManager.IsGameOver || PauseManager.IsPaused) return;

        if (KeyBindings.GetDown(GameAction.Flashlight)) Toggle();

        if (!IsOn) return;

        float currentDrain = hasUpgrade ? drainRateUpgraded : drainRateNormal;
        currentBattery -= (currentDrain / 60f) * Time.deltaTime;

        if (currentBattery <= 0f)
        {
            currentBattery = 0f;
            ForceOff();
            return;
        }

        UpdateIntensity();
    }

    void UpdateIntensity()
    {
        float percent = BatteryPercent;

        if (percent > lowBatteryThreshold)
        {
            spotLight.intensity = baseIntensity;
            return;
        }

        float intensityScale = dimWhenLow ? Mathf.InverseLerp(0f, lowBatteryThreshold, percent) : 1f;
        flickerTimer += Time.deltaTime * flickerSpeed;
        float flicker = 0.5f + 0.5f * Mathf.Sin(flickerTimer);
        float flickerMultiplier = Mathf.Lerp(minFlickerIntensity, 1f, flicker);

        spotLight.intensity = baseIntensity * intensityScale * flickerMultiplier;
    }

    public void Toggle()
    {
        Debug.Log("1. Apertei F, o Toggle foi chamado!");

        if (!CanUse) 
        {
            Debug.LogWarning("Ação bloqueada: CanUse está falso.");
            return; 
        }

        if (IsOn) 
        {
            ForceOff();
            QuestManager.ReportEvent("flashlight:toggled"); // missão 1.1: ligou e desligou a lanterna
        }
        else
        {
            if (currentBattery <= 0f) 
            {
                Debug.LogWarning("Bateria vazia, não liga.");
                return; 
            }
            
            IsOn = true;
            spotLight.enabled = true;
            spotLight.intensity = baseIntensity;
            
            if (playerMovement != null) 
            {
                Debug.Log("2. Achei o PlayerMovement, enviando SetLanternState(true)");
                playerMovement.SetLanternState(true, true); 
            }
            else
            {
                Debug.LogError("ERRO: PlayerMovement está NULL no Flashlight!");
            }
        }
    }

    public void ForceOff()
    {
        IsOn = false;
        if (spotLight != null) spotLight.enabled = false;
        
        if (playerMovement != null) 
        {
            Debug.Log("2. Desligando lanterna, enviando SetLanternState(false)");
            playerMovement.SetLanternState(false);
        }
    }

    public void TurnOff()
    {
        ForceOff();
    }

    public void Recharge(float amount)
    {
        currentBattery = Mathf.Clamp(currentBattery + amount, 0f, maxBattery);
    }
}
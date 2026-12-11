using UnityEngine;
using TMPro;

[RequireComponent(typeof(Collider))]
public class OxygenStation : MonoBehaviour, IHoldInteractable
{
    [Header("Configuração")]
    public float maxOxygen = 100f;
    public float currentOxygen = 100f;
    public float transferRate = 30f;

    [Header("UI")]
    [Tooltip("Fonte usada na mensagem de 'Ponto de oxigênio vazio'. Se vazio, usa a padrão do HUD.")]
    public TMP_FontAsset notificationFont;

    private bool isBeingHeld = false;
    private PlayerOxygen playerOxygen;

    private Light[] stationLights;
    private float[] baseIntensities; // NOVO: Guarda a força original de cada luz

    void Awake()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;

        // Pega todas as luzes e guarda a intensidade inicial delas
        stationLights = GetComponentsInChildren<Light>(true);
        baseIntensities = new float[stationLights.Length];

        for (int i = 0; i < stationLights.Length; i++)
        {
            if (stationLights[i] != null)
            {
                baseIntensities[i] = stationLights[i].intensity;
            }
        }
    }

    void Start()
    {
        UpdateLights();
    }

    // --- IInteractable Básico ---
    public Transform GetInteractionTransform() => transform;

    public string GetInteractionName()
    {
        if (currentOxygen <= 0f) return "Ponto Vazio";
        return "Segure para Recarregar";
    }

    public float GetCooldownProgress() => 1f;
    public void Interact() { }

    // --- IHoldInteractable ---
    public string GetPromptText()
    {
        if (!isBeingHeld)
            return KeyBindings.Get(GameAction.Interact).DisplayName();

        return Mathf.RoundToInt(currentOxygen) + "%";
    }

    public void OnHoldStart()
    {
        if (currentOxygen <= 0f)
        {
            ShowEmptyNotification();
            return;
        }

        isBeingHeld = true;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) playerOxygen = player.GetComponent<PlayerOxygen>();
    }

    public void OnHoldUpdate()
    {
        if (!isBeingHeld || playerOxygen == null || currentOxygen <= 0f) return;

        if (playerOxygen.currentOxygen < playerOxygen.maxOxygen)
        {
            float amountToTransfer = transferRate * Time.deltaTime;

            amountToTransfer = Mathf.Min(amountToTransfer, currentOxygen);
            float spaceInPlayer = playerOxygen.maxOxygen - playerOxygen.currentOxygen;
            amountToTransfer = Mathf.Min(amountToTransfer, spaceInPlayer);

            currentOxygen -= amountToTransfer;
            playerOxygen.RestoreOxygen(amountToTransfer);

            UpdateLights(); // Atualiza a luz a cada frame que o oxigênio cai

            if (currentOxygen <= 0f)
            {
                currentOxygen = 0f;
                OnHoldEnd();
                BecomeEmpty();
            }
            else if (playerOxygen.currentOxygen >= playerOxygen.maxOxygen)
            {
                OnHoldEnd();
            }
        }
    }

    public void OnHoldEnd()
    {
        isBeingHeld = false;
    }

    // --- Controle das Luzes e UI ---
    void UpdateLights()
    {
        float percent = Mathf.Clamp01(currentOxygen / maxOxygen);
        bool hasOxygen = currentOxygen > 0.01f;

        for (int i = 0; i < stationLights.Length; i++)
        {
            Light l = stationLights[i];
            if (l != null)
            {
                l.enabled = hasOxygen;

                // MUDANÇA AQUI: A intensidade agora escala com a porcentagem (100% = força total, 1% = fraquinha)
                if (hasOxygen && i < baseIntensities.Length)
                {
                    l.intensity = baseIntensities[i] * percent;
                }
            }
        }
    }

    void BecomeEmpty()
    {
        UpdateLights();
        ShowEmptyNotification();
    }

    void ShowEmptyNotification()
    {
        GameplayHUD hud = FindAnyObjectByType<GameplayHUD>();
        if (hud != null)
            hud.ShowTopRightNotification("Ponto de oxigênio vazio.", notificationFont);
    }

    // --- Triggers de Colisão ---
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (InteractionUI.Instance != null)
                InteractionUI.Instance.AddNearby(this);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (InteractionUI.Instance != null)
                InteractionUI.Instance.RemoveNearby(this);
        }
    }
}
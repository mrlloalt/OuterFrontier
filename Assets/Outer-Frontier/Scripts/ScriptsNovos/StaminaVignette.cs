using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class StaminaVignette : MonoBehaviour
{
    [Header("Referências")]
    public PlayerMovement playerMovement;

    [Header("Configuração do Efeito")]
    [Tooltip("Cor base da tela (preto com alguma opacidade).")]
    public Color vignetteColor = new Color(0f, 0f, 0f, 0.6f);

    [Tooltip("Velocidade da pulsação.")]
    public float pulseSpeed = 4f;

    [Tooltip("Em qual porcentagem de stamina o efeito para de piscar (0.5 = 50%).")]
    [Range(0f, 1f)]
    public float stopAtStaminaPercent = 0.5f;

    private Image vignetteImage;

    void Awake()
    {
        vignetteImage = GetComponent<Image>();
        vignetteImage.raycastTarget = false; // Não bloquear cliques
        vignetteImage.color = new Color(0f, 0f, 0f, 0f); // Começa invisível
    }

    void Update()
    {
        if (playerMovement == null || PauseManager.IsPaused || GameOverManager.IsGameOver) return;

        float staminaPercent = playerMovement.currentStamina / playerMovement.maxStamina;

        // Se o player está exausto E a stamina ainda não chegou a 50%
        if (playerMovement.IsExhausted && staminaPercent < stopAtStaminaPercent)
        {
            // Faz a opacidade oscilar entre 20% e 100% da cor configurada
            float pulse = (Mathf.Sin(Time.unscaledTime * pulseSpeed) + 1f) / 2f;
            Color c = vignetteColor;
            c.a = Mathf.Lerp(0.2f, vignetteColor.a, pulse);
            vignetteImage.color = c;
        }
        else
        {
            // Se chegou a 50% ou não está exausto, faz um fade out suave
            vignetteImage.color = Color.Lerp(vignetteImage.color, new Color(0f, 0f, 0f, 0f), Time.deltaTime * 5f);
        }
    }
}
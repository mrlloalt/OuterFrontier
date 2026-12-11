using UnityEngine;

[RequireComponent(typeof(Light))]
public class FireFlicker : MonoBehaviour
{
    private Light fireLight;
    private float baseIntensity;
    private float baseRange;

    [Header("Intensidade")]
    public float minIntensityMultiplier = 0.8f;
    public float maxIntensityMultiplier = 1.2f;

    [Header("Velocidade")]
    public float flickerSpeed = 5f;

    [Header("Movimento (Balançar)")]
    [Tooltip("Quanto a luz se move. Ajuste para a sua escala (ex: 2 ou 5).")]
    public float positionShakeAmount = 0.5f;

    private Vector3 basePosition;

    void Start()
    {
        fireLight = GetComponent<Light>();
        baseIntensity = fireLight.intensity;
        baseRange = fireLight.range;
        basePosition = transform.localPosition;
    }

    void Update()
    {
        // Usa Perlin Noise para um piscar suave e orgânico (não é aleatório seco)
        float noise = Mathf.PerlinNoise(Time.time * flickerSpeed, 0f);

        // Muda a intensidade da luz
        fireLight.intensity = baseIntensity * Mathf.Lerp(minIntensityMultiplier, maxIntensityMultiplier, noise);

        // Dá uma leve balançada na posição da luz para criar sombras dançantes
        float shakeX = (Mathf.PerlinNoise(Time.time * flickerSpeed, 100f) - 0.5f) * positionShakeAmount;
        float shakeZ = (Mathf.PerlinNoise(Time.time * flickerSpeed, 200f) - 0.5f) * positionShakeAmount;

        transform.localPosition = basePosition + new Vector3(shakeX, 0f, shakeZ);
    }
}
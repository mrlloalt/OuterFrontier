using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Prende o anel de stamina no centro do retrato do HUD, ancorado no canto superior esquerdo.
/// Roda sozinho (nao precisa colocar em cena) e nao mexe no GameplayHUD.
/// Usa os campos publicos GameplayHUD.portrait e GameplayHUD.staminaRing.
/// </summary>
public static class StaminaRingPin
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Run();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { Run(); }

    static void Run()
    {
        GameplayHUD hud = Object.FindAnyObjectByType<GameplayHUD>(FindObjectsInactive.Include);
        if (hud != null) hud.StartCoroutine(PinRoutine(hud));
    }

    static IEnumerator PinRoutine(GameplayHUD hud)
    {
        // Espera o UIScaleNormalizer e o layout assentarem
        yield return null;
        yield return null;
        Pin(hud);
    }

    static void Pin(GameplayHUD hud)
    {
        if (hud == null || hud.staminaRing == null || hud.portrait == null) return;

        RectTransform ring = hud.staminaRing.rectTransform;
        RectTransform parent = ring.parent as RectTransform;
        RectTransform center = hud.portrait.rectTransform;
        if (parent == null) return;

        Canvas.ForceUpdateCanvases();

        Vector3 worldCenter = center.TransformPoint(center.rect.center);
        Vector3 local = parent.InverseTransformPoint(worldCenter);
        Vector2 topLeft = new Vector2(parent.rect.xMin, parent.rect.yMax);

        ring.anchorMin = new Vector2(0f, 1f);
        ring.anchorMax = new Vector2(0f, 1f);
        ring.pivot = new Vector2(0.5f, 0.5f);
        ring.anchoredPosition = new Vector2(local.x - topLeft.x, local.y - topLeft.y);
    }
}

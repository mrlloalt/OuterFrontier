using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public class FadeManager : MonoBehaviour
{
    public static FadeManager Instance;

    [Header("Configuração")]
    public Image fadeImage;
    public float fadeDuration = 1f;
    public float blackScreenDelay = 2f;

    private Coroutine currentFade;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else if (Instance != this) { Destroy(gameObject); return; }
    }

    void Start()
    {
        // GARANTE QUE O FADE FIQUE POR CIMA DO HUD
        if (fadeImage != null)
        {
            Canvas fadeCanvas = fadeImage.GetComponent<Canvas>();
            if (fadeCanvas == null) fadeCanvas = fadeImage.gameObject.AddComponent<Canvas>();
            fadeCanvas.overrideSorting = true;
            fadeCanvas.sortingOrder = 9999;
            if (fadeImage.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
                fadeImage.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        }
        StartFadeIn();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // A cena de craft é carregada por cima: sem tela preta
        if (mode == LoadSceneMode.Additive) return;
        if (SceneLoader.Instance != null && SceneLoader.Instance.IsTransitioning) return;
        StartFadeIn();
    }

    void OnDestroy()
    {
        if (Instance == this) { SceneManager.sceneLoaded -= OnSceneLoaded; Instance = null; }
    }

    public void StartFadeIn()
    {
        if (currentFade != null) StopCoroutine(currentFade);
        currentFade = StartCoroutine(FadeIn());
    }

    public void StartFadeOut()
    {
        if (currentFade != null) StopCoroutine(currentFade);
        currentFade = StartCoroutine(FadeOut());
    }

    public IEnumerator FadeOut()
    {
        if (fadeImage == null) yield break;

        fadeImage.gameObject.SetActive(true);
        Color c = fadeImage.color;
        float startAlpha = c.a;
        float t = 0f;

        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            c.a = Mathf.Lerp(startAlpha, 1f, Mathf.Clamp01(t / fadeDuration));
            fadeImage.color = c;
            yield return null;
        }

        c.a = 1f;
        fadeImage.color = c;
        currentFade = null;
    }

    public IEnumerator FadeIn()
    {
        if (fadeImage == null) yield break;

        Color c = fadeImage.color;
        c.a = 1f;
        fadeImage.color = c;

        if (blackScreenDelay > 0f)
        {
            float timer = 0f;
            while (timer < blackScreenDelay)
            {
                timer += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            c.a = 1f - Mathf.Clamp01(t / fadeDuration);
            fadeImage.color = c;
            yield return null;
        }

        c.a = 0f;
        fadeImage.color = c;
        currentFade = null;
    }
}
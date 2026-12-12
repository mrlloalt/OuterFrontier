using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CrowbarPromptUI : MonoBehaviour
{
    private static CrowbarPromptUI instance;
    public static CrowbarPromptUI Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<CrowbarPromptUI>(FindObjectsInactive.Include);

                if (instance == null)
                {
                    GameObject prefab = Resources.Load<GameObject>("UI/PéDeCabraUI");
                    if (prefab != null)
                    {
                        GameObject go = Instantiate(prefab);
                        go.name = "PéDeCabraUI";
                        instance = go.GetComponent<CrowbarPromptUI>();
                    }
                }
            }
            return instance;
        }
    }

    public enum PromptState
    {
        MissingItem, // Mostra apenas "Aviso"
        Ready,       // Mostra apenas "Usar"
        InProgress   // Mostra apenas "Usando" + "Slider"
    }

    [Header("Elementos do Prefab PéDeCabraUI")]
    public TMP_Text avisoText;
    public TMP_Text usarText;
    public TMP_Text usandoText;
    public Slider progressSlider;

    private Component currentOwner;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        HideImmediate();
    }

    public void Show(Component owner, PromptState state, string message, float progress = 0f)
    {
        currentOwner = owner;

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        if (avisoText != null)
        {
            bool active = state == PromptState.MissingItem;
            avisoText.gameObject.SetActive(active);
            if (active && !string.IsNullOrEmpty(message))
                avisoText.text = message;
        }

        if (usarText != null)
        {
            bool active = state == PromptState.Ready;
            usarText.gameObject.SetActive(active);
            if (active && !string.IsNullOrEmpty(message))
                usarText.text = message;
        }

        if (usandoText != null)
        {
            bool active = state == PromptState.InProgress;
            usandoText.gameObject.SetActive(active);
            if (active && !string.IsNullOrEmpty(message))
                usandoText.text = message;
        }

        if (progressSlider != null)
        {
            bool showSlider = state == PromptState.InProgress;
            progressSlider.gameObject.SetActive(showSlider);
            if (showSlider)
                progressSlider.value = Mathf.Clamp01(progress);
        }
    }

    public void Hide(Component owner)
    {
        if (currentOwner != null && currentOwner != owner)
            return;

        HideImmediate();
    }

    public void HideImmediate()
    {
        currentOwner = null;
        if (avisoText != null) avisoText.gameObject.SetActive(false);
        if (usarText != null) usarText.gameObject.SetActive(false);
        if (usandoText != null) usandoText.gameObject.SetActive(false);
        if (progressSlider != null) progressSlider.gameObject.SetActive(false);
        gameObject.SetActive(false);
    }
}
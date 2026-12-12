using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Tela de Game Over montada por código: fundo com respingos, título brilhante "Você morreu..."
/// e dois botões de pincel (Continuar / Sair) embaixo.
/// Sprites em Resources/UI/GameOver/: Background, Title, Button.
/// Se algum sprite faltar, TryCreate devolve null e o GameOverManager usa o painel antigo da cena.
/// </summary>
public sealed class GameOverScreen : MonoBehaviour
{
    // Ajustes (referência 1920x1080)
    private static readonly Vector2 TitlePosition = new Vector2(0f, -81f);   // centro do título em relação ao centro da tela
    private static readonly Vector2 ButtonSize = new Vector2(700f, 80f);
    private const float ButtonY = -390f;
    private const float ButtonX = 445f;

    public TMP_Text TimerLabel { get; private set; }

    private CanvasGroup rootGroup;
    private CanvasGroup titleGroup;
    private CanvasGroup buttonsGroup;
    private RectTransform title;

    public static GameOverScreen TryCreate(bool adultDeath, TMP_FontAsset font, Action onContinue, Action onExit)
    {
        Sprite background = Resources.Load<Sprite>("UI/GameOver/Background");
        Sprite titleSprite = Resources.Load<Sprite>("UI/GameOver/Title");
        Sprite buttonSprite = Resources.Load<Sprite>("UI/GameOver/Button");
        if (background == null || buttonSprite == null || (titleSprite == null && !adultDeath)) return null;

        GameObject root = new GameObject("GameOverScreenUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        GameOverScreen screen = root.AddComponent<GameOverScreen>();

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 500;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        // O UIScaleNormalizer forca 1280x720 em todo canvas; o override mantem 1920x1080
        UICanvasScaleOverride scaleOverride = root.AddComponent<UICanvasScaleOverride>();
        scaleOverride.referenceResolution = new Vector2(1920f, 1080f);
        scaleOverride.match = 0.5f;

        screen.rootGroup = root.GetComponent<CanvasGroup>();
        screen.rootGroup.alpha = 0f;

        // Base preta + fundo (cobre a tela sem esticar)
        Image black = NewImage("Base", root.transform, null);
        Stretch(black.rectTransform);
        black.color = Color.black;
        black.raycastTarget = true; // bloqueia cliques no que estiver atras

        Image bg = NewImage("Fundo", root.transform, background);
        Stretch(bg.rectTransform);
        bg.raycastTarget = false;
        AspectRatioFitter fit = bg.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 1920f / 1080f;

        // Título
        GameObject titleGroupObj = new GameObject("Titulo", typeof(RectTransform), typeof(CanvasGroup));
        titleGroupObj.transform.SetParent(root.transform, false);
        screen.title = titleGroupObj.GetComponent<RectTransform>();
        screen.titleGroup = titleGroupObj.GetComponent<CanvasGroup>();
        screen.titleGroup.alpha = 0f;
        screen.titleGroup.blocksRaycasts = false;
        Center(screen.title, TitlePosition, new Vector2(1699f, 1685f));

        if (adultDeath || titleSprite == null)
        {
            TextMeshProUGUI text = NewText("TextoFinal", screen.title, "FINAL RUIM\nO Adulto morreu", 130f, Color.white, font);
            text.rectTransform.sizeDelta = new Vector2(1500f, 500f);
            text.rectTransform.anchoredPosition = new Vector2(0f, 146f);
        }
        else
        {
            Image titleImage = NewImage("Imagem", screen.title, titleSprite);
            Center(titleImage.rectTransform, Vector2.zero, new Vector2(titleSprite.rect.width, titleSprite.rect.height));
            titleImage.raycastTarget = false;
        }

        // Cronômetro discreto (usado quando há reinício automático)
        screen.TimerLabel = NewText("Timer", root.transform, "", 34f, new Color(1f, 1f, 1f, 0.65f), font);
        Center(screen.TimerLabel.rectTransform, new Vector2(0f, -250f), new Vector2(1200f, 60f));

        // Botões
        GameObject buttonsObj = new GameObject("Botoes", typeof(RectTransform), typeof(CanvasGroup));
        buttonsObj.transform.SetParent(root.transform, false);
        Stretch((RectTransform)buttonsObj.transform);
        screen.buttonsGroup = buttonsObj.GetComponent<CanvasGroup>();
        screen.buttonsGroup.alpha = 0f;

        string continueLabel = adultDeath ? "Voltar ao menu" : "Continuar";
        Action leftAction = adultDeath ? onExit : onContinue;
        screen.BuildButton(buttonsObj.transform, adultDeath ? "Voltar ao menu" : continueLabel, new Vector2(adultDeath ? 0f : -ButtonX, ButtonY), buttonSprite, font, leftAction);
        if (!adultDeath)
            screen.BuildButton(buttonsObj.transform, "Sair", new Vector2(ButtonX, ButtonY), buttonSprite, font, onExit);

        return screen;
    }

    public IEnumerator FadeIn(float duration)
    {
        // Fundo e título aparecem juntos; os botões entram logo depois
        float t = 0f;
        duration = Mathf.Max(0.05f, duration);
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            rootGroup.alpha = k;
            yield return null;
        }
        rootGroup.alpha = 1f;

        // Título: surge devagar, com um leve "zoom out"
        t = 0f;
        float titleTime = 1.1f;
        while (t < titleTime)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / titleTime);
            float ease = 1f - (1f - k) * (1f - k);
            titleGroup.alpha = ease;
            float s = Mathf.Lerp(1.08f, 1f, ease);
            title.localScale = new Vector3(s, s, 1f);
            if (k > 0.55f) buttonsGroup.alpha = Mathf.Clamp01((k - 0.55f) / 0.45f);
            yield return null;
        }
        titleGroup.alpha = 1f;
        buttonsGroup.alpha = 1f;
    }

    private void BuildButton(Transform parent, string label, Vector2 position, Sprite brush, TMP_FontAsset font, Action onClick)
    {
        GameObject go = new GameObject("Botao_" + label, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)go.transform;
        Center(rect, position, ButtonSize);

        Image image = go.AddComponent<Image>();
        image.sprite = brush;
        image.color = Color.white;
        image.type = Image.Type.Simple;

        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => { if (onClick != null) onClick(); });

        TextMeshProUGUI text = NewText("Texto", rect, label, 46f, Color.black, font);
        Stretch(text.rectTransform);

        go.AddComponent<GameOverButtonFx>().Setup(image);
    }

    // ---------------- helpers ----------------

    private static Image NewImage(string name, Transform parent, Sprite sprite)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        return image;
    }

    private static TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color, TMP_FontAsset font)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    private static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }

    private static void Center(RectTransform r, Vector2 position, Vector2 size)
    {
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = position;
        r.sizeDelta = size;
    }
}

/// <summary>Hover (clareia e cresce), clique (encolhe e volta com mola). Usa tempo sem escala.</summary>
internal sealed class GameOverButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private Image image;
    private bool hovered, pressed;
    private float scale = 1f, velocity;

    public void Setup(Image target) { image = target; }

    public void OnPointerEnter(PointerEventData e) { hovered = true; }
    public void OnPointerExit(PointerEventData e) { hovered = false; pressed = false; }
    public void OnPointerDown(PointerEventData e) { pressed = true; }
    public void OnPointerUp(PointerEventData e) { if (pressed) velocity += 2.2f; pressed = false; }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float goal = pressed ? 0.94f : (hovered ? 1.04f : 1f);
        velocity += (goal - scale) * 700f * dt;
        velocity *= Mathf.Exp(-15f * dt);
        scale += velocity * dt;
        transform.localScale = new Vector3(scale, scale, 1f);

        if (image != null)
        {
            float g = pressed ? 0.78f : (hovered ? 0.92f : 1f);
            image.color = new Color(g, g, g, 1f);
        }
    }
}

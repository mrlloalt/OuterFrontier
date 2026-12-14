using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class BossBreathingMinigame : MonoBehaviour
{
    [Header("UI")]
    public GameObject minigamePanel;
    public RectTransform leftNote;
    public RectTransform rightNote;
    public RectTransform leftTargetZone;
    public RectTransform rightTargetZone;
    public Slider breathingBar;
    public TMP_Text resultText;
    public CanvasGroup minigameCanvasGroup;

    [Header("Entrada")]
    public float minigameAppearDelay = 1.5f;
    public float fadeInDuration = 0.75f;

    [Header("Saída")]
    public float exitDelay = 2f;
    public float fadeOutDuration = 0.75f;

    [Header("Ritmo")]
    public float noteSpeed = 500f;
    public float noteDisappearDistance = 150f;

    [Header("Duração")]
    public float gameDuration = 15f;

    [Header("Respiração")]
    public float maxBreathing = 100f;
    public float breathingDrain = 5f;
    public float hitRecovery = 8f;
    public float missDamage = 15f;

    [Header("Precisão")]
    public float perfectRange = 25f;
    public float goodRange = 60f;

    [Header("Dificuldade por Sanidade")]
    public PlayerSanity playerSanity;
    public float maxDifficultyNoteMultiplier = 1.5f;
    public float minPerfectRangeMultiplier = 0.75f;
    public float minGoodRangeMultiplier = 0.85f;

    [Header("UI Nova (sprites em Resources/UI/Minigame)")]
    [Tooltip("Monta a UI nova por código (barra com mão, círculo indicador, corações). Se faltar algum sprite, usa a UI antiga.")]
    public bool useNewUI = true;
    [Tooltip("Distância do centro até os corações pretos (alvos).")]
    public float heartTargetX = 655f;
    [Tooltip("Distância do centro de onde os corações brancos (notas) saem.")]
    public float heartSpawnX = 130f;

    private const float StageWidth = 1920f;
    private const float StageHeight = 1080f;
    private const float HeartRowY = -90f;
    private const float BarY = 213f;
    private const float BarLeft = -430f;
    private const float BarRight = 520f;

    private bool newUIBuilt;
    private bool newUIActive;
    private RectTransform stage;
    private RectTransform indicator;
    private RectTransform monsterHand;
    private Vector2 monsterBasePosition;
    private Coroutine leftPulse, rightPulse;

    private float breathing;
    private float gameTimer;
    private bool playing = false;
    private bool leftNoteActive = false;
    private bool rightNoteActive = false;

    public bool MinigameFinished { get; private set; }
    public bool MinigameWon { get; private set; }

    void Awake()
    {
        if (minigameCanvasGroup == null) minigameCanvasGroup = GetComponent<CanvasGroup>();
    }

    void Start()
    {
        if (playerSanity == null)
        {
            playerSanity = GetComponentInParent<PlayerSanity>();
            if (playerSanity == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) playerSanity = player.GetComponent<PlayerSanity>();
            }
        }
    }

    void Update()
    {
        if (!playing) return;
        if (GameOverManager.IsGameOver || !HidingSpot.PlayerIsHiding) { StopMinigame(); return; }

        gameTimer += Time.deltaTime;
        MoveNotes();

        breathing -= breathingDrain * Time.deltaTime;
        if (breathing < 0) breathing = 0;
        breathingBar.value = breathing;
        UpdateIndicator();

        if (KeyBindings.GetDown(GameAction.MinigameLeft)) CheckLeftNote();
        if (KeyBindings.GetDown(GameAction.MinigameRight)) CheckRightNote();

        // Venceu se o tempo acabou (e ainda tem respiração)
        if (gameTimer >= gameDuration) WinMinigame();

        // Perdeu SOMENTE se a respiração zerar
        if (breathing <= 0) LoseMinigame();
    }

    public void StartMinigame()
    {
        if (!HidingSpot.PlayerIsHiding) return;
        StartCoroutine(StartMinigameRoutine());
    }

    IEnumerator StartMinigameRoutine()
    {
        playing = false;
        if (minigamePanel != null) minigamePanel.SetActive(true);
        BuildNewUI();
        FitStage();

        breathing = maxBreathing; gameTimer = 0f;
        MinigameFinished = false; MinigameWon = false;

        breathingBar.maxValue = maxBreathing; breathingBar.value = breathing;
        if (resultText != null) resultText.text = "";
        UpdateIndicator();

        leftNoteActive = false; rightNoteActive = false;
        leftNote.gameObject.SetActive(false); rightNote.gameObject.SetActive(false);

        yield return new WaitForSeconds(minigameAppearDelay);

        if (GameOverManager.IsGameOver || !HidingSpot.PlayerIsHiding) yield break;

        if (minigameCanvasGroup != null)
        {
            minigameCanvasGroup.alpha = 0f;
            float timer = 0f;
            while (timer < fadeInDuration)
            {
                if (GameOverManager.IsGameOver || !HidingSpot.PlayerIsHiding) yield break;
                timer += Time.deltaTime;
                minigameCanvasGroup.alpha = Mathf.Clamp01(timer / fadeInDuration);
                yield return null;
            }
            minigameCanvasGroup.alpha = 1f;
        }

        playing = true;
        StartCoroutine(NoteLoop());
    }

    float GetSanityPercentage() => (playerSanity == null || playerSanity.maxSanity <= 0f) ? 1f : Mathf.Clamp01(playerSanity.currentSanity / playerSanity.maxSanity);
    float GetCurrentNoteSpeed() => noteSpeed * Mathf.Lerp(maxDifficultyNoteMultiplier, 1f, GetSanityPercentage());
    float GetCurrentPerfectRange() => Mathf.Lerp(perfectRange * minPerfectRangeMultiplier, perfectRange, GetSanityPercentage());
    float GetCurrentGoodRange() => Mathf.Lerp(goodRange * minGoodRangeMultiplier, goodRange, GetSanityPercentage());

    void MoveNotes()
    {
        float currentNoteSpeed = GetCurrentNoteSpeed();
        if (newUIActive)
        {
            // UI nova: os corações brancos saem do centro e vão até os corações pretos, nas laterais
            if (leftNoteActive)
            {
                leftNote.anchoredPosition += Vector2.left * currentNoteSpeed * Time.deltaTime;
                if (leftNote.anchoredPosition.x <= leftTargetZone.anchoredPosition.x - noteDisappearDistance) MissLeftNote();
            }
            if (rightNoteActive)
            {
                rightNote.anchoredPosition += Vector2.right * currentNoteSpeed * Time.deltaTime;
                if (rightNote.anchoredPosition.x >= rightTargetZone.anchoredPosition.x + noteDisappearDistance) MissRightNote();
            }
            return;
        }

        if (leftNoteActive)
        {
            leftNote.anchoredPosition += Vector2.right * currentNoteSpeed * Time.deltaTime;
            if (leftNote.anchoredPosition.x >= leftTargetZone.anchoredPosition.x + noteDisappearDistance) MissLeftNote();
        }
        if (rightNoteActive)
        {
            rightNote.anchoredPosition += Vector2.left * currentNoteSpeed * Time.deltaTime;
            if (rightNote.anchoredPosition.x <= rightTargetZone.anchoredPosition.x - noteDisappearDistance) MissRightNote();
        }
    }

    void CheckLeftNote()
    {
        if (!leftNoteActive) return;
        float distance = Mathf.Abs(leftNote.anchoredPosition.x - leftTargetZone.anchoredPosition.x);
        if (distance <= GetCurrentPerfectRange()) { leftNoteActive = false; leftNote.gameObject.SetActive(false); PerfectHit(); PulseTarget(leftTargetZone, 1.4f, true); }
        else if (distance <= GetCurrentGoodRange()) { leftNoteActive = false; leftNote.gameObject.SetActive(false); GoodHit(); PulseTarget(leftTargetZone, 1.2f, true); }
        else MissLeftNote();
    }

    void CheckRightNote()
    {
        if (!rightNoteActive) return;
        float distance = Mathf.Abs(rightNote.anchoredPosition.x - rightTargetZone.anchoredPosition.x);
        if (distance <= GetCurrentPerfectRange()) { rightNoteActive = false; rightNote.gameObject.SetActive(false); PerfectHit(); PulseTarget(rightTargetZone, 1.4f, false); }
        else if (distance <= GetCurrentGoodRange()) { rightNoteActive = false; rightNote.gameObject.SetActive(false); GoodHit(); PulseTarget(rightTargetZone, 1.2f, false); }
        else MissRightNote();
    }

    void SpawnLeftNote()
    {
        if (!playing) return;
        leftNote.gameObject.SetActive(true);
        leftNote.anchoredPosition = new Vector2(newUIActive ? -heartSpawnX : -600f, leftTargetZone.anchoredPosition.y);
        leftNoteActive = true;
    }

    void SpawnRightNote()
    {
        if (!playing) return;
        rightNote.gameObject.SetActive(true);
        rightNote.anchoredPosition = new Vector2(newUIActive ? heartSpawnX : 600f, rightTargetZone.anchoredPosition.y);
        rightNoteActive = true;
    }

    IEnumerator NoteLoop()
    {
        yield return new WaitForSeconds(Random.Range(0.3f, 1.2f));
        while (playing)
        {
            int randomSide = Random.Range(0, 2);
            if (randomSide == 0) { SpawnLeftNote(); yield return new WaitUntil(() => !leftNoteActive || !playing); }
            else { SpawnRightNote(); yield return new WaitUntil(() => !rightNoteActive || !playing); }
            if (!playing) yield break;
            yield return new WaitForSeconds(Random.Range(0.01f, 0.2f));
        }
    }

    void PerfectHit() { breathing = Mathf.Min(breathing + hitRecovery, maxBreathing); breathingBar.value = breathing; ShowResult("PERFECT!", new Color(0.25f, 0.85f, 0.3f)); }
    void GoodHit() { breathing = Mathf.Min(breathing + hitRecovery * 0.5f, maxBreathing); breathingBar.value = breathing; ShowResult("GOOD", new Color(1f, 0.85f, 0.15f)); }
    void MissLeftNote() { leftNoteActive = false; leftNote.gameObject.SetActive(false); PulseTarget(leftTargetZone, 0.7f, true); breathing = Mathf.Max(breathing - missDamage, 0); breathingBar.value = breathing; ShowResult("MISS", new Color(0.9f, 0.12f, 0.12f)); }
    void MissRightNote() { rightNoteActive = false; rightNote.gameObject.SetActive(false); PulseTarget(rightTargetZone, 0.7f, false); breathing = Mathf.Max(breathing - missDamage, 0); breathingBar.value = breathing; ShowResult("MISS", new Color(0.9f, 0.12f, 0.12f)); }

    // ------------------------------------------------------------
    // UI nova
    // ------------------------------------------------------------

    private static Sprite LoadSprite(string name) => Resources.Load<Sprite>("UI/Minigame/" + name);

    private RectTransform MakeImage(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        image.preserveAspect = true;
        return rect;
    }

    void BuildNewUI()
    {
        if (!useNewUI || minigamePanel == null) return;
        if (newUIBuilt) { newUIActive = stage != null; return; }
        newUIBuilt = true;

        Sprite bar = LoadSprite("Bar");
        Sprite circle = LoadSprite("Indicator");
        Sprite heartWhite = LoadSprite("HeartWhite");
        Sprite heartBlack = LoadSprite("HeartBlack");
        Sprite monster = LoadSprite("Monster");
        if (bar == null || circle == null || heartWhite == null || heartBlack == null || monster == null)
        {
            Debug.LogWarning("[Minigame] Sprites em Resources/UI/Minigame não encontrados. Usando a UI antiga.");
            newUIActive = false;
            return;
        }

        TMP_FontAsset resultFont = resultText != null ? resultText.font : null;

        // Esconde a UI antiga (os objetos continuam existindo, só não aparecem)
        foreach (Transform child in minigamePanel.transform)
            child.gameObject.SetActive(false);

        GameObject root = new GameObject("MinigameUI_Novo", typeof(RectTransform));
        root.transform.SetParent(minigamePanel.transform, false);
        stage = root.GetComponent<RectTransform>();
        stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0.5f);
        stage.pivot = new Vector2(0.5f, 0.5f);
        stage.anchoredPosition = Vector2.zero;
        stage.sizeDelta = new Vector2(StageWidth, StageHeight);

        // Barra de respiração: o círculo anda pela barra e a mão do monstro espera na ponta esquerda
        float barCenter = (BarLeft + BarRight) * 0.5f;
        MakeImage("Barra", stage, bar, new Vector2(barCenter, BarY), new Vector2(BarRight - BarLeft + 5f, 24f));
        indicator = MakeImage("Indicador", stage, circle, new Vector2(BarRight, BarY), new Vector2(60f, 60f));
        monsterBasePosition = new Vector2(BarLeft - 15f, BarY + 20f);
        monsterHand = MakeImage("Monstro", stage, monster, monsterBasePosition, new Vector2(190f, 268f));

        // Alvos (pretos) e notas (brancas)
        leftTargetZone = MakeImage("AlvoEsquerdo", stage, heartBlack, new Vector2(-heartTargetX, HeartRowY), new Vector2(150f, 156f));
        rightTargetZone = MakeImage("AlvoDireito", stage, heartBlack, new Vector2(heartTargetX, HeartRowY), new Vector2(150f, 156f));
        leftNote = MakeImage("NotaEsquerda", stage, heartWhite, new Vector2(-heartSpawnX, HeartRowY), new Vector2(240f, 244f));
        rightNote = MakeImage("NotaDireita", stage, heartWhite, new Vector2(heartSpawnX, HeartRowY), new Vector2(240f, 244f));
        leftNote.gameObject.SetActive(false);
        rightNote.gameObject.SetActive(false);

        // Texto de resultado (PERFECT / GOOD / MISS) embaixo, no centro da tela
        GameObject textGO = new GameObject("TextoResultado", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textGO.transform.SetParent(stage, false);
        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = new Vector2(0f, -400f);
        textRect.sizeDelta = new Vector2(900f, 150f);
        TextMeshProUGUI resultLabel = textGO.GetComponent<TextMeshProUGUI>();
        if (resultFont != null) resultLabel.font = resultFont;
        resultLabel.fontSize = 100f;
        resultLabel.fontStyle = FontStyles.Bold;
        resultLabel.alignment = TextAlignmentOptions.Center;
        resultLabel.textWrappingMode = TextWrappingModes.NoWrap;
        resultLabel.raycastTarget = false;
        resultLabel.text = "";
        resultText = resultLabel;

        newUIActive = true;
    }

    private Coroutine resultRoutine;

    // Mostra PERFECT / GOOD / MISS com cor, dá um "pop" e some depois de um instante
    void ShowResult(string message, Color color)
    {
        if (resultText == null) return;
        resultText.text = message;
        resultText.color = color;
        if (!newUIActive || !isActiveAndEnabled) return;
        if (resultRoutine != null) StopCoroutine(resultRoutine);
        resultRoutine = StartCoroutine(ResultRoutine(color));
    }

    IEnumerator ResultRoutine(Color color)
    {
        float t = 0f, pop = 0.12f, hold = 0.45f, fade = 0.4f;
        while (t < pop + hold + fade)
        {
            t += Time.deltaTime;
            float scale = t < pop ? Mathf.Lerp(1.35f, 1f, t / pop) : 1f;
            float alpha = t < pop + hold ? 1f : 1f - (t - pop - hold) / fade;
            resultText.rectTransform.localScale = new Vector3(scale, scale, 1f);
            resultText.color = new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
            yield return null;
        }
        resultText.text = "";
        resultRoutine = null;
    }

    // Ajusta a escala para o palco 1920x1080 caber no painel, qualquer que seja o Canvas
    void FitStage()
    {
        if (!newUIActive || stage == null) return;
        RectTransform parent = stage.parent as RectTransform;
        if (parent == null) return;
        float w = parent.rect.width, h = parent.rect.height;
        if (w <= 1f || h <= 1f) { stage.localScale = Vector3.one; return; }
        float scale = Mathf.Min(w / StageWidth, h / StageHeight);
        stage.localScale = new Vector3(scale, scale, 1f);
    }

    // O círculo anda da direita (respiração cheia) até a mão do monstro (respiração zerada)
    void UpdateIndicator()
    {
        if (!newUIActive || indicator == null) return;

        float t = maxBreathing <= 0f ? 0f : Mathf.Clamp01(breathing / maxBreathing);
        float x = Mathf.Lerp(BarLeft + 70f, BarRight, t);
        indicator.anchoredPosition = new Vector2(x, BarY);

        // A mão treme mais quando a respiração está baixa
        if (monsterHand != null)
        {
            float fear = 1f - t;
            float shake = fear > 0.6f ? (fear - 0.6f) * 25f : 0f;
            Vector2 offset = shake > 0f ? new Vector2(Mathf.Sin(Time.time * 55f), Mathf.Cos(Time.time * 47f)) * shake : Vector2.zero;
            monsterHand.anchoredPosition = monsterBasePosition + offset;
        }
    }

    // Acerto: o coração preto "pulsa"; erro: ele encolhe e volta
    void PulseTarget(RectTransform target, float peak, bool left)
    {
        if (!newUIActive || target == null || !isActiveAndEnabled) return;
        if (left) { if (leftPulse != null) StopCoroutine(leftPulse); leftPulse = StartCoroutine(PulseRoutine(target, peak)); }
        else { if (rightPulse != null) StopCoroutine(rightPulse); rightPulse = StartCoroutine(PulseRoutine(target, peak)); }
    }

    IEnumerator PulseRoutine(RectTransform target, float peak)
    {
        float duration = 0.22f, t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            float s = Mathf.Lerp(peak, 1f, k * k);
            if (target != null) target.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        if (target != null) target.localScale = Vector3.one;
    }

    void WinMinigame()
    {
        if (!playing) return;
        playing = false;

        // Sobreviveu ao tempo! O Boss vai embora.
        MinigameWon = true;
        Debug.Log("Minigame concluído. O jogador sobreviveu.");

        StartCoroutine(EndMinigameRoutine());
    }

    void LoseMinigame()
    {
        if (!playing) return;
        playing = false;
        MinigameFinished = true;
        MinigameWon = false;

        Debug.Log("O jogador morreu: a barra de respiração zerou.");

        StartCoroutine(FadeOutAfterLoss());
    }

    IEnumerator EndMinigameRoutine()
    {
        playing = false;
        yield return new WaitForSeconds(exitDelay);
        if (minigameCanvasGroup != null)
        {
            float timer = 0f; float startingAlpha = minigameCanvasGroup.alpha;
            while (timer < fadeOutDuration) { timer += Time.deltaTime; minigameCanvasGroup.alpha = Mathf.Lerp(startingAlpha, 0f, timer / fadeOutDuration); yield return null; }
            minigameCanvasGroup.alpha = 0f;
        }
        if (minigamePanel != null) minigamePanel.SetActive(false);
        leftNoteActive = false; rightNoteActive = false;
        leftNote.gameObject.SetActive(false); rightNote.gameObject.SetActive(false);
        MinigameFinished = true;
    }

    IEnumerator FadeOutAfterLoss()
    {
        if (minigameCanvasGroup != null)
        {
            float timer = 0f; float startingAlpha = minigameCanvasGroup.alpha;
            while (timer < fadeOutDuration) { timer += Time.deltaTime; minigameCanvasGroup.alpha = Mathf.Lerp(startingAlpha, 0f, timer / fadeOutDuration); yield return null; }
            minigameCanvasGroup.alpha = 0f;
        }
        if (minigamePanel != null) minigamePanel.SetActive(false);
        leftNoteActive = false; rightNoteActive = false;
        leftNote.gameObject.SetActive(false); rightNote.gameObject.SetActive(false);
    }

    public void StopMinigame()
    {
        playing = false;
        // IMPORTANTE: MinigameFinished = true faz o loop do BossEncounterManager sair.
        // O manager então checa MinigameWon (false) e mostra GameOver — que é o comportamento
        // correto quando o player saiu do esconderijo no meio do minigame.
        MinigameFinished = true;
        MinigameWon = false;
        leftNoteActive = false; rightNoteActive = false;
        if (leftNote != null) leftNote.gameObject.SetActive(false);
        if (rightNote != null) rightNote.gameObject.SetActive(false);
        if (minigameCanvasGroup != null) minigameCanvasGroup.alpha = 0f;
        if (minigamePanel != null) minigamePanel.SetActive(false);
    }
}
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

        breathing = maxBreathing; gameTimer = 0f;
        MinigameFinished = false; MinigameWon = false;

        breathingBar.maxValue = maxBreathing; breathingBar.value = breathing;
        if (resultText != null) resultText.text = "";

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
        if (distance <= GetCurrentPerfectRange()) { leftNoteActive = false; leftNote.gameObject.SetActive(false); PerfectHit(); }
        else if (distance <= GetCurrentGoodRange()) { leftNoteActive = false; leftNote.gameObject.SetActive(false); GoodHit(); }
        else MissLeftNote();
    }

    void CheckRightNote()
    {
        if (!rightNoteActive) return;
        float distance = Mathf.Abs(rightNote.anchoredPosition.x - rightTargetZone.anchoredPosition.x);
        if (distance <= GetCurrentPerfectRange()) { rightNoteActive = false; rightNote.gameObject.SetActive(false); PerfectHit(); }
        else if (distance <= GetCurrentGoodRange()) { rightNoteActive = false; rightNote.gameObject.SetActive(false); GoodHit(); }
        else MissRightNote();
    }

    void SpawnLeftNote()
    {
        if (!playing) return;
        leftNote.gameObject.SetActive(true);
        leftNote.anchoredPosition = new Vector2(-600f, leftTargetZone.anchoredPosition.y);
        leftNoteActive = true;
    }

    void SpawnRightNote()
    {
        if (!playing) return;
        rightNote.gameObject.SetActive(true);
        rightNote.anchoredPosition = new Vector2(600f, rightTargetZone.anchoredPosition.y);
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

    void PerfectHit() { breathing = Mathf.Min(breathing + hitRecovery, maxBreathing); breathingBar.value = breathing; if (resultText != null) resultText.text = "PERFECT!"; }
    void GoodHit() { breathing = Mathf.Min(breathing + hitRecovery * 0.5f, maxBreathing); breathingBar.value = breathing; if (resultText != null) resultText.text = "GOOD"; }
    void MissLeftNote() { leftNoteActive = false; leftNote.gameObject.SetActive(false); breathing = Mathf.Max(breathing - missDamage, 0); breathingBar.value = breathing; if (resultText != null) resultText.text = "MISS"; }
    void MissRightNote() { rightNoteActive = false; rightNote.gameObject.SetActive(false); breathing = Mathf.Max(breathing - missDamage, 0); breathingBar.value = breathing; if (resultText != null) resultText.text = "MISS"; }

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
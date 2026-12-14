using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StoryIntroManager : MonoBehaviour
{
    public static StoryIntroManager Instance;
    public static bool CabinExited { get; private set; }
    private static bool introFinishedForSession;

    [Header("Referência")]
    public SimpleDialogueUI dialogueUI;

    private const string IntroEventId = "talk:adulto";

    // A fonte da verdade e o diario de missoes (salvo no save e zerado em jogo novo).
    // Antes era um static que sobrevivia entre jogos: depois de jogar uma vez, um jogo novo
    // pulava o dialogo inicial; e carregar um save num app recem-aberto repetia a introducao.
    public bool IntroFinished => HasFinishedIntro;
    public static bool HasFinishedIntro => QuestManager.Journal != null && QuestManager.Journal.HasEvent(IntroEventId);
    private bool isPlayingSequence;
    private bool isTransitioning;
    private bool isRepeatWarning;
    private int currentLineIndex;

    private readonly List<string> pdfLines = new List<string>
    {
        "Por anos, seus pais e todos nós lutamos para manter a colônia de pé neste lugar hostil.",
        "Mas aquela criatura foi tirando tudo de nós, um por um, até não restar mais nada.",
        "O último ataque acabou com o resto do grupo. Agora, só sobramos nós dois neste maldito lugar...",
        "Eu prometi aos seus pais que manteria você seguro, garoto... e ver você passar por tudo isso parte o que resta de mim.",
        "Aquela coisa está mais agressiva do que nunca, e não vamos durar muito se continuarmos escondidos aqui.",
        "Nossa única esperança de sair deste planeta é terminar o comunicador de longo alcance para enviar um pedido de socorro.",
        "Enquanto eu não consigo transmitir o sinal, precisamos sobreviver à escuridão.",
        "Odeio ter que pedir isso a você... Ainda é só uma criança, não deveria carregar esse peso sozinho.",
        "Mas estou ferido demais para andar lá fora agora. Preciso que você vá até a floresta buscar suprimentos.",
        "Procure também nas antigas estações de pesquisa e no bunker da colônia. As peças que faltam para o comunicador devem estar lá.",
        "Por favor, tome cuidado. Mantenha sua lanterna sempre acesa — a luz é a única coisa que mantém aquela criatura afastada.",
        "Se encontrar sucata ou materiais úteis, traga para mim. Eu te ajudo a fabricar ferramentas melhores aqui na cabana.",
        "E não desligue o seu walkie-talkie por um segundo sequer. Se ouvir qualquer barulho estranho ou sentir medo, me chame na hora, está bem?"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStoryState()
    {
        Instance = null;
        CabinExited = false;
        introFinishedForSession = false;
    }

    private void Awake()
    {
        Instance = this;
    }

    public static void ResetForNewGame()
    {
        CabinExited = false;
        introFinishedForSession = false;
        WalkieTalkieUI.CanUseWalkieTalkie = false;
    }

    private void Start()
    {
        PlayerMovement.SetControlsLocked(false);

        if (IntroFinished)
        {
            // Ao voltar à cabana em uma sessão já iniciada, preserva os controles normais.
            PlayerMovement.CanRun = true;
            Flashlight.CanUse = true;
            return;
        }

        WalkieTalkieUI.CanUseWalkieTalkie = false;
        // Na primeira visita à cabana, a introdução libera esses recursos depois.
        PlayerMovement.CanRun = false;
        Flashlight.CanUse = false;
    }

    private void Update()
    {
        if (PauseManager.IsPaused || !isPlayingSequence || isTransitioning || dialogueUI == null) return;

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
        {
            if (!dialogueUI.TryAdvance()) return;

            if (isRepeatWarning)
                StartCoroutine(FinishRepeatWarning());
            else
                NextLine();
        }
    }

    public void StartIntro()
    {
        if (isPlayingSequence || IntroFinished || dialogueUI == null) return;

        isPlayingSequence = true;
        isRepeatWarning = false;
        isTransitioning = false;
        LockPlayer(true);
        dialogueUI.Show(true);
        dialogueUI.SetText("Ah, você acordou. Eu estava montando isso pra você.");
        currentLineIndex = -1;
    }

    public void ShowRepeatWarning()
    {
        if (!IntroFinished || CabinExited || isPlayingSequence || dialogueUI == null) return;

        isPlayingSequence = true;
        isRepeatWarning = true;
        isTransitioning = false;
        LockPlayer(true);
        dialogueUI.Show();
        dialogueUI.SetText("Tenha cuidado, por favor...");
    }

    public static void MarkCabinExited()
    {
        CabinExited = true;
    }

    private void NextLine()
    {
        if (currentLineIndex == -1)
        {
            StartCoroutine(GiveFlashlightSequence());
            return;
        }

        if (currentLineIndex < pdfLines.Count)
        {
            dialogueUI.SetText(pdfLines[currentLineIndex]);
            currentLineIndex++;
            return;
        }

        StartCoroutine(FinishIntroSequence());
    }

    private IEnumerator GiveFlashlightSequence()
    {
        isTransitioning = true;
        dialogueUI.FadeOut();
        yield return WaitUnpaused(dialogueUI.fadeDuration);

        GameplayHUD hud = FindAnyObjectByType<GameplayHUD>();
        if (hud != null)
            hud.ShowCenterNotification("Você recebeu uma lanterna");

        yield return WaitUnpaused(3f);

        dialogueUI.FadeIn();
        yield return new WaitForSecondsRealtime(dialogueUI.fadeDuration);

        currentLineIndex = 0;
        isTransitioning = false;
        NextLine();
    }

    private IEnumerator FinishIntroSequence()
    {
        isTransitioning = true;
        dialogueUI.FadeOut();
        yield return new WaitForSecondsRealtime(dialogueUI.fadeDuration);
        dialogueUI.Hide();

        QuestManager.ReportEvent("talk:adulto");
        introFinishedForSession = true;
        isPlayingSequence = false;
        isTransitioning = false;
        LockPlayer(false);
    }

    private IEnumerator FinishRepeatWarning()
    {
        isTransitioning = true;
        dialogueUI.FadeOut();
        yield return new WaitForSecondsRealtime(dialogueUI.fadeDuration);
        dialogueUI.Hide();

        isPlayingSequence = false;
        isRepeatWarning = false;
        isTransitioning = false;
        LockPlayer(false);
    }

    private IEnumerator WaitUnpaused(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (!PauseManager.IsPaused)
                elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private void LockPlayer(bool locked)
    {
        PlayerMovement.SetControlsLocked(locked);
        PlayerMovement.CanRun = !locked;
        Flashlight.CanUse = !locked;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            LockPlayer(false);
        }
    }
}
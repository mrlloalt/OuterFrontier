using System.Collections;
using UnityEngine;

public class ForestIntroTrigger : MonoBehaviour
{
    public SimpleDialogueUI dialogueUI;
    public PlayerMovement playerMovement;

    public string[] lines =
    {
        "Aqui ao redor essas árvores nos protegem, mas não temos muitos mais recursos.",
        "Fale comigo se precisar, o Walkie-Talkie deve durar o suficiente."
    };

    private int currentLine;
    private bool isPlaying;
    private bool isTransitioning;

    private void Start()
    {
        StoryIntroManager.MarkCabinExited();

        if (QuestManager.Journal.HasEvent("dialogo_floresta_visto"))
        {
            WalkieTalkieUI.CanUseWalkieTalkie = true;
            return;
        }

        if (playerMovement == null)
            playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (dialogueUI == null)
            dialogueUI = FindAnyObjectByType<SimpleDialogueUI>();

        StartCoroutine(PlayIntro());
    }

    private void Update()
    {
        if (PauseManager.IsPaused || !isPlaying || isTransitioning || dialogueUI == null) return;

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
        {
            if (!dialogueUI.TryAdvance()) return;
            NextLine();
        }
    }

    private IEnumerator PlayIntro()
    {
        isPlaying = true;
        PlayerMovement.SetControlsLocked(true);

        yield return WaitUnpaused(0.5f);
        if (FadeManager.Instance != null && FadeManager.Instance.fadeImage != null)
        {
            while (FadeManager.Instance.fadeImage.color.a > 0.1f)
            {
                while (PauseManager.IsPaused) yield return null;
                yield return null;
            }
        }

        if (dialogueUI == null)
        {
            Debug.LogError("[ForestIntroTrigger] SimpleDialogueUI não encontrado.", this);
            FinishWithoutDialogue();
            yield break;
        }

        dialogueUI.Show();
        yield return WaitUnpaused(0.2f);

        currentLine = 0;
        dialogueUI.SetText(lines[currentLine]);
    }

    private void NextLine()
    {
        currentLine++;
        if (currentLine < lines.Length)
        {
            dialogueUI.SetText(lines[currentLine]);
            return;
        }

        StartCoroutine(FinishIntro());
    }

    private IEnumerator FinishIntro()
    {
        isTransitioning = true;
        dialogueUI.FadeOut();
        yield return WaitUnpaused(dialogueUI.fadeDuration);
        dialogueUI.Hide();

        isPlaying = false;
        isTransitioning = false;
        PlayerMovement.SetControlsLocked(false);

        QuestManager.ReportEvent("dialogo_floresta_visto");
        WalkieTalkieUI.CanUseWalkieTalkie = true;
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

    private void FinishWithoutDialogue()
    {
        isPlaying = false;
        PlayerMovement.SetControlsLocked(false);
        QuestManager.ReportEvent("dialogo_floresta_visto");
        WalkieTalkieUI.CanUseWalkieTalkie = true;
    }

    private void OnDestroy()
    {
        if (isPlaying)
            PlayerMovement.SetControlsLocked(false);
    }
}
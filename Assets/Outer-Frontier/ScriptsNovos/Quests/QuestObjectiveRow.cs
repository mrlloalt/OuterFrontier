using TMPro;
using UnityEngine;

public sealed class QuestObjectiveRow : MonoBehaviour
{
    public TMP_Text descriptionText;
    public TMP_Text progressText;
    public GameObject completedMark;
    public Color pendingColor = new Color(0.88f, 0.87f, 0.82f);
    public Color completedColor = new Color(0.57f, 0.78f, 0.6f);

    public void Display(QuestData.Objective objective, int count, bool questComplete)
    {
        bool complete = questComplete || count >= objective.RequiredAmount;
        if (descriptionText != null) { descriptionText.text = objective.description; descriptionText.color = complete ? completedColor : pendingColor; }
        if (progressText != null) progressText.text = complete ? "OK" : count + "/" + objective.RequiredAmount;
        if (completedMark != null) completedMark.SetActive(complete);
    }
}

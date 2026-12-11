using UnityEngine;

/// <summary>Liga interações, diálogos e áreas às quests sem criar essas mecânicas.</summary>
[AddComponentMenu("OuterFrontier/Quests/Quest Event Relay")]
public sealed class QuestEventRelay : MonoBehaviour
{
    [Tooltip("ID exato do StoryEvent configurado no asset da missão.")]
    public string eventId;
    [Tooltip("Opcional. Só registra enquanto esta missão estiver ativa. Útil para conversas específicas.")]
    public string requiredActiveQuestId;
    [Tooltip("Apenas para descoberta de áreas: requer Collider com Is Trigger e a configuração de física usual do Unity.")]
    public bool reportOnPlayerEnter;

    // Pode ser ligado a um UnityEvent no Inspector. Não desbloqueia portas nem consome itens.
    public void Report()
    {
        if (!Application.isPlaying || string.IsNullOrWhiteSpace(eventId)) return;
        if (!string.IsNullOrWhiteSpace(requiredActiveQuestId) &&
            QuestManager.Journal.ActiveQuest?.questId != requiredActiveQuestId) return;
        QuestManager.ReportEvent(eventId);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (reportOnPlayerEnter && other.GetComponentInParent<PlayerMovement>() != null) Report();
    }

    [ContextMenu("Registrar evento (somente Play Mode)")]
    private void ReportForTesting() => Report();
}

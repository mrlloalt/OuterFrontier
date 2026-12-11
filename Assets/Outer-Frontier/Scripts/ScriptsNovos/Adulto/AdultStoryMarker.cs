using UnityEngine;

/// <summary>Attach to a story location trigger to report its milestone once per session.</summary>
[RequireComponent(typeof(Collider))]
public sealed class AdultStoryMarker : MonoBehaviour
{
    public AdultStoryMilestone milestone = AdultStoryMilestone.SouthBunkerDiscovered;
    private bool reported;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (reported || !other.CompareTag("Player"))
            return;

        reported = true;
        AdultStatusManager.ReportMilestone(milestone);
    }
}

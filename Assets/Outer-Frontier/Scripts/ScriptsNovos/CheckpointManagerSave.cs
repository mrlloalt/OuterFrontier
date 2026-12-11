using UnityEngine;

/// <summary>
/// Parte do CheckpointManager usada pelo save.
/// Para funcionar, a classe CheckpointManager precisa ser "partial":
///     public partial class CheckpointManager : MonoBehaviour
/// </summary>
public partial class CheckpointManager
{
    /// <summary>Restaura o checkpoint gravado (inclusive a cena dele, que pode ser outra).</summary>
    public void RestoreCheckpoint(bool has, Vector3 position, string scene)
    {
        if (!has)
        {
            ClearCheckpoint();
            return;
        }

        checkpointPosition = position;
        checkpointScene = scene;
        hasCheckpoint = true;
    }
}

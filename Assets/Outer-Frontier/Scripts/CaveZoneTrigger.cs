using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Detecta a entrada e saída do jogador na área interna da caverna.
/// A zona é criada pela IsometricCamera a partir dos limites dos renderers da caverna.
/// </summary>
public class CaveZoneTrigger : MonoBehaviour
{
    private IsometricCamera cameraController;
    private readonly HashSet<Collider> playerColliders = new HashSet<Collider>();

    public void Initialize(IsometricCamera controller)
    {
        cameraController = controller;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!BelongsToPlayer(other)) return;

        playerColliders.Add(other);
        UpdatePlayerState();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!playerColliders.Remove(other)) return;
        UpdatePlayerState();
    }

    private bool BelongsToPlayer(Collider other)
    {
        Transform root = other.transform.root;
        return other.CompareTag("Player") || (root != null && root.CompareTag("Player"));
    }

    private void UpdatePlayerState()
    {
        if (cameraController != null)
            cameraController.SetPlayerInsideCave(playerColliders.Count > 0);
    }

    private void OnDisable()
    {
        playerColliders.Clear();
        if (cameraController != null)
            cameraController.SetPlayerInsideCave(false);
    }
}

using UnityEngine;

public interface IHoldInteractable : IInteractable
{
    void OnHoldStart();
    void OnHoldUpdate();
    void OnHoldEnd();
    string GetPromptText(); // Para substituir o "E" pela porcentagem
}
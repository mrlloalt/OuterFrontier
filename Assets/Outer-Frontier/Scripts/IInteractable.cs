using UnityEngine;

public interface IInteractable
{
    void Interact();
    Transform GetInteractionTransform();
    string GetInteractionName();
    float GetCooldownProgress(); // Retorna 0 (bloqueado) a 1 (pronto)
}
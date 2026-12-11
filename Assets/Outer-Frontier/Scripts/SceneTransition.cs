using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransition : MonoBehaviour, IInteractable
{
    [Header("Configuração")]
    public string sceneToLoad;
    public string spawnPointName = "SpawnPoint";

    [Tooltip("Texto que aparece no prompt. Ex: 'Entrar na Casa'")]
    public string actionName = "Entrar";

    [Tooltip("Arraste o objeto vazio 'PromptPoint' aqui para o anel aparecer no lugar certo.")]
    public Transform promptAnchor;

    public Transform GetInteractionTransform()
    {
        return promptAnchor != null ? promptAnchor : transform;
    }

    public string GetInteractionName() => actionName;

    // NOVO: Transição não tem delay
    public float GetCooldownProgress() => 1f;

    public void Interact()
    {
        if (PauseManager.IsPaused || GameOverManager.IsGameOver) return;

        // A primeira saída da cabana só é liberada após a introdução com o Adulto.
        if (SceneManager.GetActiveScene().name == "InHouse" &&
            (StoryIntroManager.Instance == null || !StoryIntroManager.Instance.IntroFinished))
        {
            Debug.Log("[SceneTransition] Fale com o Adulto antes de sair da cabana.", this);
            return;
        }
        if (SceneLoader.Instance != null && SceneLoader.Instance.IsTransitioning) return;

        if (SceneManager.GetActiveScene().name == "InHouse")
            StoryIntroManager.MarkCabinExited();

        SceneLoader.Instance.LoadScene(sceneToLoad, spawnPointName);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (InteractionUI.Instance != null) InteractionUI.Instance.AddNearby(this);
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (InteractionUI.Instance != null) InteractionUI.Instance.RemoveNearby(this);
        }
    }
}
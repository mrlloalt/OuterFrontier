using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Owns the additive visit, including cancellation while the scene is loading.</summary>
public sealed class CraftingSceneSession : MonoBehaviour
{
    public const string SceneName = "Crafting";
    private readonly Dictionary<Canvas, bool> previousCanvases = new Dictionary<Canvas, bool>();
    private MonoBehaviour owner;
    private PlayerMovement movement;
    private bool movementWasEnabled;
    private float previousTimeScale;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;
    private bool suspended;
    private bool closeRequested;
    private bool restored;
    private Scene loadedScene;
    private GameObject interfaceRoot;
    private Action onClosed;

    public void Begin(MonoBehaviour source, PlayerMovement playerMovement,
        Func<GameObject, bool> bindInterface, Action closed)
    {
        owner = source;
        movement = playerMovement;
        onClosed = closed;
        DontDestroyOnLoad(gameObject);
        SuspendExploration();
        StartCoroutine(Visit(bindInterface));
    }

    private void SuspendExploration()
    {
        previousTimeScale = Time.timeScale;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        movementWasEnabled = movement != null && movement.enabled;
        suspended = true;
        if (movement != null) movement.enabled = false;
        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            previousCanvases[canvas] = canvas.enabled;
            canvas.enabled = false;
        }
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Update()
    {
        if (owner == null || !owner.isActiveAndEnabled) RequestClose();
    }

    public void RequestClose()
    {
        closeRequested = true;
        if (interfaceRoot != null) interfaceRoot.SetActive(false);
    }

    private IEnumerator Visit(Func<GameObject, bool> bindInterface)
    {
        AsyncOperation loading = null;
        try { loading = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive); }
        catch (Exception exception) { Debug.LogException(exception, this); }
        if (loading == null)
        {
            Finish();
            yield break;
        }
        yield return loading;
        loadedScene = SceneManager.GetSceneByName(SceneName);
        if (!closeRequested && owner != null && loadedScene.IsValid() && loadedScene.isLoaded)
        {
            try
            {
                CraftingSceneView view = null;
                foreach (GameObject root in loadedScene.GetRootGameObjects())
                {
                    view = root.GetComponentInChildren<CraftingSceneView>(true);
                    if (view != null) break;
                }
                interfaceRoot = view != null ? view.CreateInterface() : null;
                if (interfaceRoot == null || !bindInterface(interfaceRoot))
                    closeRequested = true;
                else
                    interfaceRoot.SetActive(true);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                closeRequested = true;
            }
        }
        else closeRequested = true;

        while (!closeRequested) yield return null;
        if (interfaceRoot != null) interfaceRoot.SetActive(false);
        if (loadedScene.IsValid() && loadedScene.isLoaded)
        {
            AsyncOperation unloading = SceneManager.UnloadSceneAsync(loadedScene);
            if (unloading != null) yield return unloading;
        }
        Finish();
    }

    private void Finish()
    {
        RestoreExploration();
        Action callback = onClosed;
        onClosed = null;
        callback?.Invoke();
        Destroy(gameObject);
    }

    private void RestoreExploration()
    {
        if (!suspended || restored) return;
        restored = true;
        // A separate Game Over, if triggered externally, keeps ownership of its pause.
        if (!GameOverManager.IsGameOver && !PauseManager.IsPaused) Time.timeScale = previousTimeScale;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
        if (movement != null) movement.enabled = movementWasEnabled;
        foreach (var entry in previousCanvases)
            if (entry.Key != null) entry.Key.enabled = entry.Value;
        previousCanvases.Clear();
    }

    private void OnDestroy()
    {
        RestoreExploration();
        onClosed?.Invoke();
        onClosed = null;
    }
}

using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Adiciona o controle ao prefab existente sem reconstruir nem mover seus Panels.</summary>
public static class QuestToggleButtonSetup
{
    private const string PrefabPath = "Assets/UI/Prefabs/QuestHUD.prefab";

    [InitializeOnLoadMethod]
    private static void RegisterRequestHandler()
    {
        EditorApplication.update -= ProcessRequest;
        EditorApplication.update += ProcessRequest;
    }

    private static void ProcessRequest()
    {
        if (!File.Exists("Library/QuestToggleButton.request") || EditorApplication.isCompiling ||
            EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete("Library/QuestToggleButton.request");
        try
        {
            Install();
            File.WriteAllText("Library/QuestToggleButton.result", "OK: botão de recolher/abrir adicionado ao prefab QuestHUD.");
        }
        catch (Exception e)
        {
            File.WriteAllText("Library/QuestToggleButton.result", e.ToString());
            Debug.LogException(e);
        }
    }

    [MenuItem("Tools/Quests/Adicionar botão minimizar ao HUD")]
    public static void Install()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var tracker = root.GetComponent<QuestTrackerUI>();
            if (tracker == null) throw new InvalidOperationException("QuestTrackerUI não encontrado no prefab.");
            var panel = root.transform.Find("QuestPanel");
            if (panel == null) throw new InvalidOperationException("QuestPanel não encontrado no prefab.");
            tracker.panelRoot = panel.gameObject;

            Transform existing = root.transform.Find("QuestToggleButton");
            GameObject buttonObject;
            if (existing != null) buttonObject = existing.gameObject;
            else
            {
                buttonObject = new GameObject("QuestToggleButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                var rect = buttonObject.GetComponent<RectTransform>();
                rect.SetParent(root.transform, false);
                rect.anchorMin = rect.anchorMax = Vector2.one;
                rect.pivot = Vector2.one;
                rect.anchoredPosition = new Vector2(-40, -40);
                rect.sizeDelta = new Vector2(42, 42);
                var image = buttonObject.GetComponent<Image>();
                image.color = new Color(0.24f, 0.075f, 0.065f, 0.98f);
                image.raycastTarget = true;
                var button = buttonObject.GetComponent<Button>();
                button.targetGraphic = image;
                button.transition = Selectable.Transition.ColorTint;
                button.colors = new ColorBlock
                {
                    normalColor = Color.white,
                    highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f),
                    pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f),
                    selectedColor = Color.white,
                    disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f),
                    colorMultiplier = 1f,
                    fadeDuration = 0.1f
                };

                var labelObject = new GameObject("ToggleLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                var labelRect = labelObject.GetComponent<RectTransform>();
                labelRect.SetParent(buttonObject.transform, false);
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = Vector2.zero;
                labelRect.offsetMax = Vector2.zero;
                var label = labelObject.GetComponent<TextMeshProUGUI>();
                label.font = TMP_Settings.defaultFontAsset;
                label.text = "X";
                label.fontSize = 28;
                label.alignment = TextAlignmentOptions.Center;
                label.color = new Color(0.96f, 0.93f, 0.88f);
                label.raycastTarget = false;
            }

            tracker.toggleButton = buttonObject.GetComponent<Button>();
            tracker.toggleLabel = buttonObject.GetComponentInChildren<TMP_Text>(true);
            if (tracker.toggleButton == null || tracker.toggleLabel == null)
                throw new InvalidOperationException("O botão precisa conter Button e texto TMP.");

            var canvasGroup = root.GetComponent<CanvasGroup>();
            if (canvasGroup != null) { canvasGroup.blocksRaycasts = true; canvasGroup.interactable = true; }
            // Canvas sem GraphicRaycaster renderiza o botão, mas nunca recebe o clique do EventSystem.
            var raycaster = root.GetComponent<GraphicRaycaster>();
            if (raycaster == null) raycaster = root.AddComponent<GraphicRaycaster>();
            raycaster.ignoreReversedGraphics = true;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[QUEST] Botão de recolher/abrir salvo no prefab. O painel mantém seus Panels e posições.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}

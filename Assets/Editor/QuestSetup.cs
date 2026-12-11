using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Criação no EDITOR. O jogo nunca reconstrói nem reposiciona este layout.</summary>
public static class QuestSetup
{
    public const string PrefabPath = "Assets/UI/Prefabs/QuestHUD.prefab";
    public const string CatalogPath = "Assets/Resources/Quests/QuestCatalog.asset";
    private static string[] GetGameplayScenePaths()
    {
        var paths = new System.Collections.Generic.List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid).Replace('\\', '/');
            string sceneName = Path.GetFileNameWithoutExtension(path);
            if (string.Equals(sceneName, SaveManager.MenuSceneName, StringComparison.Ordinal) || sceneName == "Crafting") continue;
            paths.Add(path);
        }
        paths.Sort(StringComparer.Ordinal);
        return paths.ToArray();
    }

    // Pedido explícito da instalação inicial; não altera cenas em toda inicialização do editor.
    [InitializeOnLoadMethod]
    private static void RegisterRequestHandler()
    {
        EditorApplication.update -= ProcessRequest;
        EditorApplication.update += ProcessRequest;
    }

    private static void ProcessRequest()
    {
        if (!File.Exists("Library/QuestSetup.request") || EditorApplication.isCompiling ||
            EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete("Library/QuestSetup.request");
        try
        {
            Install();
            QuestSystemValidation.Run();
            File.WriteAllText("Library/QuestSetup.result", "OK: assets, prefab, cenas e validação concluídos.");
        }
        catch (Exception e)
        {
            File.WriteAllText("Library/QuestSetup.result", e.ToString());
            Debug.LogException(e);
        }
    }

    [MenuItem("Tools/Quests/Instalar painel e missões nas cenas")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Saia do Play Mode antes de instalar as quests.");
        string[] scenePaths = GetGameplayScenePaths();
        foreach (string path in scenePaths)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            if (scene.IsValid() && scene.isLoaded && scene.isDirty)
                throw new InvalidOperationException("Salve suas alterações na cena antes de instalar as quests: " + path);
        }
        CreateDefinitions();
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null) prefab = CreatePrefab();

        Scene originalActive = SceneManager.GetActiveScene();
        try
        {
            foreach (string path in scenePaths)
            {
                Scene scene = SceneManager.GetSceneByPath(path);
                bool alreadyOpen = scene.IsValid() && scene.isLoaded;
                if (!alreadyOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    bool exists = false;
                    foreach (GameObject root in scene.GetRootGameObjects())
                        if (root.GetComponentInChildren<QuestTrackerUI>(true) != null) exists = true;
                    if (exists) continue;
                    PrefabUtility.InstantiatePrefab(prefab, scene);
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Não foi possível salvar " + path);
                }
                finally { if (!alreadyOpen) EditorSceneManager.CloseScene(scene, true); }
            }
        }
        finally { if (originalActive.IsValid() && originalActive.isLoaded) SceneManager.SetActiveScene(originalActive); }
        Debug.Log("[QUEST] Instalação concluída. Edite QuestHUD > QuestPanel na Hierarchy ou abra o prefab. Layouts existentes são preservados.");
    }

    private static void CreateDefinitions()
    {
        Directory.CreateDirectory("Assets/Resources/Quests");
        AssetDatabase.Refresh();
        if (AssetDatabase.LoadAssetAtPath<QuestCatalog>(CatalogPath) != null) return;
        QuestData shelter = LoadOrCreateQuest("Assets/Resources/Quests/PrepararAbrigo.asset", "preparar_abrigo", "Preparar o abrigo",
            "Encontre um lugar seguro e recolha recursos.",
            new QuestData.Objective { id = "entrar_cabana", description = "Entre na cabana", type = QuestObjectiveType.VisitScene, sceneName = "InHouse" },
            new QuestData.Objective { id = "coletar_fungo", description = "Colete um fungo comum", type = QuestObjectiveType.CollectItem, item = ItemType.FungoComum, requiredAmount = 1 });
        QuestData food = LoadOrCreateQuest("Assets/Resources/Quests/PrimeiraRefeicao.asset", "primeira_refeicao", "Primeira refeição",
            "Use a fabricação do NPC da cabana.",
            new QuestData.Objective { id = "fabricar_carne", description = "Prepare carne cozida", type = QuestObjectiveType.CraftItem, item = ItemType.CarneCozida });
        QuestCatalog catalog = ScriptableObject.CreateInstance<QuestCatalog>();
        catalog.quests.Add(shelter);
        // Exemplo de crafting disponível para adicionar ao catálogo após distribuir os ingredientes no cenário.
        AssetDatabase.CreateAsset(catalog, CatalogPath);
        AssetDatabase.SaveAssets();
    }

    private static QuestData LoadOrCreateQuest(string path, string id, string title, string description, params QuestData.Objective[] objectives)
    {
        QuestData quest = AssetDatabase.LoadAssetAtPath<QuestData>(path);
        if (quest != null) return quest;
        quest = ScriptableObject.CreateInstance<QuestData>();
        quest.questId = id; quest.title = title; quest.description = description;
        quest.objectives.AddRange(objectives);
        AssetDatabase.CreateAsset(quest, path);
        return quest;
    }

    private static GameObject CreatePrefab()
    {
        Directory.CreateDirectory("Assets/UI/Prefabs");
        var root = new GameObject("QuestHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        try
        {
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var scaleOverride = root.AddComponent<UICanvasScaleOverride>();
            scaleOverride.referenceResolution = scaler.referenceResolution;
            CanvasGroup group = root.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false; group.interactable = false;

            var panel = Panel("QuestPanel", root.transform, new Vector2(1, 1), new Vector2(-40, -40), new Vector2(380, 350), new Color(0.035f, 0.04f, 0.05f, 0.92f));
            panel.pivot = Vector2.one;
            Sprite brush = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/HUD/hud_inventory_window.png");
            if (brush != null) panel.GetComponent<Image>().sprite = brush;
            var header = Panel("HeaderPanel", panel, new Vector2(0, 1), new Vector2(24, -20), new Vector2(332, 64), Color.clear);
            var section = Text("SectionText", header, "MISSÃO ATUAL", new Vector2(0, 0), new Vector2(332, 22), 15, new Color(0.82f, 0.28f, 0.23f));
            var title = Text("QuestTitle", header, "Preparar o abrigo", new Vector2(0, -26), new Vector2(332, 36), 25, new Color(0.94f, 0.92f, 0.87f));
            title.fontStyle = FontStyles.Bold;
            var descriptionPanel = Panel("DescriptionPanel", panel, new Vector2(0, 1), new Vector2(24, -90), new Vector2(332, 46), Color.clear);
            var description = Text("DescriptionText", descriptionPanel, "Encontre um lugar seguro e recolha recursos.", Vector2.zero, new Vector2(332, 46), 17, new Color(0.72f, 0.73f, 0.72f));
            var objectives = Panel("ObjectivesPanel", panel, new Vector2(0, 1), new Vector2(24, -150), new Vector2(332, 160), Color.clear);
            var rows = new QuestObjectiveRow[4];
            for (int i = 0; i < rows.Length; i++)
            {
                var row = Panel("ObjectivePanel_" + (i + 1), objectives, new Vector2(0, 1), new Vector2(0, -i * 39), new Vector2(332, 34), new Color(1, 1, 1, 0.025f));
                var view = row.gameObject.AddComponent<QuestObjectiveRow>();
                view.descriptionText = Text("ObjectiveText", row, i == 0 ? "Entre na cabana" : "Colete um fungo comum", new Vector2(10, -3), new Vector2(246, 28), 18, view.pendingColor);
                view.progressText = Text("ProgressText", row, "0/1", new Vector2(262, -3), new Vector2(60, 28), 18, new Color(0.88f, 0.85f, 0.7f));
                view.progressText.alignment = TextAlignmentOptions.Right;
                rows[i] = view;
                if (i >= 2) row.gameObject.SetActive(false);
            }
            var overflow = Text("MoreObjectivesText", panel, "", new Vector2(24, -312), new Vector2(332, 24), 14, Color.gray);
            var ui = root.AddComponent<QuestTrackerUI>();
            ui.canvasGroup = group; ui.sectionText = section; ui.titleText = title; ui.descriptionText = description;
            ui.overflowText = overflow; ui.objectiveRows = rows;
            return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static RectTransform Panel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0, 1); rect.anchoredPosition = position; rect.sizeDelta = size;
        var image = go.GetComponent<Image>(); image.color = color; image.raycastTarget = false;
        return rect;
    }

    private static TMP_Text Text(string name, Transform parent, string value, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = position; rect.sizeDelta = size;
        var text = go.GetComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = value; text.fontSize = fontSize; text.color = color; text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.Normal;
        return text;
    }
}

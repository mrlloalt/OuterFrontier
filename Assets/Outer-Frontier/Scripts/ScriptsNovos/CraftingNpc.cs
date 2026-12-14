using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider))]
[DefaultExecutionOrder(-100)]
public sealed class CraftingNpc : MonoBehaviour, IInteractable
{
    private sealed class FoodOffering
    {
        public readonly ItemType Item;
        public readonly string Name;

        public FoodOffering(ItemType item, string name)
        {
            Item = item;
            Name = name;
        }
    }

    private enum ListMode { Recipes, Food, Questions }
    private enum DetailMode { Recipe, Food, Topic, Conversation }

    private sealed class Recipe
    {
        public readonly string Name;
        public readonly ItemType Output;
        public readonly int OutputCount;
        public readonly Dictionary<ItemType, int> Ingredients;
        public readonly CraftingRecipeData Data;

        public Recipe(string name, ItemType output, int outputCount, params object[] ingredients)
        {
            Name = name;
            Output = output;
            OutputCount = outputCount;
            Ingredients = new Dictionary<ItemType, int>();
            for (int i = 0; i < ingredients.Length; i += 2)
                Ingredients[(ItemType)ingredients[i]] = (int)ingredients[i + 1];
        }

        public Recipe(CraftingRecipeData data)
        {
            Data = data;
            Name = data.RecipeName;
            Output = data.Output;
            OutputCount = data.OutputCount;
            Ingredients = data.GetRequirements();
        }
    }

    private static readonly Recipe[] Recipes =
    {
        new Recipe("Sopa de cogumelo", ItemType.SopaDeCogumelo, 1,
            ItemType.FungoComum, 2, ItemType.AguaPotavel, 1),
        new Recipe("Carne cozida", ItemType.CarneCozida, 1,
            ItemType.CarneCrua, 1, ItemType.Wood, 1),
        new Recipe("Substancia calmante", ItemType.SubistanciaCalmante, 1,
            ItemType.FungoLunaSonos, 1, ItemType.Frasco, 1),
        new Recipe("Comunicador", ItemType.Comunicador, 1,
            ItemType.Componentes, 2, ItemType.FiosDeCobre, 1, ItemType.Battery, 1),
        new Recipe("Garrafa termica", ItemType.GarrafaTermica, 1,
            ItemType.Vidro, 2, ItemType.Tecido, 1, ItemType.Fio, 1),
        new Recipe("Cilindro de oxigenio", ItemType.CilindroDeOxigenio, 1,
            ItemType.Ferro, 2, ItemType.Componentes, 1, ItemType.FiosDeCobre, 1)
    };

    private static readonly Dictionary<ItemType, string> ItemNames = new Dictionary<ItemType, string>
    {
        { ItemType.FungoComum, "Fungo comum" },
        { ItemType.FungoLunaSonos, "Fungo Luna-Sonos" },
        { ItemType.AguaPotavel, "Agua potavel" },
        { ItemType.CarneCrua, "Carne crua" },
        { ItemType.Wood, "Madeira" },
        { ItemType.Frasco, "Frasco" },
        { ItemType.Componentes, "Componentes" },
        { ItemType.FiosDeCobre, "Fios de cobre" },
        { ItemType.Battery, "Bateria" },
        { ItemType.Vidro, "Vidro" },
        { ItemType.Tecido, "Tecido" },
        { ItemType.Fio, "Fio" },
        { ItemType.Ferro, "Ferro" },
        { ItemType.SopaDeCogumelo, "Sopa de cogumelo" },
        { ItemType.CarneCozida, "Carne cozida" },
        { ItemType.SubistanciaCalmante, "Substancia calmante" },
        { ItemType.Comunicador, "Comunicador" },
        { ItemType.GarrafaTermica, "Garrafa termica" },
        { ItemType.CilindroDeOxigenio, "Cilindro de oxigenio" }
    };

    private static readonly FoodOffering[] FoodOfferings =
    {
        new FoodOffering(ItemType.SopaDeCogumelo, "Sopa de cogumelo"),
        new FoodOffering(ItemType.CarneCozida, "Carne cozida"),
        new FoodOffering(ItemType.SopaDeCogumeloComCarne, "Sopa de cogumelo com carne")
    };

    private static readonly AdultQuestionTopic[] QuestionTopics =
    {
        AdultQuestionTopic.Planet,
        AdultQuestionTopic.Creature,
        AdultQuestionTopic.Survivors,
        AdultQuestionTopic.Ship,
        AdultQuestionTopic.Bunkers
    };

    public static bool IsMenuOpen { get; private set; }
    public static bool EscapeConsumedThisFrame => Time.frameCount == lastEscapeCloseFrame;
    private static int lastEscapeCloseFrame = -1;

    private static CraftingNpc activeNpc;
    private PlayerInventory playerInventory;
    private PlayerMovement playerMovement;
    private GameObject canvasObject;
    private CraftingSceneSession craftingSession;
    private GameObject homePanel;
    private GameObject recipesPanel;
    private GameObject recipeDetailsPanel;
    private TextMeshProUGUI messageText;
    private TextMeshProUGUI recipeDetailsText;
    private TextMeshProUGUI conversationText;
    private Button recipeCraftButton;
    private Button recipesBackButton;
    private Button detailsBackButton;
    private Button craftButton;
    private Button shareFoodButton;
    private Button talkButton;
    private Button questionsButton;
    private Button exitButton;
    private ScrollRect detailScroll;
    private Recipe selectedRecipe;
    private readonly List<Button> recipeButtons = new List<Button>();
    private readonly List<Recipe> activeRecipes = new List<Recipe>();
    private ListMode activeListMode;
    private DetailMode detailMode;
    private ItemType selectedFood;
    private AdultQuestionTopic selectedTopic;
    [SerializeField, Min(1f)] private float foodHungerRecovery = 30f;
    private bool playerNearby;
    private static Material npcMaterial;
    private const string GrandpaResourcePath = "Models/Grandpa/Grandpa";
    private const float GrandpaTargetHeight = 1000f;
    private static GameObject grandpaPrefab;
    private static bool grandpaPrefabLoaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterSceneSpawner()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        ScheduleNpc(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ScheduleNpc(scene);
    }

    private static void ScheduleNpc(Scene scene)
    {
        if (SceneLoader.Instance != null)
            SceneLoader.Instance.StartCoroutine(SpawnAfterSceneLoad(scene));
        else
            EnsureNpc(scene);
    }

    private static IEnumerator SpawnAfterSceneLoad(Scene scene)
    {
        yield return null;
        if (SceneManager.GetActiveScene().handle == scene.handle)
            EnsureNpc(scene);
    }

    private static void EnsureNpc(Scene scene)
    {
        if (scene.name != "InHouse")
            return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null || player.GetComponentInParent<PlayerInventory>() == null)
            return;

        CraftingNpc existingNpc = FindAnyObjectByType<CraftingNpc>();
        GameObject npc = existingNpc != null ? existingNpc.gameObject : new GameObject("Cabin Crafting NPC");
        GameObject spawnPoint = GameObject.Find("SpawnPoint");
        Vector3 anchorPosition = spawnPoint != null ? spawnPoint.transform.position : player.transform.position;
        Vector3 right = spawnPoint != null ? spawnPoint.transform.right : player.transform.right;
        right.y = 0f;
        if (right.sqrMagnitude < 0.001f)
            right = Vector3.right;
        npc.transform.position = anchorPosition + right.normalized * 1250f;
        Vector3 direction = player.transform.position - npc.transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f)
            npc.transform.rotation = Quaternion.LookRotation(direction);

        if (existingNpc != null)
            return;

        Rigidbody body = npc.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        npc.AddComponent<CapsuleCollider>();
        npc.AddComponent<CraftingNpc>();
    }

    public Transform GetInteractionTransform() => transform;

    public string GetInteractionName() => "Conversar";

    public float GetCooldownProgress() => 1f;

    public void Interact()
    {
        if (!playerNearby || IsMenuOpen) return;

        // Primeira conversa: toca a introducao antes de abrir o menu de craft
        if (StoryIntroManager.Instance != null && !StoryIntroManager.Instance.IntroFinished)
        {
            StoryIntroManager.Instance.StartIntro();
            return;
        }

        OpenMenu();
    }

    private void Awake()
    {
        IsMenuOpen = false;

        Renderer scenePreview = GetComponent<MeshRenderer>();
        if (scenePreview != null) scenePreview.enabled = false;

        Collider trigger = GetComponent<Collider>();
        trigger.isTrigger = true;
        if (trigger is CapsuleCollider capsule)
        {
            capsule.height = GrandpaTargetHeight;
            capsule.radius = 350f;
            capsule.center = new Vector3(0f, GrandpaTargetHeight * 0.5f, 0f);
        }

        if (transform.childCount == 0)
        {
            if (!CreateGrandpaVisual())
                CreateFallbackVisual();
        }
    }

    private bool CreateGrandpaVisual()
    {
        if (!grandpaPrefabLoaded)
        {
            grandpaPrefab = Resources.Load<GameObject>(GrandpaResourcePath);
            grandpaPrefabLoaded = true;
        }

        if (grandpaPrefab == null)
        {
            Debug.LogWarning("Modelo do NPC nao carregado em Resources/Models/Grandpa/Grandpa.fbx; usando visual substituto.", this);
            return false;
        }

        GameObject model = Instantiate(grandpaPrefab, transform);
        model.name = "GrandpaModel";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Destroy(model);
            Debug.LogWarning("O arquivo Grandpa.fbx nao contem renderers visiveis; usando visual substituto.", this);
            return false;
        }

        Bounds modelBounds = GetBoundsInNpcSpace(model.transform, renderers);
        if (modelBounds.size.y <= 0.001f)
        {
            Destroy(model);
            Debug.LogWarning("Nao foi possivel medir a altura do Grandpa.fbx; usando visual substituto.", this);
            return false;
        }

        float scale = GrandpaTargetHeight / modelBounds.size.y;
        model.transform.localScale = Vector3.one * scale;
        model.transform.localPosition = new Vector3(
            -modelBounds.center.x * scale,
            -modelBounds.min.y * scale,
            -modelBounds.center.z * scale);
        return true;
    }

    private static Bounds GetBoundsInNpcSpace(Transform modelRoot, Renderer[] renderers)
    {
        Bounds combinedBounds = new Bounds();
        bool hasBounds = false;

        foreach (Renderer modelRenderer in renderers)
        {
            Bounds worldBounds = modelRenderer.bounds;
            Vector3 min = worldBounds.min;
            Vector3 max = worldBounds.max;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 worldCorner = new Vector3(
                    (corner & 1) == 0 ? min.x : max.x,
                    (corner & 2) == 0 ? min.y : max.y,
                    (corner & 4) == 0 ? min.z : max.z);
                Vector3 localCorner = modelRoot.InverseTransformPoint(worldCorner);
                if (!hasBounds)
                {
                    combinedBounds = new Bounds(localCorner, Vector3.zero);
                    hasBounds = true;
                }
                else
                {
                    combinedBounds.Encapsulate(localCorner);
                }
            }
        }

        return combinedBounds;
    }

    private void CreateFallbackVisual()
    {
        CreatePrimitivePart("Body", PrimitiveType.Capsule, new Vector3(0f, 500f, 0f),
            new Vector3(280f, 450f, 230f), new Color(0.32f, 0.24f, 0.17f));
        CreatePrimitivePart("Head", PrimitiveType.Sphere, new Vector3(0f, 1030f, 0f),
            new Vector3(250f, 250f, 250f), new Color(0.76f, 0.59f, 0.42f));
        CreatePrimitivePart("Left Arm", PrimitiveType.Capsule, new Vector3(-330f, 510f, 0f),
            new Vector3(120f, 310f, 120f), new Color(0.32f, 0.24f, 0.17f));
        CreatePrimitivePart("Right Arm", PrimitiveType.Capsule, new Vector3(330f, 510f, 0f),
            new Vector3(120f, 310f, 120f), new Color(0.32f, 0.24f, 0.17f));
    }

    private void CreatePrimitivePart(string partName, PrimitiveType primitive, Vector3 position,
        Vector3 scale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(primitive);
        part.name = partName;
        part.transform.SetParent(transform, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        Destroy(part.GetComponent<Collider>());

        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer != null)
        {
            if (npcMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader != null) npcMaterial = new Material(shader);
            }
            if (npcMaterial == null)
                return;

            renderer.sharedMaterial = npcMaterial;
            var properties = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(properties);
            if (npcMaterial.HasProperty("_BaseColor")) properties.SetColor("_BaseColor", color);
            else properties.SetColor("_Color", color);
            renderer.SetPropertyBlock(properties);
        }
    }

    private void Update()
    {
        if (PauseManager.IsPaused) return;

        if (IsMenuOpen && activeNpc == this && Input.GetKeyDown(KeyCode.Escape))
        {
            lastEscapeCloseFrame = Time.frameCount;
            CloseMenu();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInventory = other.GetComponentInParent<PlayerInventory>();
        playerMovement = other.GetComponentInParent<PlayerMovement>();
        playerNearby = playerInventory != null;
        if (playerNearby && InteractionUI.Instance != null)
            InteractionUI.Instance.AddNearby(this);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerNearby = false;
        if (InteractionUI.Instance != null)
            InteractionUI.Instance.RemoveNearby(this);
        if (IsMenuOpen && activeNpc == this)
            CloseMenu();
    }

    private void OnDestroy()
    {
        if (InteractionUI.Instance != null)
            InteractionUI.Instance.RemoveNearby(this);
        if (activeNpc == this)
            CloseMenu();
        if (canvasObject != null)
            Destroy(canvasObject);
    }

    private void OpenMenu()
    {
        if (playerInventory == null || IsMenuOpen || GameOverManager.IsGameOver ||
            (SceneLoader.Instance != null && SceneLoader.Instance.IsTransitioning)) return;
        if (!Application.CanStreamedLevelBeLoaded(CraftingSceneSession.SceneName))
        {
            Debug.LogError("Adicione Assets/Scenes/Crafting.unity às cenas habilitadas no Build Settings.", this);
            return;
        }

        foreach (InventoryUI inventoryMenu in FindObjectsByType<InventoryUI>())
            inventoryMenu.CloseInventory();
        AdultStatusManager.HideAutomaticDialogue();
        activeNpc = this;
        IsMenuOpen = true;
        if (InteractionUI.Instance != null) InteractionUI.Instance.HidePrompt();
        craftingSession = new GameObject("CraftingSession").AddComponent<CraftingSceneSession>();
        craftingSession.Begin(this, playerMovement, BindSceneInterface, FinishCloseMenu);
    }

    private bool BindSceneInterface(GameObject sceneInterface)
    {
        if (this == null || activeNpc != this) return false;
        if (!BuildInterface(sceneInterface)) return false;
        ShowHome();
        return true;
    }

    private void CloseMenu()
    {
        if (activeNpc != this) return;
        if (craftingSession != null) craftingSession.RequestClose();
        else FinishCloseMenu();
    }

    private void FinishCloseMenu()
    {
        if (activeNpc != this) return;
        IsMenuOpen = false;
        activeNpc = null;
        craftingSession = null;
        canvasObject = null;
        recipeButtons.Clear();
    }

    private bool BuildInterface(GameObject sceneInterface)
    {
        canvasObject = sceneInterface;
        if (canvasObject == null) return false;

        CraftingNpcUIReferences ui = canvasObject.GetComponent<CraftingNpcUIReferences>();
        if (ui == null)
        {
            Debug.LogError("Adicione e preencha CraftingNpcUIReferences no prefab UI/CraftingNpcUI.", this);
            Destroy(canvasObject);
            canvasObject = null;
            return false;
        }

        homePanel = ui.homePanel;
        recipesPanel = ui.recipesPanel;
        recipeDetailsPanel = ui.recipeDetailsPanel;
        messageText = ui.messageText;
        recipeDetailsText = ui.detailText;
        recipeCraftButton = ui.confirmButton;
        recipesBackButton = ui.recipeBackButton;
        detailsBackButton = ui.detailBackButton;
        detailScroll = ui.detailScroll;
        conversationText = ui.conversationText;
        if (conversationText == null)
            conversationText = canvasObject.transform.Find("ConversationStrip/DialogueText")?.GetComponent<TextMeshProUGUI>();
        if (conversationText == null)
            conversationText = CreateConversationStrip(canvasObject.transform);
        ConfigureFittingText(messageText, 18f, 30f, TextWrappingModes.Normal);
        if (recipeDetailsText != null)
        {
            recipeDetailsText.enableAutoSizing = false;
            recipeDetailsText.textWrappingMode = TextWrappingModes.Normal;
            recipeDetailsText.overflowMode = TextOverflowModes.Overflow;
        }
        ConfigureFittingText(conversationText, 20f, 60f, TextWrappingModes.Normal);
        craftButton = ui.craftButton;
        shareFoodButton = ui.shareFoodButton;
        talkButton = ui.talkButton;
        questionsButton = ui.questionsButton;
        exitButton = ui.exitButton;

        if (homePanel == null || recipesPanel == null || recipeDetailsPanel == null ||
            messageText == null || recipeDetailsText == null || recipeCraftButton == null ||
            ui.craftButton == null || ui.shareFoodButton == null || ui.talkButton == null ||
            ui.questionsButton == null || ui.exitButton == null || ui.recipeBackButton == null ||
            ui.detailBackButton == null || ui.recipeContent == null || ui.recipeButtonTemplate == null ||
            ui.recipeScroll == null || detailScroll == null)
        {
            Debug.LogError("Preencha todas as referências de painel, botão e rolagem no componente CraftingNpcUIReferences do prefab.", this);
            Destroy(canvasObject);
            canvasObject = null;
            return false;
        }

        ui.craftButton.onClick.AddListener(ShowRecipes);
        ui.shareFoodButton.onClick.AddListener(ShowFoodMenu);
        ui.talkButton.onClick.AddListener(TalkToAdult);
        ui.questionsButton.onClick.AddListener(ShowQuestions);
        ui.exitButton.onClick.AddListener(CloseMenu);
        ui.recipeBackButton.onClick.AddListener(ShowHome);
        ui.detailBackButton.onClick.AddListener(ReturnFromDetails);
        recipeCraftButton.onClick.AddListener(ConfirmDetails);

        if (!BuildRecipeList(ui.recipeContent, ui.recipeButtonTemplate, ui.recipeScroll))
        {
            Debug.LogError("O prefab CraftingNpcUI precisa ter RecipeButton_0 como modelo de receita.", this);
            Destroy(canvasObject);
            canvasObject = null;
            return false;
        }
        for (int i = 0; i < recipeButtons.Count; i++)
        {
            int recipeIndex = i;
            recipeButtons[i].onClick.AddListener(() => OnListButtonSelected(recipeIndex));
        }

        return true;
    }

    private void ShowHome()
    {
        detailMode = DetailMode.Recipe;
        SetVisiblePanel(homePanel);
        // Keep the live button actions while matching the dialogue choices from the UI reference.
        SetButtonLabel(questionsButton, "Informações");
        SetButtonLabel(talkButton, "Conversar");
        SetButtonLabel(exitButton, "Até logo!");
        SetButtonLabel(craftButton, "Craft");
        SetButtonLabel(shareFoodButton, "Dividir a comida");
        messageText.text = string.Empty;
        conversationText.text = "Precisando de algo garoto?";
    }

    private void ShowRecipes()
    {
        activeListMode = ListMode.Recipes;
        SetVisiblePanel(recipesPanel);
        messageText.text = "Escolha uma receita";
        conversationText.text = "Vamos ver o que conseguimos fabricar.";
        for (int i = 0; i < recipeButtons.Count; i++)
        {
            recipeButtons[i].gameObject.SetActive(i < activeRecipes.Count);
            if (i >= activeRecipes.Count)
                continue;

            Recipe recipe = activeRecipes[i];
            bool available = playerInventory != null && playerInventory.HasItems(recipe.Ingredients);
            SetButtonLabel(recipeButtons[i], available
                ? DescribeRecipe(recipe)
                : DescribeRecipe(recipe) + " (materiais insuficientes)");
            recipeButtons[i].interactable = true;
        }
    }

    private void ShowRecipe(Recipe recipe)
    {
        detailMode = DetailMode.Recipe;
        selectedRecipe = recipe;
        SetVisiblePanel(recipeDetailsPanel);
        messageText.text = DescribeRecipe(recipe);
        conversationText.text = "Confira os materiais antes de confirmar.";
        recipeDetailsText.text = BuildIngredientList(recipe);
        ResetDetailsScroll();

        bool available = playerInventory != null && playerInventory.HasItems(recipe.Ingredients);
        recipeCraftButton.interactable = available;
        recipeCraftButton.gameObject.SetActive(true);
        SetButtonLabel(recipeCraftButton, available ? "Criar" : "Materiais insuficientes");
        SetButtonLabel(detailsBackButton, "Voltar receitas");
    }

    private void SetVisiblePanel(GameObject visiblePanel)
    {
        homePanel.SetActive(visiblePanel == homePanel);
        recipesPanel.SetActive(visiblePanel == recipesPanel);
        recipeDetailsPanel.SetActive(visiblePanel == recipeDetailsPanel);
    }

    private void CraftSelectedRecipe()
    {
        if (recipeDetailsPanel == null || !recipeDetailsPanel.activeSelf || selectedRecipe == null)
            return;

        Craft(selectedRecipe);
    }

    private static void SetButtonLabel(Button button, string label)
    {
        if (button == null)
            return;
        TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (text != null)
            text.text = label;
    }

    private void OnListButtonSelected(int index)
    {
        if (index < 0 || index >= recipeButtons.Count || !recipeButtons[index].interactable)
            return;

        switch (activeListMode)
        {
            case ListMode.Recipes:
                if (index < activeRecipes.Count)
                    ShowRecipe(activeRecipes[index]);
                break;
            case ListMode.Food:
                if (index < FoodOfferings.Length)
                    ShowFoodDetails(FoodOfferings[index].Item);
                break;
            case ListMode.Questions:
                if (index < QuestionTopics.Length && AdultStatusManager.IsTopicUnlocked(QuestionTopics[index]))
                    ShowTopicDetails(QuestionTopics[index]);
                break;
        }
    }

    private void ShowFoodMenu()
    {
        activeListMode = ListMode.Food;
        SetVisiblePanel(recipesPanel);
        messageText.text = "Escolha um alimento para oferecer ao Adulto";
        conversationText.text = "Se tiver comida, posso recuperar um pouco das forças.";
        for (int i = 0; i < recipeButtons.Count; i++)
        {
            bool hasFood = i < FoodOfferings.Length;
            recipeButtons[i].gameObject.SetActive(hasFood);
            if (!hasFood)
                continue;

            FoodOffering food = FoodOfferings[i];
            int count = playerInventory != null ? playerInventory.GetTotalItemCount(food.Item) : 0;
            // Sempre clicavel: sem o alimento, o clique mostra quais itens sao necessarios para faze-lo
            recipeButtons[i].interactable = true;
            SetButtonLabel(recipeButtons[i], food.Name + "  x" + count);
        }
        SetButtonLabel(recipesBackButton, "Voltar");
    }

    private void ShowFoodDetails(ItemType food)
    {
        detailMode = DetailMode.Food;
        selectedFood = food;
        FoodOffering offering = GetFoodOffering(food);
        int count = playerInventory != null ? playerInventory.GetTotalItemCount(food) : 0;
        bool adultCanEat = AdultStatusManager.CurrentHunger < AdultStatusManager.MaxHunger;

        SetVisiblePanel(recipeDetailsPanel);
        if (count > 0)
        {
            messageText.text = "Confirme a entrega para remover o alimento do inventário.";
            conversationText.text = adultCanEat
                ? "Obrigado. Isso vai me ajudar a recuperar as forças."
                : "Estou sem fome agora; guarde esse alimento para depois.";
            recipeDetailsText.text = offering.Name + "\n\n" +
                "Quantidade no inventário: " + count + "\n" +
                "Recupera " + Mathf.RoundToInt(foodHungerRecovery) + " pontos de fome do Adulto.\n" +
                "Fome atual: " + Mathf.CeilToInt(AdultStatusManager.CurrentHunger) + "/150";
        }
        else
        {
            // Sem o alimento: mostra o que precisa para fabricá-lo
            Recipe recipe = FindRecipeFor(food);
            messageText.text = "Você ainda não tem este alimento.";
            conversationText.text = "Se me trouxer os ingredientes, a gente prepara na cabana.";
            recipeDetailsText.text = offering.Name + "\n\n" +
                (recipe != null
                    ? BuildIngredientList(recipe) + "\nFabrique em \"Craft\"."
                    : "Este alimento não pode ser fabricado agora.\nProcure por ele durante a exploração.");
        }
        ResetDetailsScroll();

        recipeCraftButton.gameObject.SetActive(true);
        recipeCraftButton.interactable = count > 0 && adultCanEat;
        SetButtonLabel(recipeCraftButton, "Confirmar entrega");
        SetButtonLabel(detailsBackButton, "Voltar alimentos");
    }

    private void ShowQuestions()
    {
        activeListMode = ListMode.Questions;
        SetVisiblePanel(recipesPanel);
        messageText.text = "Escolha um assunto para perguntar";
        conversationText.text = "O que você quer saber?";
        for (int i = 0; i < recipeButtons.Count; i++)
        {
            bool hasTopic = i < QuestionTopics.Length;
            recipeButtons[i].gameObject.SetActive(hasTopic);
            if (!hasTopic)
                continue;

            AdultQuestionTopic topic = QuestionTopics[i];
            bool unlocked = AdultStatusManager.IsTopicUnlocked(topic);
            recipeButtons[i].interactable = unlocked;
            SetButtonLabel(recipeButtons[i], GetTopicName(topic, unlocked));
        }
        SetButtonLabel(recipesBackButton, "Voltar");
    }

    private void ShowTopicDetails(AdultQuestionTopic topic)
    {
        detailMode = DetailMode.Topic;
        selectedTopic = topic;
        SetVisiblePanel(recipeDetailsPanel);
        messageText.text = "O Adulto conta:";
        recipeDetailsText.text = GetTopicDialogue(topic);
        conversationText.text = GetTopicDialogue(topic);
        ResetDetailsScroll();
        recipeCraftButton.gameObject.SetActive(false);
        SetButtonLabel(detailsBackButton, "Voltar assuntos");
    }

    private void TalkToAdult()
    {
        detailMode = DetailMode.Conversation;
        SetVisiblePanel(recipeDetailsPanel);
        string line = AdultStatusManager.GetNextConversationLine();
        PlayerSanity sanity = playerInventory != null
            ? playerInventory.GetComponentInParent<PlayerSanity>()
            : null;
        bool recovered = AdultStatusManager.TryRecoverSanity(sanity, out float amount);

        if (recovered)
            messageText.text = "Sanidade recuperada: +" + Mathf.RoundToInt(amount) + ".";
        else if (sanity == null)
            messageText.text = "Não foi possível encontrar o status de sanidade do garoto.";
        else if (sanity.currentSanity >= sanity.maxSanity)
            messageText.text = "A sanidade já está no máximo. A conversa não consumiu a recuperação do período.";
        else
            messageText.text = "A recuperação deste período já foi usada. " +
                Mathf.CeilToInt(AdultStatusManager.SecondsUntilConversationReset / 60f) + " min para a próxima.";

        recipeDetailsText.text = line;
        conversationText.text = line;
        ResetDetailsScroll();
        recipeCraftButton.gameObject.SetActive(false);
        SetButtonLabel(detailsBackButton, "Continuar");
    }

    private void ReturnFromDetails()
    {
        switch (detailMode)
        {
            case DetailMode.Recipe: ShowRecipes(); break;
            case DetailMode.Food: ShowFoodMenu(); break;
            case DetailMode.Topic: ShowQuestions(); break;
            default: ShowHome(); break;
        }
    }

    private void ResetDetailsScroll()
    {
        if (detailScroll == null)
            return;

        Canvas.ForceUpdateCanvases();
        detailScroll.verticalNormalizedPosition = 1f;
    }

    private static TextMeshProUGUI CreateConversationStrip(Transform canvasRoot)
    {
        GameObject strip = new GameObject("ConversationStrip", typeof(RectTransform), typeof(Image));
        RectTransform stripRect = strip.GetComponent<RectTransform>();
        stripRect.SetParent(canvasRoot, false);
        stripRect.anchorMin = new Vector2(0.04f, 0f);
        stripRect.anchorMax = new Vector2(0.96f, 0f);
        stripRect.pivot = new Vector2(0.5f, 0f);
        stripRect.anchoredPosition = new Vector2(0f, 18f);
        stripRect.sizeDelta = new Vector2(0f, 128f);

        Image background = strip.GetComponent<Image>();
        background.sprite = Resources.Load<Sprite>("UI/Crafting/DialogueBrush");
        background.color = Color.black;
        background.raycastTarget = false;

        CreateDialogueLabel(strip.transform, "RadioMark", "O )))",
            new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
            new Vector2(30f, 0f), new Vector2(120f, 68f), 30f, TextAlignmentOptions.Center);
        CreateDialogueLabel(strip.transform, "AdultName", "ADULTO",
            new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f),
            new Vector2(160f, -14f), new Vector2(460f, 34f), 25f, TextAlignmentOptions.Left);
        return CreateDialogueLabel(strip.transform, "DialogueText", "",
            new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f),
            new Vector2(160f, 0f), new Vector2(-190f, -18f), 23f, TextAlignmentOptions.Left);
    }

    private static TextMeshProUGUI CreateDialogueLabel(Transform parent, string name, string value,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size,
        float fontSize, TextAlignmentOptions alignment)
    {
        GameObject label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rect = label.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        TextMeshProUGUI text = label.GetComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.enableAutoSizing = true;
        text.fontSizeMin = Mathf.Max(16f, fontSize * 0.65f);
        text.fontSizeMax = fontSize;
        text.overflowMode = TextOverflowModes.Overflow;
        return text;
    }

    private static void ConfigureFittingText(TextMeshProUGUI text, float minimumSize, float maximumSize,
        TextWrappingModes wrappingMode)
    {
        if (text == null) return;
        text.enableAutoSizing = true;
        text.fontSizeMin = minimumSize;
        text.fontSizeMax = maximumSize;
        text.textWrappingMode = wrappingMode;
        text.overflowMode = TextOverflowModes.Overflow;
    }

    private void ConfirmDetails()
    {
        if (detailMode == DetailMode.Recipe)
            CraftSelectedRecipe();
        else if (detailMode == DetailMode.Food)
            DeliverSelectedFood();
    }

    private void DeliverSelectedFood()
    {
        if (!IsMenuOpen || activeNpc != this || detailMode != DetailMode.Food || playerInventory == null)
            return;

        if (AdultStatusManager.CurrentHunger >= AdultStatusManager.MaxHunger)
        {
            messageText.text = "O Adulto não está com fome. O alimento continua no inventário.";
            return;
        }

        Dictionary<ItemType, int> offering = new Dictionary<ItemType, int> { { selectedFood, 1 } };
        if (!playerInventory.TryConsumeItems(offering))
        {
            messageText.text = "Esse alimento não está mais no inventário.";
            ShowFoodDetails(selectedFood);
            return;
        }

        float recovered = AdultStatusManager.RestoreHunger(foodHungerRecovery);
        ShowFoodDetails(selectedFood);
        messageText.text = "Alimento entregue. Fome do Adulto +" + Mathf.RoundToInt(recovered) + ".";
    }

    private Recipe FindRecipeFor(ItemType output)
    {
        foreach (Recipe recipe in activeRecipes)
            if (recipe.Output == output) return recipe;
        return null;
    }

    private static FoodOffering GetFoodOffering(ItemType food)
    {
        foreach (FoodOffering offering in FoodOfferings)
            if (offering.Item == food)
                return offering;
        return FoodOfferings[0];
    }

    private static string GetTopicName(AdultQuestionTopic topic, bool unlocked)
    {
        AdultDialogueCatalog catalog = AdultDialogueCatalog.Load();
        string name = catalog != null ? catalog.GetTopicTitle(topic) : topic.ToString();
        return unlocked ? name : name + " (bloqueado)";
    }

    private static string GetTopicDialogue(AdultQuestionTopic topic)
    {
        AdultDialogueCatalog catalog = AdultDialogueCatalog.Load();
        return catalog != null ? catalog.GetTopicDialogue(topic) : string.Empty;
    }

    private void Craft(Recipe recipe)
    {
        if (!IsMenuOpen || activeNpc != this || recipe == null)
            return;

        bool crafted = playerInventory != null &&
            playerInventory.TryCraftItems(recipe.Ingredients, recipe.Output, recipe.OutputCount);
        ShowRecipe(recipe);
        messageText.text = crafted
            ? "Criado: " + GetItemName(recipe.Output) + " x" + recipe.OutputCount
            : "Materiais insuficientes.";
    }

    private string DescribeRecipe(Recipe recipe)
    {
        return recipe.Name + " — " + GetItemName(recipe.Output) + " x" + recipe.OutputCount;
    }

    private string BuildIngredientList(Recipe recipe)
    {
        StringBuilder builder = new StringBuilder("Materiais necessarios:\n\n");
        foreach (KeyValuePair<ItemType, int> ingredient in recipe.Ingredients)
        {
            int owned = playerInventory != null ? playerInventory.GetTotalItemCount(ingredient.Key) : 0;
            builder.Append(GetItemName(ingredient.Key)).Append(": ")
                .Append(owned).Append(" / ").Append(ingredient.Value).Append('\n');
        }
        return builder.ToString();
    }

    private static string GetItemName(ItemType type)
    {
        var def = ItemDatabase.Get(type);
        if (def != null && !string.IsNullOrWhiteSpace(def.displayName)) return def.displayName;
        return ItemNames.TryGetValue(type, out string name) ? name : type.ToString();
    }

    private bool BuildRecipeList(Transform content, Button template, ScrollRect scroll)
    {
        activeRecipes.Clear();
        CraftingRecipeCatalog catalog = Resources.Load<CraftingRecipeCatalog>("CraftingRecipeCatalog");
        if (catalog != null && catalog.Recipes != null && catalog.Recipes.Count > 0)
        {
            foreach (CraftingRecipeData data in catalog.Recipes)
                if (data != null) activeRecipes.Add(new Recipe(data));
        }
        else
            activeRecipes.AddRange(Recipes);

        recipeButtons.Clear();
        if (template == null || content == null || scroll == null) return false;
        template.transform.SetParent(content, false);
        template.gameObject.SetActive(false);
        for (int i = 0; i < activeRecipes.Count; i++)
        {
            Button button = i == 0 ? template : Instantiate(template, content);
            button.name = "RecipeButton_" + i;
            button.gameObject.SetActive(true);
            recipeButtons.Add(button);
            CraftingSceneView sceneView = FindAnyObjectByType<CraftingSceneView>();
            if (sceneView != null)
                sceneView.StyleGeneratedOptions(content);
        }
        return true;
    }
}
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Monta o HUD de gameplay na cena aberta:  Tools > HUD > Criar HUD de Gameplay
///
/// Coloque este arquivo em  Assets/Editor  (crie a pasta se não existir).
/// Os PNGs dos sprites precisam estar em  Assets/UI/HUD
///
/// Todas as medidas abaixo estão em unidades de uma tela de 1920 x 1080 e foram medidas
/// em cima do mockup "Gameplay Layout". O Canvas usa Scale With Screen Size 1920 x 1080
/// (com UICanvasScaleOverride, para o UIScaleNormalizer não trocar a escala), então o HUD
/// mantém a mesma proporção em qualquer resolução.
/// </summary>
public static class GameplayHUDBuilder
{
    const string SpriteFolder = "Assets/UI/HUD";
    const string PrefabPath = SpriteFolder + "/GameplayHUD.prefab";

    // =========================================================
    // MEDIDAS (unidades 1920 x 1080)
    // =========================================================

    // Janela do player, canto superior esquerdo: x, y (a partir do topo), largura, altura
    static readonly float[] Window = { 26.0f, 12.8f, 934.0f, 359.0f };

    // Centro do anel onde fica o retrato, e diâmetro útil dentro do anel
    static readonly Vector2 RingCenter = new Vector2(227.5f, 203.3f);
    const float PortraitSize = 165f;

    class BarRow
    {
        public string key;
        public float y, h, w;
        public float[] xs;
        public float[] icon; // x, y, w, h

        public BarRow(string key, float y, float h, float w, float[] xs, float[] icon)
        {
            this.key = key;
            this.y = y;
            this.h = h;
            this.w = w;
            this.xs = xs;
            this.icon = icon;
        }
    }

    static readonly BarRow[] Rows =
    {
        new BarRow("oxygen", 114.5f, 41.0f, 121.1f, new[] { 355.2f, 478.5f, 600.4f }, new[] { 731.0f, 120.4f, 38.2f, 33.8f }),
        new BarRow("cold",   157.1f, 41.0f, 121.1f, new[] { 355.2f, 478.5f, 600.4f }, new[] { 735.4f, 158.5f, 29.4f, 32.3f }),
        new BarRow("hunger", 199.6f, 36.5f, 107.9f, new[] { 355.2f, 465.3f, 575.4f }, new[] { 695.8f, 199.6f, 22.0f, 32.3f }),
        new BarRow("sanity", 237.8f, 36.5f, 107.9f, new[] { 355.2f, 465.3f, 575.4f }, new[] { 689.9f, 236.3f, 33.8f, 35.2f }),
    };

    // Hotbar, ancorada embaixo no centro: cx = distância do centro da tela,
    // bottom = distância da base da tela até a base do elemento
    static readonly float[] HotbarBg = { 2.2f, 77.8f, 879.3f, 165.9f };       // cx, bottom, w, h

    const int SlotCount = 5;
    const float SlotFirstCx = -308.3f;
    const float SlotPitch = 122.2f;
    const float SlotBottom = 107.2f;
    const float SlotW = 105.7f;
    const float SlotH = 107.2f;

    static readonly float[] BackpackIcon = { 280.4f, 111.6f, 52.8f, 60.2f };  // cx, bottom, w, h
    static readonly float[] RadioIcon = { 346.4f, 111.6f, 38.2f, 85.1f };

    // =========================================================
    // SPRITES
    // =========================================================

    static readonly string[] BarKeys = { "oxygen", "cold", "hunger", "sanity" };

    static readonly string[] OptionalIcons =
    {
        "hud_icon_oxygen", "hud_icon_cold", "hud_icon_hunger", "hud_icon_sanity",
        "hud_icon_backpack", "hud_icon_radio"
    };

    static List<string> RequiredSprites()
    {
        List<string> list = new List<string>();

        list.Add("hud_player_window");
        list.Add("hud_stamina_anel");
        list.Add("hud_dialog_box");
        list.Add("hud_slot_frame");

        for (int i = 1; i <= 3; i++)
        {
            list.Add("hud_tape_empty_" + i);

            foreach (string key in BarKeys)
                list.Add("hud_tape_" + key + "_" + i);
        }

        return list;
    }

    // =========================================================
    // MENU
    // =========================================================

    [MenuItem("Tools/HUD/Criar HUD de Gameplay")]
    public static void Build()
    {
        PrepareTextures();

        Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        List<string> missing = new List<string>();

        foreach (string name in RequiredSprites())
        {
            Sprite sprite = LoadSprite(name);

            if (sprite == null)
                missing.Add(name + ".png");
            else
                sprites[name] = sprite;
        }

        if (missing.Count > 0)
        {
            EditorUtility.DisplayDialog(
                "HUD de Gameplay",
                "Faltam sprites em " + SpriteFolder + ":\n\n" + string.Join("\n", missing),
                "OK"
            );

            return;
        }

        List<string> missingIcons = new List<string>();

        foreach (string name in OptionalIcons)
        {
            Sprite sprite = LoadSprite(name);

            if (sprite == null)
                missingIcons.Add(name + ".png");
            else
                sprites[name] = sprite;
        }

        GameplayHUD existing = UnityEngine.Object.FindFirstObjectByType<GameplayHUD>();

        if (existing != null)
        {
            bool replace = EditorUtility.DisplayDialog(
                "HUD de Gameplay",
                "Já existe um GameplayHUD nesta cena. Substituir pelo novo?",
                "Substituir",
                "Cancelar"
            );

            if (!replace)
                return;

            Undo.DestroyObjectImmediate(existing.gameObject);
        }

        GameObject root = BuildHierarchy(sprites);

        Undo.RegisterCreatedObjectUndo(root, "Criar HUD de Gameplay");

        PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.UserAction);

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;

        string message =
            "HUD criado na cena e salvo como prefab em:\n" + PrefabPath +
            "\n\nPara usar nas outras cenas de gameplay, arraste esse prefab para a Hierarchy delas.";

        if (missingIcons.Count > 0)
        {
            message +=
                "\n\nÍcones não encontrados (ficaram sem imagem):\n" +
                string.Join("\n", missingIcons) +
                "\n\nColoque os PNGs em " + SpriteFolder + " e rode o menu de novo.";
        }

        EditorUtility.DisplayDialog("HUD de Gameplay", message, "OK");

        OfferToDisableOldBars(root);
    }

    // =========================================================
    // HIERARQUIA
    // =========================================================

    static GameObject BuildHierarchy(Dictionary<string, Sprite> sprites)
    {
        GameObject root = new GameObject(
            "GameplayHUD",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(CanvasGroup),
            typeof(UICanvasScaleOverride),
            typeof(GameplayHUD)
        );

        root.layer = LayerMask.NameToLayer("UI");

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // Faz o UIScaleNormalizer respeitar 1920 x 1080 neste canvas
        UICanvasScaleOverride scaleOverride = root.GetComponent<UICanvasScaleOverride>();
        scaleOverride.referenceResolution = new Vector2(1920f, 1080f);
        scaleOverride.match = 0.5f;

        CanvasGroup group = root.GetComponent<CanvasGroup>();
        // Os ícones laterais da hotbar são botões; o restante do HUD continua sem raycast.
        group.interactable = true;
        group.blocksRaycasts = true;

        GameplayHUD hud = root.GetComponent<GameplayHUD>();
        hud.canvasGroup = group;

        // ---------- painel do player ----------

        RectTransform status = NewRect("StatusPanel", root.transform);
        Stretch(status);

        Image window = NewImage("Window", status, sprites["hud_player_window"]);
        PlaceTopLeft(window.rectTransform, Window[0], Window[1], Window[2], Window[3]);

        const float ringSize = 210f;
        Image ring = NewImage("StaminaRing", status, sprites["hud_stamina_anel"]);
        PlaceTopLeft(ring.rectTransform, RingCenter.x - ringSize / 2f, RingCenter.y - ringSize / 2f, ringSize, ringSize);
        ring.type = Image.Type.Filled;
        ring.fillMethod = Image.FillMethod.Radial360;
        ring.fillOrigin = (int)Image.Origin360.Top;
        ring.fillClockwise = true;
        hud.staminaRing = ring;

        hud.portrait = BuildPortrait(status);

        foreach (BarRow row in Rows)
        {
            RectTransform bar = NewRect("Bar_" + row.key, status);
            Stretch(bar);

            Image[] fills = new Image[3];

            for (int i = 0; i < 3; i++)
            {
                Image back = NewImage("Back_" + (i + 1), bar, sprites["hud_tape_empty_" + (i + 1)]);
                PlaceTopLeft(back.rectTransform, row.xs[i], row.y, row.w, row.h);

                Image fill = NewImage("Fill_" + (i + 1), bar, sprites["hud_tape_" + row.key + "_" + (i + 1)]);
                PlaceTopLeft(fill.rectTransform, row.xs[i], row.y, row.w, row.h);

                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillOrigin = (int)Image.OriginHorizontal.Left;
                fill.fillAmount = 1f;

                fills[i] = fill;
            }

            string iconName = "hud_icon_" + row.key;

            if (sprites.ContainsKey(iconName))
            {
                Image icon = NewImage("Icon", bar, sprites[iconName]);
                PlaceTopLeft(icon.rectTransform, row.icon[0], row.icon[1], row.icon[2], row.icon[3]);
            }

            switch (row.key)
            {
                case "oxygen": hud.oxygen.fills = fills; break;
                case "cold": hud.cold.fills = fills; break;
                case "hunger": hud.hunger.fills = fills; break;
                case "sanity": hud.sanity.fills = fills; break;
            }
        }

        // ---------- hotbar ----------

        RectTransform hotbar = NewRect("Hotbar", root.transform);
        Stretch(hotbar);

        Image bg = NewImage("Background", hotbar, sprites["hud_dialog_box"]);
        PlaceBottomCenter(bg.rectTransform, HotbarBg[0], HotbarBg[1], HotbarBg[2], HotbarBg[3]);

        hud.slotFrames = new Image[SlotCount];
        hud.slotIcons = new Image[SlotCount];

        for (int i = 0; i < SlotCount; i++)
        {
            Image frame = NewImage("Slot_" + (i + 1), hotbar, sprites["hud_slot_frame"]);
            PlaceBottomCenter(frame.rectTransform, SlotFirstCx + SlotPitch * i, SlotBottom, SlotW, SlotH);

            // Ícone do item dentro do slot (começa desligado)
            Image item = NewImage("Item", frame.rectTransform, null);
            Stretch(item.rectTransform);
            item.rectTransform.offsetMin = new Vector2(16f, 16f);
            item.rectTransform.offsetMax = new Vector2(-16f, -16f);
            item.preserveAspect = true;
            item.enabled = false;

            // ============================================================
            // Contagem de itens (canto inferior direito do slot)
            // ============================================================
            RectTransform countRect = NewRect("Count", frame.rectTransform);
            countRect.anchorMin = new Vector2(1f, 0f);
            countRect.anchorMax = new Vector2(1f, 0f);
            countRect.pivot = new Vector2(1f, 0f);
            countRect.anchoredPosition = new Vector2(-8f, 6f);
            countRect.sizeDelta = new Vector2(40f, 30f);

            TMPro.TextMeshProUGUI countText = countRect.gameObject.AddComponent<TMPro.TextMeshProUGUI>();
            countText.text = "";
            countText.alignment = TMPro.TextAlignmentOptions.BottomRight;
            countText.fontSize = 24f;
            countText.color = Color.white;
            countText.raycastTarget = false;
            countText.enabled = false;

            hud.slotFrames[i] = frame;
            hud.slotIcons[i] = item;
        }

        if (sprites.ContainsKey("hud_icon_backpack"))
        {
            Image backpack = NewImage("BackpackIcon", hotbar, sprites["hud_icon_backpack"]);
            PlaceBottomCenter(backpack.rectTransform, BackpackIcon[0], BackpackIcon[1], BackpackIcon[2], BackpackIcon[3]);
            backpack.raycastTarget = true;
            Button backpackButton = backpack.gameObject.AddComponent<Button>();
            backpackButton.targetGraphic = backpack;
            backpackButton.transition = Selectable.Transition.None;
            backpackButton.onClick.AddListener(hud.OpenInventoryFromIcon);
        }

        if (sprites.ContainsKey("hud_icon_radio"))
        {
            Image radio = NewImage("RadioIcon", hotbar, sprites["hud_icon_radio"]);
            PlaceBottomCenter(radio.rectTransform, RadioIcon[0], RadioIcon[1], RadioIcon[2], RadioIcon[3]);
            radio.raycastTarget = true;
            Button radioButton = radio.gameObject.AddComponent<Button>();
            radioButton.targetGraphic = radio;
            radioButton.transition = Selectable.Transition.None;
            radioButton.onClick.AddListener(hud.OpenCommunicatorFromIcon);
        }

        return root;
    }

    // Retrato: uma Image desligada dentro de uma máscara circular, centrada no anel
    static Image BuildPortrait(RectTransform parent)
    {
        Sprite knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        float x = RingCenter.x - PortraitSize / 2f;
        float y = RingCenter.y - PortraitSize / 2f;

        RectTransform holder = NewRect("PortraitMask", parent);
        PlaceTopLeft(holder, x, y, PortraitSize, PortraitSize);

        if (knob != null)
        {
            Image maskImage = holder.gameObject.AddComponent<Image>();
            maskImage.sprite = knob;
            maskImage.raycastTarget = false;

            Mask mask = holder.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;
        }

        Image portrait = NewImage("Portrait", holder, null);
        Stretch(portrait.rectTransform);
        portrait.preserveAspect = true;
        portrait.enabled = false;

        return portrait;
    }

    // =========================================================
    // AJUDANTES
    // =========================================================

    static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);

        return go.GetComponent<RectTransform>();
    }

    static Image NewImage(string name, Transform parent, Sprite sprite)
    {
        RectTransform rect = NewRect(name, parent);

        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        image.preserveAspect = false;

        return image;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    // x, y medidos a partir do canto superior esquerdo
    static void PlaceTopLeft(RectTransform rect, float x, float y, float w, float h)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
    }

    // cx a partir do centro da tela, bottom a partir da base da tela
    static void PlaceBottomCenter(RectTransform rect, float cx, float bottom, float w, float h)
    {
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(cx, bottom);
        rect.sizeDelta = new Vector2(w, h);
    }

    // =========================================================
    // TEXTURAS
    // =========================================================

    static Sprite LoadSprite(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "/" + name + ".png");
    }

    // Garante que todo PNG da pasta seja importado como Sprite
    static void PrepareTextures()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteFolder });

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;

            if (importer == null)
                continue;

            bool changed = false;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }

            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }

            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }

            if (changed)
                importer.SaveAndReimport();
        }
    }

    // =========================================================
    // HUD ANTIGO
    // =========================================================

    static void OfferToDisableOldBars(GameObject newHud)
    {
        List<MonoBehaviour> oldBars = new List<MonoBehaviour>();

        oldBars.AddRange(UnityEngine.Object.FindObjectsByType<HealthBarUI>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        oldBars.AddRange(UnityEngine.Object.FindObjectsByType<OxygenBarUI>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        oldBars.AddRange(UnityEngine.Object.FindObjectsByType<WarmthBarUI>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        oldBars.AddRange(UnityEngine.Object.FindObjectsByType<HungerBarUI>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        oldBars.AddRange(UnityEngine.Object.FindObjectsByType<SanityBarUI>(FindObjectsInactive.Include, FindObjectsSortMode.None));

        List<GameObject> targets = new List<GameObject>();

        foreach (MonoBehaviour bar in oldBars)
        {
            Slider slider = bar.GetComponentInChildren<Slider>(true);

            GameObject target = slider != null ? slider.gameObject : bar.gameObject;

            // Nunca desliga um Canvas inteiro (ele pode conter inventário, avisos etc.)
            if (target.GetComponent<Canvas>() != null)
                continue;

            if (target.transform.IsChildOf(newHud.transform))
                continue;

            if (!target.activeSelf)
                continue;

            if (!targets.Contains(target))
                targets.Add(target);
        }

        if (targets.Count == 0)
            return;

        List<string> names = new List<string>();

        foreach (GameObject target in targets)
            names.Add("• " + target.name);

        bool disable = EditorUtility.DisplayDialog(
            "HUD antigo",
            "Encontrei as barras do HUD antigo nesta cena:\n\n" +
            string.Join("\n", names) +
            "\n\nDesativar essas barras para não ficarem em cima do HUD novo?\n(Dá para desfazer com Ctrl+Z.)",
            "Desativar",
            "Manter"
        );

        if (!disable)
            return;

        foreach (GameObject target in targets)
        {
            Undo.RecordObject(target, "Desativar HUD antigo");
            target.SetActive(false);
            EditorUtility.SetDirty(target);
        }

        EditorSceneManager.MarkSceneDirty(newHud.scene);
    }
}
#endif
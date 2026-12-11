#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Cria o prefab do menu de CONFIGURACOES do pause (janelas pretas pinceladas + elementos do menu principal):
///   Tools > HUD > Criar Prefab de Configuracoes do Pause
///
/// Coloque em  Assets/Editor.  PNGs em  Assets/UI/HUD:
///   hud_inventory_window, hud_selection_bar_white, hud_measure_bar, hud_indicator, hud_slot_frame, hud_slot_x
///
/// Resultado: Assets/UI/Prefabs/PauseSettings.prefab  (raiz DESLIGADA)
///   Arraste para dentro do PauseMenu (mesmo nivel do MenuPanel / SavePanel) e zere Left/Right/Top/Bottom/Pos Z.
///
/// Usa os MESMOS scripts e chaves do menu principal (OptionGroup, VolumeSlider, BrightnessBoxes,
/// KeyRebindButton, KeyBindingsResetButton, SettingsApplier, ShowContentOnSelect, MenuPanel, BrushButton),
/// entao o que o jogador mudar aqui vale nos dois lugares.
///
/// Hierarquia (medidas em unidades de 1280 x 720):
///   PauseSettings (PauseSettingsMenu + MenuPanel + SettingsApplier)
///     LeftPanel   Title, Tab_Audio, Tab_Graficos, Tab_Controles, Tab_Voltar, Hint
///     RightPanel  Title, Content > AudioContent / GraphicsContent / ControlsContent
/// </summary>
public static class PauseSettingsBuilder
{
    const string SpriteFolder = "Assets/UI/HUD";
    const string PrefabFolder = "Assets/UI/Prefabs";
    const string PrefabPath = PrefabFolder + "/PauseSettings.prefab";

    // Fonte do jogo (asset TMP SDF), ex: "Assets/Fonts/Oswald SDF.asset". Vazio = padrao do TMP.
    const string FontAssetPath = "";

    static readonly Color Grey = new Color(0.65f, 0.65f, 0.65f, 1f);
    static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
    static TMP_FontAsset font;
    static Sprite barWhite, track, knob, boxEmpty, boxChecked;

    [MenuItem("Tools/HUD/Criar Prefab de Configuracoes do Pause")]
    public static void Build()
    {
        Sprite window = LoadSprite("hud_inventory_window");
        barWhite = LoadSprite("hud_selection_bar_white");
        track = LoadSprite("hud_measure_bar");
        knob = LoadSprite("hud_indicator");
        boxEmpty = LoadSprite("hud_slot_frame");
        boxChecked = FindProjectSprite("check", "marc", "xbox", "slot_x");
        if (boxChecked == null) boxChecked = LoadSprite("hud_slot_x");
        Sprite e = FindProjectSprite("empty", "vazi", "unchecked");
        if (e != null) boxEmpty = e;

        if (window == null || barWhite == null || track == null || knob == null)
        {
            EditorUtility.DisplayDialog("Configuracoes do Pause", "Faltam PNGs em " + SpriteFolder + " (hud_inventory_window, hud_selection_bar_white, hud_measure_bar, hud_indicator, hud_slot_frame, hud_slot_x).", "OK");
            return;
        }
        font = string.IsNullOrEmpty(FontAssetPath) ? null : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);

        AudioMixer_Find(out UnityEngine.Audio.AudioMixer mixer);

        // ---------- raiz ----------
        GameObject root = NewRect("PauseSettings", null);
        Stretch(root.GetComponent<RectTransform>());
        PauseSettingsMenu menu = root.AddComponent<PauseSettingsMenu>();
        SettingsApplier applier = root.AddComponent<SettingsApplier>();

        // ---------- painel esquerdo ----------
        GameObject left = NewRect("LeftPanel", root.transform);
        Place(left.GetComponent<RectTransform>(), Mid, Mid, Mid, new Vector2(-367, 0), new Vector2(427, 560));
        Image lw = left.AddComponent<Image>(); lw.sprite = window; lw.raycastTarget = false;

        NewText("Title", left.transform, "CONFIGURAÇÕES", 41, Color.white, FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(0, 200), new Vector2(420, 60));
        Button tabAudio = MakeTab("Tab_Audio", left.transform, "ÁUDIO", new Vector2(0, 100));
        Button tabGfx = MakeTab("Tab_Graficos", left.transform, "GRÁFICOS", new Vector2(0, 39));
        Button tabCtl = MakeTab("Tab_Controles", left.transform, "CONTROLES", new Vector2(0, -23));
        Button tabBack = MakeTab("Tab_Voltar", left.transform, "VOLTAR", new Vector2(0, -104));
        NewText("Hint", left.transform, "ESC  voltar", 14, Grey, FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(0, -230), new Vector2(300, 24));

        // ---------- painel direito ----------
        GameObject right = NewRect("RightPanel", root.transform);
        Place(right.GetComponent<RectTransform>(), Mid, Mid, Mid, new Vector2(193, 0), new Vector2(667, 573));
        Image rw = right.AddComponent<Image>(); rw.sprite = window; rw.raycastTarget = false;
        TMP_Text rTitle = NewText("Title", right.transform, "ÁUDIO", 41, Color.white, FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(0, 230), new Vector2(500, 60));

        GameObject content = NewRect("Content", right.transform);
        Stretch(content.GetComponent<RectTransform>());

        GameObject audio = NewRect("AudioContent", content.transform); Stretch(audio.GetComponent<RectTransform>());
        GameObject gfx = NewRect("GraphicsContent", content.transform); Stretch(gfx.GetComponent<RectTransform>());
        GameObject ctl = NewRect("ControlsContent", content.transform); Stretch(ctl.GetComponent<RectTransform>());

        // ---- Audio
        MakeVolume("Slider_Geral", audio.transform, "Volume Geral", VolumeChannel.Master, mixer, 127);
        MakeVolume("Slider_Musica", audio.transform, "Música", VolumeChannel.Music, mixer, 27);
        MakeVolume("Slider_Efeitos", audio.transform, "Efeitos Sonoros", VolumeChannel.Sfx, mixer, -73);

        // ---- Graficos
        NewText("Label_Exibicao", gfx.transform, "EXIBIÇÃO", 24, Color.white, FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(0, 152), new Vector2(453, 32), true);
        OptionGroup disp = MakeOptions("Display_Options", gfx.transform, new[] { "Janela", "Tela Cheia" }, 120, SettingsApplier.KeyDisplay, 1);
        NewText("Label_Qualidade", gfx.transform, "QUALIDADE", 24, Color.white, FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(0, 52), new Vector2(453, 32), true);
        OptionGroup qual = MakeOptions("Quality_Options", gfx.transform, new[] { "Baixa", "Média", "Alta" }, 20, SettingsApplier.KeyQuality, 1);
        NewText("Label_Brilho", gfx.transform, "BRILHO", 24, Color.white, FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(0, -55), new Vector2(453, 32), true);
        BrightnessBoxes bright = MakeBrightness("Brightness_Boxes", gfx.transform, -115);

        UnityEventTools.AddPersistentListener<int>(disp.onChanged, new UnityAction<int>(applier.SetDisplayMode));
        UnityEventTools.AddPersistentListener<int>(qual.onChanged, new UnityAction<int>(applier.SetQuality));
        UnityEventTools.AddPersistentListener<int>(bright.onChanged, new UnityAction<int>(applier.SetBrightness));

        // ---- Controles
        GameAction[] colA = { GameAction.MoveForward, GameAction.MoveBack, GameAction.MoveLeft, GameAction.MoveRight, GameAction.Run, GameAction.Jump };
        string[] namesA = { "Andar Frente", "Andar Trás", "Andar Esq.", "Andar Dir.", "Correr", "Pular" };
        GameAction[] colB = { GameAction.Interact, GameAction.Inventory, GameAction.Flashlight, GameAction.HotbarUse, GameAction.MinigameLeft, GameAction.MinigameRight };
        string[] namesB = { "Interagir", "Inventário", "Lanterna", "Usar Item", "Minigame Esq.", "Minigame Dir." };
        for (int i = 0; i < 6; i++)
        {
            MakeKeyRow(ctl.transform, namesA[i], colA[i], -290, 140 - i * 46);
            MakeKeyRow(ctl.transform, namesB[i], colB[i], 10, 140 - i * 46);
        }
        Button reset = MakeTab("Btn_Resetar", ctl.transform, "RESETAR", new Vector2(0, -205));
        reset.gameObject.AddComponent<KeyBindingsResetButton>();
        UnityEventTools.AddVoidPersistentListener(reset.onClick, new UnityAction(reset.GetComponent<KeyBindingsResetButton>().ResetAll));

        // ---------- abas ----------
        WireTab(tabAudio, audio, content.transform);
        WireTab(tabGfx, gfx, content.transform);
        WireTab(tabCtl, ctl, content.transform);
        SetKeepHighlight(tabAudio, audio); SetKeepHighlight(tabGfx, gfx); SetKeepHighlight(tabCtl, ctl);
        UnityEventTools.AddVoidPersistentListener(tabBack.onClick, new UnityAction(menu.Close));

        gfx.SetActive(false); ctl.SetActive(false);

        // titulo da direita acompanha a aba (ShowContentOnSelect so troca o conteudo)
        TabTitle tt = right.AddComponent<TabTitle>();
        tt.title = rTitle; tt.audio = audio; tt.graphics = gfx; tt.controls = ctl;

        MenuPanel mp = root.AddComponent<MenuPanel>();
        SerializedObject mso = new SerializedObject(mp);
        mso.FindProperty("firstSelected").objectReferenceValue = tabAudio;
        mso.ApplyModifiedPropertiesWithoutUndo();

        root.SetActive(false);
        EnsureFolder(PrefabFolder);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Configuracoes do Pause",
            "Prefab criado em " + PrefabPath + ".\n\n1) Arraste para dentro do PauseMenu (zere Left/Right/Top/Bottom/Pos Z).\n2) Btn_Configuracoes > OnClick > PauseSettings > PauseSettingsMenu > Open().\n3) No PauseManager.Update: if (PauseSettingsMenu.EscapeConsumedThisFrame) return;\n4) Se as caixas de brilho ficarem sem X, arraste seus sprites vazio/marcado no BrightnessBoxes (Brightness_Boxes).", "OK");
    }

    // ===================== construcao =====================

    static void MakeVolume(string name, Transform parent, string title, VolumeChannel channel, UnityEngine.Audio.AudioMixer mixer, float y)
    {
        GameObject go = NewRect(name, parent);
        Place(go.GetComponent<RectTransform>(), Mid, Mid, Mid, new Vector2(0, y), new Vector2(453, 30));

        GameObject bg = NewRect("Background", go.transform);
        RectTransform brt = bg.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0, 0.5f); brt.anchorMax = new Vector2(1, 0.5f);
        brt.pivot = Mid; brt.offsetMin = new Vector2(0, -6); brt.offsetMax = new Vector2(0, 6);
        Image bgi = bg.AddComponent<Image>(); bgi.sprite = track; bgi.raycastTarget = true;

        GameObject area = NewRect("Handle Slide Area", go.transform);
        RectTransform art = area.GetComponent<RectTransform>();
        Stretch(art); art.offsetMin = new Vector2(15, 0); art.offsetMax = new Vector2(-15, 0);
        GameObject handle = NewRect("Handle", area.transform);
        RectTransform hrt = handle.GetComponent<RectTransform>();
        hrt.anchorMin = new Vector2(0, 0.5f); hrt.anchorMax = new Vector2(0, 0.5f); hrt.pivot = Mid;
        hrt.sizeDelta = new Vector2(30, 30);
        Image hi = handle.AddComponent<Image>(); hi.sprite = knob; hi.raycastTarget = true;

        Slider s = go.AddComponent<Slider>();
        s.targetGraphic = hi; s.handleRect = hrt; s.fillRect = null;
        s.direction = Slider.Direction.LeftToRight; s.minValue = 0; s.maxValue = 1; s.value = 0.5f;
        s.transition = Selectable.Transition.None;

        TMP_Text label = NewText("Label", go.transform, title + " (50%)", 24, Color.white, FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(0, 30), new Vector2(453, 32), true);

        VolumeSlider vs = go.AddComponent<VolumeSlider>();
        SerializedObject so = new SerializedObject(vs);
        so.FindProperty("channel").enumValueIndex = (int)channel;
        so.FindProperty("title").stringValue = title;
        so.FindProperty("label").objectReferenceValue = label;
        so.FindProperty("mixer").objectReferenceValue = mixer;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static OptionGroup MakeOptions(string name, Transform parent, string[] items, float y, string prefsKey, int defaultIndex)
    {
        GameObject go = NewRect(name, parent);
        Place(go.GetComponent<RectTransform>(), Mid, Mid, Mid, new Vector2(0, y), new Vector2(453, 38));
        HorizontalLayoutGroup h = go.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 12; h.childControlWidth = true; h.childControlHeight = true;
        h.childForceExpandWidth = true; h.childForceExpandHeight = true;

        foreach (string t in items)
        {
            GameObject opt = NewRect("Opt_" + t, go.transform);
            Image hit = opt.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0); hit.raycastTarget = true;
            Button b = opt.AddComponent<Button>(); b.targetGraphic = hit; b.transition = Selectable.Transition.None;
            GameObject br = NewRect("Brush", opt.transform); Stretch(br.GetComponent<RectTransform>());
            Image bi = br.AddComponent<Image>(); bi.sprite = barWhite; bi.raycastTarget = false; bi.enabled = false;
            TMP_Text l = NewText("Label", opt.transform, t, 23, Color.white, FontStyles.Normal, TextAlignmentOptions.Center);
            Stretch(l.rectTransform);
        }

        OptionGroup og = go.AddComponent<OptionGroup>();
        SerializedObject so = new SerializedObject(og);
        so.FindProperty("defaultIndex").intValue = defaultIndex;
        so.FindProperty("prefsKey").stringValue = prefsKey;
        so.ApplyModifiedPropertiesWithoutUndo();
        return og;
    }

    static BrightnessBoxes MakeBrightness(string name, Transform parent, float y)
    {
        GameObject go = NewRect(name, parent);
        Place(go.GetComponent<RectTransform>(), Mid, Mid, Mid, new Vector2(-95, y), new Vector2(300, 52));
        HorizontalLayoutGroup h = go.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 20; h.childControlWidth = false; h.childControlHeight = false;
        h.childAlignment = TextAnchor.MiddleLeft;
        for (int i = 0; i < 5; i++)
        {
            GameObject b = NewRect("Box_" + (i + 1), go.transform);
            b.GetComponent<RectTransform>().sizeDelta = new Vector2(52, 52);
            Image im = b.AddComponent<Image>(); im.sprite = boxEmpty; im.raycastTarget = true;
            Button bt = b.AddComponent<Button>(); bt.targetGraphic = im; bt.transition = Selectable.Transition.None;
        }
        BrightnessBoxes bb = go.AddComponent<BrightnessBoxes>();
        SerializedObject so = new SerializedObject(bb);
        so.FindProperty("emptySprite").objectReferenceValue = boxEmpty;
        so.FindProperty("checkedSprite").objectReferenceValue = boxChecked;
        so.ApplyModifiedPropertiesWithoutUndo();
        return bb;
    }

    static void MakeKeyRow(Transform parent, string actionName, GameAction action, float x, float y)
    {
        // O botao de rebind e o NOME da acao (com a pincelada); a tecla atual e so um texto ao lado.
        Vector2 L = new Vector2(0, 0.5f);
        GameObject row = NewRect("Row_" + action, parent);
        Place(row.GetComponent<RectTransform>(), Mid, Mid, L, new Vector2(x, y), new Vector2(285, 38));

        // texto da tecla (fica ao lado, nao e clicavel)
        TMP_Text keyText = NewText("KeyText", row.transform, "-", 20, Grey, FontStyles.Normal, TextAlignmentOptions.Center);
        Place(keyText.rectTransform, L, L, L, new Vector2(158, 0), new Vector2(127, 34));

        // botao = nome da acao
        GameObject key = NewRect("Btn_" + action, row.transform);
        Place(key.GetComponent<RectTransform>(), L, L, L, Vector2.zero, new Vector2(150, 34));
        Image hit = key.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0); hit.raycastTarget = true;
        Button b = key.AddComponent<Button>(); b.targetGraphic = hit; b.transition = Selectable.Transition.None;
        GameObject br = NewRect("Brush", key.transform); Stretch(br.GetComponent<RectTransform>());
        Image bi = br.AddComponent<Image>(); bi.sprite = barWhite; bi.raycastTarget = false; bi.enabled = false;
        TMP_Text l = NewText("Label", key.transform, actionName, 21, Color.white, FontStyles.Normal, TextAlignmentOptions.Center);
        Stretch(l.rectTransform);

        BrushButton bb = key.AddComponent<BrushButton>();
        SerializedObject sb = new SerializedObject(bb);
        sb.FindProperty("brush").objectReferenceValue = bi;
        sb.FindProperty("label").objectReferenceValue = l;
        sb.ApplyModifiedPropertiesWithoutUndo();

        KeyRebindButton kr = key.AddComponent<KeyRebindButton>();
        SerializedObject sk = new SerializedObject(kr);
        sk.FindProperty("action").enumValueIndex = (int)action;
        sk.FindProperty("label").objectReferenceValue = keyText;   // mostra a tecla atual (e "..." ao remapear)
        sk.ApplyModifiedPropertiesWithoutUndo();
    }

    static Button MakeTab(string name, Transform parent, string text, Vector2 pos)
    {
        GameObject go = NewRect(name, parent);
        Place(go.GetComponent<RectTransform>(), Mid, Mid, Mid, pos, new Vector2(280, 41));
        Image hit = go.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0); hit.raycastTarget = true;
        Button btn = go.AddComponent<Button>(); btn.targetGraphic = hit; btn.transition = Selectable.Transition.None;
        GameObject brushGo = NewRect("Brush", go.transform); Stretch(brushGo.GetComponent<RectTransform>());
        Image brush = brushGo.AddComponent<Image>(); brush.sprite = barWhite; brush.raycastTarget = false; brush.enabled = false;
        TMP_Text label = NewText("Label", go.transform, text, 28, Color.white, FontStyles.Normal, TextAlignmentOptions.Center);
        Stretch(label.rectTransform);
        BrushButton bb = go.AddComponent<BrushButton>();
        SerializedObject so = new SerializedObject(bb);
        so.FindProperty("brush").objectReferenceValue = brush;
        so.FindProperty("label").objectReferenceValue = label;
        so.ApplyModifiedPropertiesWithoutUndo();
        return btn;
    }

    static void WireTab(Button tab, GameObject content, Transform contentRoot)
    {
        ShowContentOnSelect sc = tab.gameObject.AddComponent<ShowContentOnSelect>();
        SerializedObject so = new SerializedObject(sc);
        so.FindProperty("content").objectReferenceValue = content;
        so.FindProperty("contentRoot").objectReferenceValue = contentRoot;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetKeepHighlight(Button tab, GameObject content)
    {
        SerializedObject so = new SerializedObject(tab.GetComponent<BrushButton>());
        so.FindProperty("keepHighlightWhileInside").objectReferenceValue = content;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ===================== helpers =====================

    static void AudioMixer_Find(out UnityEngine.Audio.AudioMixer mixer)
    {
        mixer = null;
        string[] guids = AssetDatabase.FindAssets("t:AudioMixer");
        if (guids.Length > 0) mixer = AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>(AssetDatabase.GUIDToAssetPath(guids[0]));
    }

    static Sprite FindProjectSprite(params string[] hints)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Sprite"))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (p.StartsWith("Assets/UI/HUD")) continue;
            string n = Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
            foreach (string h in hints)
                if (n.Contains(h)) return AssetDatabase.LoadAssetAtPath<Sprite>(p);
        }
        return null;
    }

    static GameObject NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        if (parent != null) go.transform.SetParent(parent, false);
        return go;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    static TMP_Text NewText(string name, Transform parent, string text, float size, Color color, FontStyles style, TextAlignmentOptions align)
    {
        GameObject go = NewRect(name, parent);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text; t.fontSize = size; t.color = color; t.fontStyle = style; t.alignment = align;
        t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    // left = true: alinha o texto na esquerda de uma area de 453 de largura centralizada (x0 = -227)
    static TMP_Text NewText(string name, Transform parent, string text, float size, Color color, FontStyles style, TextAlignmentOptions align, Vector2 pos, Vector2 sz, bool left = false)
    {
        TMP_Text t = NewText(name, parent, text, size, color, style, align);
        RectTransform rt = t.rectTransform;
        rt.anchorMin = Mid; rt.anchorMax = Mid; rt.sizeDelta = sz;

        if (left)
        {
            // pivot na borda esquerda + posição compensada: o texto começa na esquerda da área
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(pos.x - sz.x / 2f, pos.y);
        }
        else
        {
            rt.pivot = Mid;
            rt.anchoredPosition = pos;
        }
        return t;
    }

    static Sprite LoadSprite(string file)
    {
        string path = SpriteFolder + "/" + file + ".png";
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s != null) return s;
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
#endif
#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Cria o painel "Carregar Jogo" DIRETO NA CENA do menu principal (sem prefab), copiando o visual do SettingsPanel.
///   Tools > Menu > Criar Painel Carregar Jogo     (com a cena MainMenu aberta)
///
/// Coloque em Assets/Editor. Precisa de SaveSlotsPanel.cs e SaveThumbnail.cs no projeto.
///
/// O que faz:
///   - Duplica o SettingsPanel como "LoadPanel" (fica DESLIGADO).
///   - Titulo "Carregar Jogo"; as 3 primeiras abas viram Salvamento 1/2/3; Btn_Voltar fecha o painel.
///   - Apaga o conteudo das configuracoes (Content, slider antigo, etc).
///   - Cria a moldura branca na direita (usa o mesmo sprite do MainMenuPanel) com a foto (RawImage),
///     o local e o tempo de jogo.
///   - Liga tudo: SaveSlotsPanel, MenuPanel, MainMenu.loadPanel e o OnClick do Btn_CarregarJogo.
/// Pode rodar de novo: ele apaga o LoadPanel anterior e refaz.
/// </summary>
public static class LoadPanelBuilder
{
    [MenuItem("Tools/Menu/Criar Painel Carregar Jogo")]
    public static void Build()
    {
        MainMenu mainMenu = Object.FindFirstObjectByType<MainMenu>(FindObjectsInactive.Include);
        GameObject settings = FindInScene("SettingsPanel");
        if (mainMenu == null || settings == null)
        {
            EditorUtility.DisplayDialog("Carregar Jogo", "Abra a cena MainMenu (preciso do script MainMenu e do SettingsPanel).", "OK");
            return;
        }

        // refaz do zero se ja existir
        GameObject old = FindInScene("LoadPanel");
        if (old != null) Undo.DestroyObjectImmediate(old);

        // ---------- duplica o SettingsPanel ----------
        GameObject load = Object.Instantiate(settings, settings.transform.parent);
        load.name = "LoadPanel";
        Undo.RegisterCreatedObjectUndo(load, "Criar LoadPanel");
        load.SetActive(true);                                  // ativo enquanto monta
        load.transform.SetSiblingIndex(settings.transform.GetSiblingIndex() + 1);

        // tamanho do painel (o LoadPanel ocupa o Canvas inteiro, como o SettingsPanel)
        RectTransform lr = load.GetComponent<RectTransform>();
        LayoutRebuilder.ForceRebuildLayoutImmediate(lr);
        Vector2 panelSize = lr.rect.size;
        if (panelSize.x < 100 || panelSize.y < 100) panelSize = new Vector2(1920, 1080);

        // moldura na DIREITA: centro em 70% da largura / 67% da altura, 47% x 56% do painel
        Vector2 frameSize = new Vector2(panelSize.x * 0.47f, panelSize.y * 0.56f);
        Vector2 framePos = new Vector2(panelSize.x * 0.70f, -panelSize.y * 0.67f);

        // ---------- limpa o conteudo das configuracoes ----------
        foreach (string n in new[] { "Content", "MusicVolumeSlider", "MusicVolumeLabel" })
        {
            Transform t = Find(load.transform, n);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        // ---------- titulo ----------
        TMP_Text title = null;
        Transform tt = Find(load.transform, "TitleConfg");
        if (tt != null) { title = tt.GetComponent<TMP_Text>(); if (title != null) title.text = "Carregar Jogo"; tt.name = "TitleCarregar"; }

        // ---------- slots (as 3 primeiras abas) + voltar ----------
        string[] tabNames = { "Btn_Audio", "Btn_Graficos", "Btn_Controles" };
        Button[] slots = new Button[3];
        for (int i = 0; i < 3; i++)
        {
            Transform t = Find(load.transform, tabNames[i]);
            if (t == null) { Debug.LogWarning("[LoadPanel] Nao achei " + tabNames[i]); continue; }
            t.name = "Slot_" + (i + 1);

            ShowContentOnSelect sc = t.GetComponent<ShowContentOnSelect>();
            if (sc != null) Object.DestroyImmediate(sc);

            BrushButton bb = t.GetComponent<BrushButton>();
            if (bb != null)
            {
                SerializedObject so = new SerializedObject(bb);
                SerializedProperty keep = so.FindProperty("keepHighlightWhileInside");
                if (keep != null) keep.objectReferenceValue = null;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            Button b = t.GetComponent<Button>();
            ClearClicks(b);
            slots[i] = b;

            TMP_Text label = t.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = "Salvamento " + (i + 1);
        }

        Button back = null;
        Transform bt = Find(load.transform, "Btn_Voltar");
        if (bt != null)
        {
            back = bt.GetComponent<Button>();
            ClearClicks(back);
            UnityEventTools.AddVoidPersistentListener(back.onClick, new UnityAction(mainMenu.CloseLoadGame));
        }

        // ---------- moldura branca + foto + textos ----------
        // Pincelada branca: Assets/UI/HUD/hud_window_white.png (se nao existir, usa o sprite do MainMenuPanel)
        const string FramePath = "Assets/UI/HUD/hud_window_white.png";
        Sprite frameSprite = AssetDatabase.LoadAssetAtPath<Sprite>(FramePath);
        if (frameSprite == null)
        {
            TextureImporter imp = AssetImporter.GetAtPath(FramePath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
                frameSprite = AssetDatabase.LoadAssetAtPath<Sprite>(FramePath);
            }
        }
        bool brushFrame = frameSprite != null;
        if (frameSprite == null)
        {
            Image mainBg = mainMenu.GetComponent<Image>();
            if (mainBg != null) frameSprite = mainBg.sprite;
        }

        GameObject frame = new GameObject("PreviewFrame", typeof(RectTransform));
        frame.transform.SetParent(load.transform, false);
        RectTransform frt = frame.GetComponent<RectTransform>();
        frt.anchorMin = new Vector2(0, 1); frt.anchorMax = new Vector2(0, 1); frt.pivot = new Vector2(0.5f, 0.5f);
        frt.anchoredPosition = framePos; frt.sizeDelta = frameSize;
        Image fi = frame.AddComponent<Image>();
        fi.sprite = frameSprite; fi.type = brushFrame ? Image.Type.Simple : Image.Type.Sliced; fi.color = Color.white; fi.raycastTarget = false;

        float photoW = frameSize.x * 0.62f;
        float photoH = photoW * 9f / 16f;
        float photoY = frameSize.y * 0.13f;

        GameObject photo = new GameObject("Preview", typeof(RectTransform));
        photo.transform.SetParent(frame.transform, false);
        RectTransform prt = photo.GetComponent<RectTransform>();
        prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f); prt.pivot = new Vector2(0.5f, 0.5f);
        prt.sizeDelta = new Vector2(photoW, photoH);
        prt.anchoredPosition = new Vector2(0, photoY);
        RawImage raw = photo.AddComponent<RawImage>();
        raw.color = Color.black; raw.raycastTarget = false;

        float baseSize = title != null ? title.fontSize : 60f;
        TMP_Text loc = MakeText("PreviewLocation", frame.transform, title, baseSize * 0.42f, new Vector2(0, photoY - photoH / 2f - baseSize * 0.45f), photoW, Color.black);
        TMP_Text info = MakeText("PreviewInfo", frame.transform, title, baseSize * 0.28f, new Vector2(0, photoY - photoH / 2f - baseSize * 0.85f), photoW, new Color(0.2f, 0.2f, 0.2f, 1f));

        // ---------- botao Apagar Salvamento (copia do Voltar, dentro da moldura) ----------
        Button del = null;
        if (back != null)
        {
            GameObject dgo = Object.Instantiate(back.gameObject, frame.transform);
            dgo.name = "Btn_Apagar";
            del = dgo.GetComponent<Button>();
            ClearClicks(del);
            RectTransform drt = dgo.GetComponent<RectTransform>();
            drt.anchorMin = drt.anchorMax = new Vector2(0.5f, 0.5f); drt.pivot = new Vector2(0.5f, 0.5f);
            float btnW = photoW * 0.55f;
            drt.sizeDelta = new Vector2(btnW, baseSize * 0.44f);
            // alinhado a ESQUERDA da foto (perto do divisor), abaixo do local e do tempo de jogo
            drt.anchoredPosition = new Vector2(-photoW / 2f + btnW / 2f, photoY - photoH / 2f - baseSize * 1.35f);
            drt.localScale = Vector3.one;

            TMP_Text dl = dgo.GetComponentInChildren<TMP_Text>(true);
            if (dl != null) { dl.text = "Apagar Salvamento"; dl.fontSize = baseSize * 0.36f; }

            // fundo branco da moldura: texto vermelho escuro normal, branco quando selecionado; pincelada preta
            BrushButton dbb = dgo.GetComponent<BrushButton>();
            if (dbb != null)
            {
                SerializedObject dso = new SerializedObject(dbb);
                dso.FindProperty("normalColor").colorValue = new Color(0.55f, 0.10f, 0.10f, 1f);
                dso.FindProperty("selectedColor").colorValue = Color.white;
                dso.ApplyModifiedPropertiesWithoutUndo();
                Transform br = dgo.transform.Find("Brush");
                if (br != null) { Image bi = br.GetComponent<Image>(); if (bi != null) bi.color = Color.black; }
            }
        }

        // ---------- scripts ----------
        SaveSlotsPanel ssp = load.GetComponent<SaveSlotsPanel>();
        if (ssp == null) ssp = load.AddComponent<SaveSlotsPanel>();
        ssp.slotButtons = slots;
        ssp.mainMenu = mainMenu;
        ssp.deleteButton = del;
        ssp.preview = raw; ssp.previewLocation = loc; ssp.previewInfo = info;

        MenuPanel mp = load.GetComponent<MenuPanel>();
        if (mp == null) mp = load.AddComponent<MenuPanel>();
        SerializedObject mso = new SerializedObject(mp);
        SerializedProperty fs = mso.FindProperty("firstSelected");
        if (fs != null && slots[0] != null) fs.objectReferenceValue = slots[0];
        mso.ApplyModifiedPropertiesWithoutUndo();

        // ---------- MainMenu ----------
        Undo.RecordObject(mainMenu, "Ligar LoadPanel");
        mainMenu.loadPanel = load;
        EditorUtility.SetDirty(mainMenu);

        Transform openBtn = Find(mainMenu.transform.root, "Btn_CarregarJogo");
        string openMsg = "";
        if (openBtn != null)
        {
            Button ob = openBtn.GetComponent<Button>();
            if (ob != null && ob.onClick.GetPersistentEventCount() == 0)
            {
                UnityEventTools.AddVoidPersistentListener(ob.onClick, new UnityAction(mainMenu.OpenLoadGame));
                openMsg = "\nBtn_CarregarJogo > OnClick > OpenLoadGame ligado.";
            }
        }

        load.SetActive(false);
        EditorSceneManager.MarkSceneDirty(load.scene);
        Selection.activeGameObject = load;
        EditorUtility.DisplayDialog("Carregar Jogo",
            "LoadPanel criado (desligado) e ligado ao MainMenu." + openMsg +
            "\n\nSe a moldura ficou fora do lugar, mexa no PreviewFrame. Para trocar a arte da moldura, troque o Source Image dele.", "OK");
    }

    static TMP_Text MakeText(string name, Transform parent, TMP_Text like, float size, Vector2 pos, float width, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(width, size * 1.4f); rt.anchoredPosition = pos;
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (like != null) { t.font = like.font; t.fontSharedMaterial = like.fontSharedMaterial; }
        t.fontSize = size; t.color = color; t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap; t.raycastTarget = false; t.text = "";
        return t;
    }

    static void ClearClicks(Button b)
    {
        if (b == null) return;
        for (int i = b.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(b.onClick, i);
    }

    static Transform Find(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    static GameObject FindInScene(string name)
    {
        foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go.name == name && go.scene.IsValid() && !EditorUtility.IsPersistent(go)) return go;
        return null;
    }
}
#endif

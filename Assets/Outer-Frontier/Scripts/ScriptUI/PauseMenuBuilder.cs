#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cria o prefab VISUAL do menu de pause (sem logica de save ainda):
///   Tools > HUD > Criar Prefab de Pause (preto pincelado)
///
/// Coloque este arquivo em  Assets/Editor.
/// PNGs necessarios em  Assets/UI/HUD:
///   hud_inventory_window.png      (mancha preta do painel)
///   hud_selection_bar_white.png   (pincelada branca do botao selecionado)
///   hud_dialog_box.png            (faixa preta dos slots)
///   hud_dialog_box_white.png      (mesma faixa em branco: slot selecionado)
///
/// Resultado: Assets/UI/Prefabs/PauseMenu.prefab
///
/// Hierarquia:
///   PauseMenu            (tela cheia, escurece o jogo)  <- e isto que vai no campo pausePanel do PauseManager
///     MenuPanel          (centralizado; no modo "Salvar" desliza para x = -313)
///       Title, Btn_Continuar, Btn_Salvar, Btn_Configuracoes, Btn_MenuPrincipal, Btn_Sair, Hint
///     SavePanel          (DESLIGADO por padrao; aparece em x = +273 quando clicar em Salvar)
///       Title, Subtitle, Slot_1, Slot_2, Slot_3
///
/// Medidas em unidades de 1280 x 720 (referencia do UIScaleNormalizer).
/// Os botoes do menu ja vem com o BrushButton (pincelada branca no selecionado).
/// Cada slot tem um filho "Brush" (faixa branca, desligado): o script de slots liga/desliga
/// e troca a cor dos textos (branco -> preto) quando o slot estiver selecionado.
/// </summary>
public static class PauseMenuBuilder
{
    const string SpriteFolder = "Assets/UI/HUD";
    const string PrefabFolder = "Assets/UI/Prefabs";
    const string PrefabPath = PrefabFolder + "/PauseMenu.prefab";

    // Se quiser a fonte do jogo, ponha o caminho do asset TMP (SDF), ex: "Assets/Fonts/Oswald SDF.asset"
    const string FontAssetPath = "";

    static readonly Color White = Color.white;
    static readonly Color Grey = new Color(0.65f, 0.65f, 0.65f, 1f);
    static readonly Color Blood = new Color(0.82f, 0.18f, 0.16f, 1f);

    static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
    static TMP_FontAsset font;

    [MenuItem("Tools/HUD/Criar Prefab de Pause (preto pincelado)")]
    public static void Build()
    {
        Sprite window = LoadSprite("hud_inventory_window");
        Sprite barWhite = LoadSprite("hud_selection_bar_white");
        Sprite boxBlack = LoadSprite("hud_dialog_box");
        Sprite boxWhite = LoadSprite("hud_dialog_box_white");
        if (window == null || barWhite == null || boxBlack == null || boxWhite == null)
        {
            EditorUtility.DisplayDialog("Pause",
                "Faltam sprites em " + SpriteFolder + ":\nhud_inventory_window, hud_selection_bar_white, hud_dialog_box e hud_dialog_box_white.", "OK");
            return;
        }
        font = string.IsNullOrEmpty(FontAssetPath) ? null : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);

        // ---------- raiz ----------
        GameObject root = NewRect("PauseMenu", null);
        Stretch(root.GetComponent<RectTransform>());
        Image dim = root.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.55f);

        // ---------- menu (esquerda / centro) ----------
        GameObject menu = NewRect("MenuPanel", root.transform);
        Place(menu.GetComponent<RectTransform>(), Mid, Mid, Mid, Vector2.zero, new Vector2(453, 560));
        Image mw = menu.AddComponent<Image>();
        mw.sprite = window; mw.raycastTarget = false;

        TMP_Text title = NewText("Title", menu.transform, "PAUSADO", 50, White, FontStyles.Bold, TextAlignmentOptions.Center);
        Place(title.rectTransform, Mid, Mid, Mid, new Vector2(0, 200), new Vector2(360, 70));

        string[] names = { "Btn_Continuar", "Btn_Salvar", "Btn_Configuracoes", "Btn_MenuPrincipal", "Btn_Sair" };
        string[] labels = { "CONTINUAR", "SALVAR", "CONFIGURAÇÕES", "MENU PRINCIPAL", "SAIR DO JOGO" };
        Button first = null;
        for (int i = 0; i < names.Length; i++)
        {
            Button b = MakeMenuButton(names[i], menu.transform, labels[i], barWhite, new Vector2(0, 110 - 56 * i));
            if (i == 0) first = b;
        }

        TMP_Text hint = NewText("Hint", menu.transform, "ESC  continuar", 14, Grey, FontStyles.Bold, TextAlignmentOptions.Center);
        Place(hint.rectTransform, Mid, Mid, Mid, new Vector2(0, -230), new Vector2(300, 22));

        MenuPanel menuPanel = menu.AddComponent<MenuPanel>();
        SerializedObject mso = new SerializedObject(menuPanel);
        mso.FindProperty("firstSelected").objectReferenceValue = first;
        mso.ApplyModifiedPropertiesWithoutUndo();

        // ---------- painel de save (direita, desligado) ----------
        GameObject save = NewRect("SavePanel", root.transform);
        Place(save.GetComponent<RectTransform>(), Mid, Mid, Mid, new Vector2(273, 0), new Vector2(440, 600));

        TMP_Text stitle = NewText("Title", save.transform, "SALVAR JOGO", 36, White, FontStyles.Bold, TextAlignmentOptions.Center);
        Place(stitle.rectTransform, Mid, Mid, Mid, new Vector2(0, 212), new Vector2(430, 50));
        TMP_Text ssub = NewText("Subtitle", save.transform, "Escolha um slot  •  ESC voltar", 14, Grey, FontStyles.Normal, TextAlignmentOptions.Center);
        Place(ssub.rectTransform, Mid, Mid, Mid, new Vector2(0, 179), new Vector2(430, 22));

        MakeSlot("Slot_1", save.transform, 1, "CASA DO AVÔ", "Tempo de jogo 02:14:37   •   24/10/2026  21:08", boxBlack, boxWhite, 100);
        MakeSlot("Slot_2", save.transform, 2, "VAZIO", "", boxBlack, boxWhite, -43);
        MakeSlot("Slot_3", save.transform, 3, "FLORESTA - ENTRADA", "Tempo de jogo 00:48:12   •   19/10/2026  15:30", boxBlack, boxWhite, -187);
        save.SetActive(false);

        // ---------- salvar ----------
        EnsureFolder("Assets/UI");
        EnsureFolder(PrefabFolder);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Pause", "Prefab criado em " + PrefabPath + ".\nArraste para o Canvas e ponha no campo pausePanel do PauseManager.", "OK");
    }

    // ===================== botao do menu =====================

    static Button MakeMenuButton(string name, Transform parent, string text, Sprite brushSprite, Vector2 pos)
    {
        GameObject go = NewRect(name, parent);
        Place(go.GetComponent<RectTransform>(), Mid, Mid, Mid, pos, new Vector2(293, 41));

        Image hit = go.AddComponent<Image>();      // area clicavel invisivel
        hit.color = new Color(1, 1, 1, 0); hit.raycastTarget = true;

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = hit;
        btn.transition = Selectable.Transition.None;

        // Brush ANTES do texto (fica atras)
        GameObject brushGo = NewRect("Brush", go.transform);
        Stretch(brushGo.GetComponent<RectTransform>());
        Image brush = brushGo.AddComponent<Image>();
        brush.sprite = brushSprite; brush.raycastTarget = false; brush.enabled = false;

        TMP_Text label = NewText("Label", go.transform, text, 24, White, FontStyles.Bold, TextAlignmentOptions.Center);
        Stretch(label.rectTransform);

        BrushButton bb = go.AddComponent<BrushButton>();
        SerializedObject so = new SerializedObject(bb);
        so.FindProperty("brush").objectReferenceValue = brush;
        so.FindProperty("label").objectReferenceValue = label;
        so.FindProperty("normalColor").colorValue = Color.white;
        so.FindProperty("selectedColor").colorValue = Color.black;
        so.ApplyModifiedPropertiesWithoutUndo();
        return btn;
    }

    // ===================== slot de save =====================

    static void MakeSlot(string name, Transform parent, int number, string location, string info, Sprite black, Sprite white, float y)
    {
        GameObject go = NewRect(name, parent);
        Place(go.GetComponent<RectTransform>(), Mid, Mid, Mid, new Vector2(0, y), new Vector2(427, 133));

        Image bg = go.AddComponent<Image>();       // faixa preta (fundo normal)
        bg.sprite = black; bg.raycastTarget = true;

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = bg;
        btn.transition = Selectable.Transition.None;

        GameObject brushGo = NewRect("Brush", go.transform);   // faixa branca (selecionado)
        Stretch(brushGo.GetComponent<RectTransform>());
        Image brush = brushGo.AddComponent<Image>();
        brush.sprite = white; brush.raycastTarget = false; brush.enabled = false;

        TMP_Text num = NewText("SlotLabel", go.transform, "SLOT " + number, 20, Blood, FontStyles.Bold, TextAlignmentOptions.Left);
        PlaceLeft(num.rectTransform, 25, 167, 30);
        bool empty = string.IsNullOrEmpty(info);
        TMP_Text loc = NewText("Location", go.transform, location, 23, empty ? new Color(0.47f, 0.47f, 0.47f, 1f) : White, FontStyles.Bold, TextAlignmentOptions.Left);
        PlaceLeft(loc.rectTransform, empty ? -10 : -1, 167, 32);
        TMP_Text inf = NewText("Info", go.transform, info, 13, Grey, FontStyles.Normal, TextAlignmentOptions.Left);
        PlaceLeft(inf.rectTransform, -28, 167, 22);
    }

    static void PlaceLeft(RectTransform rt, float y, float xFromCenter, float h)
    {
        rt.anchorMin = Mid; rt.anchorMax = Mid; rt.pivot = new Vector2(0, 0.5f);
        rt.anchoredPosition = new Vector2(-xFromCenter, y); rt.sizeDelta = new Vector2(340, h);
    }

    // ===================== helpers =====================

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
        t.raycastTarget = false;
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

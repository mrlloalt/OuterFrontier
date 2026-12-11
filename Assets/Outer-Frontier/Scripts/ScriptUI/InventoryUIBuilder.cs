#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class InventoryUIBuilder
{
    const string SpriteFolder = "Assets/UI/HUD";
    const string PrefabPath = "Assets/Resources/UI/InventoryUI.prefab";
    const string BackupFolder = "Assets/UI/Backup";
    const string FontAssetPath = "";

    static readonly Color Bone = new Color(0.93f, 0.91f, 0.86f, 1f);
    static readonly Color Grey = new Color(0.72f, 0.72f, 0.72f, 1f);
    static readonly Color Blood = new Color(0.82f, 0.18f, 0.16f, 1f);
    static TMP_FontAsset font;

    [MenuItem("Tools/HUD/Recriar Inventario (preto pincelado)")]
    public static void Build()
    {
        Sprite windowSprite = LoadSprite("hud_inventory_window");
        Sprite slotSprite = LoadSprite("hud_slot_frame");
        Sprite stripSprite = LoadSprite("hud_dialog_box");
        if (windowSprite == null || slotSprite == null || stripSprite == null)
        {
            EditorUtility.DisplayDialog("Inventario", "Faltam sprites em " + SpriteFolder, "OK");
            return;
        }

        font = string.IsNullOrEmpty(FontAssetPath) ? null : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        GameObject root = NewRect("InventoryUI", null);
        Stretch(root.GetComponent<RectTransform>());

        GameObject screen = NewRect("InventoryScreen", root.transform);
        Stretch(screen.GetComponent<RectTransform>());
        Image dim = screen.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.5f);

        TMP_Text title = NewText("Title", screen.transform, "INVENTÁRIO", 52, Bone, FontStyles.Bold, TextAlignmentOptions.TopLeft);
        Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(70, -34), new Vector2(560, 66));
        TMP_Text summary = NewText("Summary", screen.transform, "0 tipo(s) de item  •  24 espaços", 18, Bone, FontStyles.Normal, TextAlignmentOptions.TopRight);
        Place(summary.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-70, -48), new Vector2(460, 28));

        GameObject gridWindow = NewRect("GridWindow", screen.transform);
        Place(gridWindow.GetComponent<RectTransform>(), Mid, Mid, Mid, new Vector2(-215, 30), new Vector2(640, 390));
        Image gw = gridWindow.AddComponent<Image>(); gw.sprite = windowSprite; gw.raycastTarget = false;

        GameObject slotsPanel = NewRect("SlotsPanel", screen.transform);
        Place(slotsPanel.GetComponent<RectTransform>(), Mid, Mid, Mid, new Vector2(-215, 30), new Vector2(470, 312));
        GridLayoutGroup grid = slotsPanel.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(70, 70); grid.spacing = new Vector2(8, 8); grid.childAlignment = TextAnchor.MiddleCenter;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 6;
        MakeSlot("SlotTemplate", slotsPanel.transform, slotSprite, false);

        GameObject details = NewRect("ItemDetails", screen.transform);
        Place(details.GetComponent<RectTransform>(), Mid, Mid, Mid, new Vector2(345, 30), new Vector2(400, 390));
        Image dw = details.AddComponent<Image>(); dw.sprite = windowSprite; dw.raycastTarget = false;

        TMP_Text heading = NewText("Heading", details.transform, "DETALHES DO ITEM", 18, Blood, FontStyles.Bold, TextAlignmentOptions.TopLeft);
        Place(heading.rectTransform, TopC, TopC, TopC, new Vector2(0, -62), new Vector2(270, 26));
        TMP_Text itemName = NewText("ItemName", details.transform, "Nenhum item selecionado", 28, Color.white, FontStyles.Bold, TextAlignmentOptions.TopLeft);
        itemName.enableAutoSizing = true; Place(itemName.rectTransform, TopC, TopC, TopC, new Vector2(0, -100), new Vector2(270, 72));
        TMP_Text itemQty = NewText("ItemQuantity", details.transform, "", 15, Grey, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        Place(itemQty.rectTransform, TopC, TopC, TopC, new Vector2(0, -176), new Vector2(270, 24));
        TMP_Text itemDesc = NewText("ItemDescription", details.transform, "Selecione um item...", 17, Bone, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        itemDesc.enableAutoSizing = true; Place(itemDesc.rectTransform, TopC, TopC, TopC, new Vector2(0, -208), new Vector2(270, 120));

        // Botão Usar
        GameObject useButtonGO = NewRect("UseButton", details.transform);
        Place(useButtonGO.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(240, 50));
        Image useBtnImg = useButtonGO.AddComponent<Image>(); useBtnImg.color = new Color(1f, 1f, 1f, 0f);
        useButtonGO.AddComponent<Button>();
        TMP_Text useBtnText = NewText("Label", useButtonGO.transform, "Usar Item", 20, Bone, FontStyles.Bold, TextAlignmentOptions.Center);
        Stretch(useBtnText.rectTransform, 0, 0, 0, 0);
        BrushButton brush = useButtonGO.AddComponent<BrushButton>();
        SerializedObject soBrush = new SerializedObject(brush);
        soBrush.FindProperty("label").objectReferenceValue = useBtnText;
        soBrush.ApplyModifiedPropertiesWithoutUndo();
        useButtonGO.SetActive(false);

        GameObject equip = NewRect("EquipmentHud", root.transform);
        Place(equip.GetComponent<RectTransform>(), Mid, Mid, Mid, new Vector2(-215, -262), new Vector2(560, 170));
        Image ew = equip.AddComponent<Image>(); ew.sprite = stripSprite; ew.raycastTarget = false;
        TMP_Text equipTitle = NewText("Title", equip.transform, "ITENS EQUIPADOS", 17, Bone, FontStyles.Bold, TextAlignmentOptions.Center);
        Place(equipTitle.rectTransform, Mid, Mid, Mid, new Vector2(0, 42), new Vector2(400, 24));
        GameObject equipSlots = NewRect("Slots", equip.transform);
        Place(equipSlots.GetComponent<RectTransform>(), Mid, Mid, Mid, new Vector2(0, -16), new Vector2(400, 72));
        GridLayoutGroup eg = equipSlots.AddComponent<GridLayoutGroup>();
        eg.cellSize = new Vector2(70, 70); eg.spacing = new Vector2(12, 12); eg.childAlignment = TextAnchor.MiddleCenter;
        eg.constraint = GridLayoutGroup.Constraint.FixedColumnCount; eg.constraintCount = 5;
        MakeSlot("EquipmentSlotTemplate", equipSlots.transform, slotSprite, true);

        EnsureFolder("Assets/Resources/UI");
        if (File.Exists(PrefabPath))
        {
            EnsureFolder("Assets/UI/Backup");
            string backup = AssetDatabase.GenerateUniqueAssetPath(BackupFolder + "/InventoryUI_antigo.prefab");
            AssetDatabase.CopyAsset(PrefabPath, backup);
        }
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Inventario", "Prefab recriado!", "OK");
    }

    static void MakeSlot(string name, Transform parent, Sprite frame, bool equipment)
    {
        GameObject go = NewRect(name, parent);
        Place(go.GetComponent<RectTransform>(), Mid, Mid, Mid, Vector2.zero, new Vector2(70, 70));
        Image bg = go.AddComponent<Image>(); bg.sprite = frame; bg.color = Color.white; bg.raycastTarget = true;
        TMP_Text label = NewText("ItemLabel", go.transform, "", 11, Bone, FontStyles.Bold, TextAlignmentOptions.Center);
        label.enableAutoSizing = true; Stretch(label.rectTransform, 9, 9, 9, 9);
        TMP_Text qty = NewText("QuantityLabel", go.transform, "", 12, Bone, FontStyles.Bold, TextAlignmentOptions.BottomRight);
        Place(qty.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-9, 7), new Vector2(54, 18));
        TMP_Text number = null;
        if (equipment)
        {
            number = NewText("NumberLabel", go.transform, "1", 13, Blood, FontStyles.Bold, TextAlignmentOptions.TopLeft);
            Place(number.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(9, -6), new Vector2(26, 18));
        }
        InventorySlotView view = go.AddComponent<InventorySlotView>();
        SerializedObject so = new SerializedObject(view);
        so.FindProperty("background").objectReferenceValue = bg;
        so.FindProperty("itemLabel").objectReferenceValue = label;
        so.FindProperty("quantityLabel").objectReferenceValue = qty;
        if (number != null) so.FindProperty("numberLabel").objectReferenceValue = number;
        so.FindProperty("emptyColor").colorValue = new Color(1f, 1f, 1f, 0.42f);
        so.FindProperty("selectedColor").colorValue = new Color(0.9f, 0.22f, 0.18f, 1f);
        so.ApplyModifiedPropertiesWithoutUndo();
        go.SetActive(false);
    }

    static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
    static readonly Vector2 TopC = new Vector2(0.5f, 1f);
    static GameObject NewRect(string name, Transform parent) { GameObject go = new GameObject(name, typeof(RectTransform)); if (parent != null) go.transform.SetParent(parent, false); return go; }
    static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; }
    static void Stretch(RectTransform rt, float l, float b, float r, float t) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t); }
    static void Place(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size) { rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size; }
    static TMP_Text NewText(string name, Transform parent, string text, float size, Color color, FontStyles style, TextAlignmentOptions align) { GameObject go = NewRect(name, parent); TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>(); if (font != null) t.font = font; t.text = text; t.fontSize = size; t.color = color; t.fontStyle = style; t.alignment = align; t.raycastTarget = false; return t; }
    static Sprite LoadSprite(string file) { string path = SpriteFolder + "/" + file + ".png"; Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path); if (s != null) return s; TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter; if (imp == null) return null; imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single; imp.alphaIsTransparency = true; imp.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Sprite>(path); }
    static void EnsureFolder(string path) { if (AssetDatabase.IsValidFolder(path)) return; string parent = Path.GetDirectoryName(path).Replace('\\', '/'); EnsureFolder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path)); }
}
#endif
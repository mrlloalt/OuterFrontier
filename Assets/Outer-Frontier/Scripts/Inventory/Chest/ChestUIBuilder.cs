#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class ChestUIBuilder
{
    const string SpriteFolder = "Assets/UI/HUD";
    const string PrefabPath = "Assets/Resources/UI/ChestUI.prefab";

    static readonly Color Bone = new Color(0.93f, 0.91f, 0.86f, 1f);
    static readonly Color Grey = new Color(0.72f, 0.72f, 0.72f, 1f);
    static readonly Color Blood = new Color(0.82f, 0.18f, 0.16f, 1f);

    [MenuItem("Tools/HUD/Criar UI do Bau (preto pincelado)")]
    public static void Build()
    {
        Sprite windowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "/hud_inventory_window.png");
        Sprite slotSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "/hud_slot_frame.png");
        if (windowSprite == null || slotSprite == null)
        {
            EditorUtility.DisplayDialog("Baú", "Faltam sprites em " + SpriteFolder, "OK");
            return;
        }

        GameObject root = NewRect("ChestUI", null);
        Stretch(root.GetComponent<RectTransform>());

        GameObject screen = NewRect("ChestScreen", root.transform);
        Stretch(screen.GetComponent<RectTransform>());
        Image dim = screen.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.55f);

        TMP_Text title = NewText("Title", screen.transform, "BAÚ DE ARMAZENAMENTO", 44, Bone, FontStyles.Bold, TextAlignmentOptions.TopLeft);
        Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(70, -34), new Vector2(680, 60));

        TMP_Text hint = NewText("Hint", screen.transform, "Clique: mover 1  •  Shift + Clique: mover tudo  •  ESC: fechar", 17, Grey, FontStyles.Normal, TextAlignmentOptions.TopRight);
        Place(hint.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-70, -48), new Vector2(560, 28));

        GameObject playerWin = NewRect("PlayerWindow", screen.transform);
        Place(playerWin.GetComponent<RectTransform>(), Mid, Mid, Mid, new Vector2(-280, 10), new Vector2(510, 410));
        Image pw = playerWin.AddComponent<Image>(); pw.sprite = windowSprite; pw.raycastTarget = false;

        TMP_Text playerHeader = NewText("PlayerHeader", playerWin.transform, "SUA MOCHILA", 20, Blood, FontStyles.Bold, TextAlignmentOptions.Center);
        Place(playerHeader.rectTransform, TopC, TopC, TopC, new Vector2(0, -34), new Vector2(300, 28));

        GameObject playerGrid = NewRect("PlayerSlotsPanel", playerWin.transform);
        Place(playerGrid.GetComponent<RectTransform>(), Mid, Mid, Mid, new Vector2(0, -14), new Vector2(400, 312));
        SetupGrid(playerGrid);

        GameObject chestWin = NewRect("ChestWindow", screen.transform);
        Place(chestWin.GetComponent<RectTransform>(), Mid, Mid, Mid, new Vector2(280, 10), new Vector2(510, 410));
        Image cw = chestWin.AddComponent<Image>(); cw.sprite = windowSprite; cw.raycastTarget = false;

        TMP_Text chestHeader = NewText("ChestHeader", chestWin.transform, "ITENS NO BAÚ", 20, Blood, FontStyles.Bold, TextAlignmentOptions.Center);
        Place(chestHeader.rectTransform, TopC, TopC, TopC, new Vector2(0, -34), new Vector2(300, 28));

        GameObject chestGrid = NewRect("ChestSlotsPanel", chestWin.transform);
        Place(chestGrid.GetComponent<RectTransform>(), Mid, Mid, Mid, new Vector2(0, -14), new Vector2(400, 312));
        SetupGrid(chestGrid);

        MakeSlot("SlotTemplate", screen.transform, slotSprite);

        GameObject closeBtnGO = NewRect("CloseButton", screen.transform);
        Place(closeBtnGO.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 42), new Vector2(220, 48));
        Image closeImg = closeBtnGO.AddComponent<Image>(); closeImg.color = new Color(1f, 1f, 1f, 0f);
        closeBtnGO.AddComponent<Button>();
        TMP_Text closeText = NewText("Label", closeBtnGO.transform, "Fechar", 22, Bone, FontStyles.Bold, TextAlignmentOptions.Center);
        Stretch(closeText.rectTransform, 0, 0, 0, 0);

        BrushButton brush = closeBtnGO.AddComponent<BrushButton>();
        SerializedObject soBrush = new SerializedObject(brush);
        soBrush.FindProperty("label").objectReferenceValue = closeText;
        soBrush.ApplyModifiedPropertiesWithoutUndo();

        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/UI")) AssetDatabase.CreateFolder("Assets/Resources", "UI");

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Baú", "Prefab ChestUI criado em " + PrefabPath, "OK");
    }

    static void SetupGrid(GameObject panel)
    {
        GridLayoutGroup grid = panel.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(70, 70);
        grid.spacing = new Vector2(8, 8);
        grid.childAlignment = TextAnchor.UpperLeft;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 5;
    }

    static void MakeSlot(string name, Transform parent, Sprite frame)
    {
        GameObject go = NewRect(name, parent);
        Place(go.GetComponent<RectTransform>(), Mid, Mid, Mid, Vector2.zero, new Vector2(70, 70));
        Image bg = go.AddComponent<Image>(); bg.sprite = frame; bg.color = Color.white; bg.raycastTarget = true;
        TMP_Text label = NewText("ItemLabel", go.transform, "", 11, Bone, FontStyles.Bold, TextAlignmentOptions.Center);
        label.enableAutoSizing = true; Stretch(label.rectTransform, 9, 9, 9, 9);
        TMP_Text qty = NewText("QuantityLabel", go.transform, "", 12, Bone, FontStyles.Bold, TextAlignmentOptions.BottomRight);
        Place(qty.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-9, 7), new Vector2(54, 18));

        InventorySlotView view = go.AddComponent<InventorySlotView>();
        SerializedObject so = new SerializedObject(view);
        so.FindProperty("background").objectReferenceValue = bg;
        so.FindProperty("itemLabel").objectReferenceValue = label;
        so.FindProperty("quantityLabel").objectReferenceValue = qty;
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
    static TMP_Text NewText(string name, Transform parent, string text, float size, Color color, FontStyles style, TextAlignmentOptions align) { GameObject go = NewRect(name, parent); TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>(); t.text = text; t.fontSize = size; t.color = color; t.fontStyle = style; t.alignment = align; t.raycastTarget = false; return t; }
}
#endif
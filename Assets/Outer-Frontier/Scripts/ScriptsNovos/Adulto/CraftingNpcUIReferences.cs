using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Inspector references for the editable CraftingNpcUI prefab.</summary>
public sealed class CraftingNpcUIReferences : MonoBehaviour
{
    [Header("Painéis")]
    public GameObject homePanel;
    public GameObject recipesPanel;
    public GameObject recipeDetailsPanel;

    [Header("Textos")]
    public TextMeshProUGUI messageText;
    public TextMeshProUGUI detailText;
    public TextMeshProUGUI conversationText;

    [Header("Botões da tela inicial")]
    public Button craftButton;
    public Button shareFoodButton;
    public Button talkButton;
    public Button questionsButton;
    public Button exitButton;

    [Header("Botões de navegação e confirmação")]
    public Button recipeBackButton;
    public Button detailBackButton;
    public Button confirmButton;

    [Header("Lista de receitas, alimentos e assuntos")]
    public Transform recipeContent;
    public Button recipeButtonTemplate;
    public ScrollRect recipeScroll;

    [Header("Texto longo")]
    public ScrollRect detailScroll;
}

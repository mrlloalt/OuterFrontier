using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuPanel : MonoBehaviour
{
    [SerializeField] Selectable firstSelected;
    GameObject lastSelected;

    void OnEnable()
    {
        lastSelected = firstSelected != null ? firstSelected.gameObject : null;
        StartCoroutine(SelectFirst());
    }

    IEnumerator SelectFirst()
    {
        yield return null;

        // Não rouba o foco se o jogador tiver acabado de clicar em algo
        if (KeyBindings.IsRebinding) yield break;

        EventSystem es = EventSystem.current;
        if (es == null || lastSelected == null) yield break;

        es.SetSelectedGameObject(null);
        es.SetSelectedGameObject(lastSelected);
    }

    void Update()
    {
        if (KeyBindings.IsRebinding) return;
        if (!EventSystem.current.sendNavigationEvents) return; // Se a navegação estiver bloqueada, não faz nada

        EventSystem es = EventSystem.current;
        GameObject current = es.currentSelectedGameObject;

        if (current != null && current.transform.IsChildOf(transform))
        {
            lastSelected = current;
        }
        else if (current == null && lastSelected != null && lastSelected.activeInHierarchy)
        {
            // Se o jogador tirar o mouse do botão, ele volta pro último selecionado
            // MAS ATENÇÃO: Se você quer que o mouse possa deselecionar tudo, apague esse else-if.
            // Como você pediu navegação por teclado, manter isso é bom para quando o jogador
            // usar o mouse e depois voltar pro teclado.
            es.SetSelectedGameObject(lastSelected);
        }
    }
}
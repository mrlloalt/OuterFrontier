using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Componente auxiliar dos filhos de OptionGroup / BrightnessBoxes.
/// Reporta hover E seleção via EventSystem (teclado/controle) pro pai,
/// sem o pai precisar consultar EventSystem.current a cada frame.
/// </summary>
public class OptionEntry : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    ISelectHandler, IDeselectHandler
{
    public System.Action onHoverEnter;
    public System.Action onHoverExit;
    public System.Action onSelect;
    public System.Action onDeselect;

    public void OnPointerEnter(PointerEventData e) => onHoverEnter?.Invoke();
    public void OnPointerExit(PointerEventData e) => onHoverExit?.Invoke();
    public void OnSelect(BaseEventData e) => onSelect?.Invoke();
    public void OnDeselect(BaseEventData e) => onDeselect?.Invoke();
}
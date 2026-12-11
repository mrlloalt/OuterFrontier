using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(-100)]
public class MenuKeyboardBlock : MonoBehaviour
{
    private StandaloneInputModule inputModule;
    private bool wasEnabled = true;

    void Start()
    {
        // Pega o StandaloneInputModule do EventSystem atual
        if (EventSystem.current != null)
            inputModule = EventSystem.current.GetComponent<StandaloneInputModule>();
    }

    void Update()
    {
        if (inputModule == null) return;

        if (KeyBindings.IsRebinding)
        {
            // Se está rebindando, desliga o módulo inteiro
            if (inputModule.enabled)
            {
                wasEnabled = inputModule.enabled;
                inputModule.enabled = false;
            }
        }
        else
        {
            // Se não está, liga de volta
            if (!inputModule.enabled && wasEnabled)
            {
                inputModule.enabled = true;
            }
        }
    }
}
using UnityEngine;

/// <summary>
/// Coloque num GameObject qualquer (ex: no próprio botão de reset,
/// ou num objeto separado). No OnClick do botão, aponte pra
/// KeyBindingsResetButton.ResetAll().
/// </summary>
public class KeyBindingsResetButton : MonoBehaviour
{
    public void ResetAll()
    {
        KeyBindings.ResetToDefaults();
        Debug.Log("[KEYBINDINGS] Todas as teclas foram restauradas ao padrão.");
    }
}
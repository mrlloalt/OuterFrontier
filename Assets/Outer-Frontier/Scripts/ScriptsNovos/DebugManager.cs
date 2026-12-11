using UnityEngine;

public class DebugManager : MonoBehaviour
{
    public static bool GodMode = false;

    [Header("Configurações")]
    public KeyCode toggleKey = KeyCode.F1;

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            GodMode = !GodMode;
            Debug.Log($"[DEBUG] God Mode: {(GodMode ? "ATIVADO" : "DESATIVADO")}");
        }
    }
}
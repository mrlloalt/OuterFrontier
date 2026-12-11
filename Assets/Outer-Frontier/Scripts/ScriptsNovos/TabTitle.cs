using TMPro;
using UnityEngine;

/// <summary>Troca o titulo do painel direito das configuracoes conforme o conteudo ativo (Audio/Graficos/Controles).</summary>
public class TabTitle : MonoBehaviour
{
    public TMP_Text title;
    public GameObject audio, graphics, controls;

    void Update()
    {
        if (title == null) return;
        string t = audio != null && audio.activeSelf ? "ÁUDIO"
                 : graphics != null && graphics.activeSelf ? "GRÁFICOS"
                 : controls != null && controls.activeSelf ? "CONTROLES" : title.text;
        if (title.text != t) title.text = t;
    }
}

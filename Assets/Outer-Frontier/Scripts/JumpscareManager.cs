using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class JumpscareManager : MonoBehaviour
{
    [Header("Configuração")]
    public GameObject placeholderJumpscareImage;
    public float jumpscareDuration = 1.5f;
    private bool jumpscareCancelled = false;

    public IEnumerator PlayJumpscare()
    {
        jumpscareCancelled = false;
        if (placeholderJumpscareImage != null)
        {
            placeholderJumpscareImage.SetActive(true);
            placeholderJumpscareImage.transform.SetAsLastSibling();
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            PlayerMovement pm = player.GetComponent<PlayerMovement>();
            if (pm != null) pm.enabled = false;
        }

        yield return new WaitForSeconds(jumpscareDuration);

        if (jumpscareCancelled) yield break;
    }

    public void CancelJumpscare()
    {
        jumpscareCancelled = true;
        if (placeholderJumpscareImage != null)
            placeholderJumpscareImage.SetActive(false);
    }
}
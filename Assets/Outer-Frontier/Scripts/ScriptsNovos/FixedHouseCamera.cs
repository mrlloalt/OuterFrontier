using UnityEngine;

public class FixedHouseCamera : MonoBehaviour
{
    private Vector3 fixedPosition;
    private Quaternion fixedRotation;

    void Awake()
    {
        // Salva a posição e rotação iniciais que você configurou no Editor
        fixedPosition = transform.position;
        fixedRotation = transform.rotation;
    }

    void LateUpdate()
    {
        // Garante que a câmera fique 100% parada no lugar
        transform.position = fixedPosition;
        transform.rotation = fixedRotation;
    }
}
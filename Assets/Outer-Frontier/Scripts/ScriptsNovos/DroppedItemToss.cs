using System.Collections;
using UnityEngine;

// Faz o item dropado saltar até o chão, libera a coleta e o deixa flutuando e girando
public class DroppedItemToss : MonoBehaviour
{
    private float floatHeight;
    private float floatAmplitude;
    private float floatSpeed;
    private float spinSpeed;

    public void SetFloating(float height, float amplitude, float speed, float spin)
    {
        floatHeight = height;
        floatAmplitude = amplitude;
        floatSpeed = speed;
        spinSpeed = spin;
    }

    // O item já deve estar na posição final quando Launch for chamado
    public void Launch(Vector3 start, float height, float duration, float pickupDelay, Collider pickupTrigger)
    {
        StartCoroutine(Toss(start, height, duration, pickupDelay, pickupTrigger));
    }

    private IEnumerator Toss(Vector3 start, float height, float duration, float pickupDelay, Collider pickupTrigger)
    {
        pickupTrigger.enabled = false;
        Vector3 end = transform.position;
        transform.position = start;

        float t = 0f;
        while (t < 1f)
        {
            t = Mathf.Clamp01(t + Time.deltaTime / Mathf.Max(duration, 0.01f));

            Vector3 pos = Vector3.Lerp(start, end, t);
            pos.y += 4f * height * t * (1f - t); // arco do salto
            transform.position = pos;

            yield return null;
        }

        // Gira em torno do centro do modelo, mesmo com o pivô deslocado
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        Vector3 center = transform.position;
        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
            center = bounds.center;
        }

        float elapsed = 0f;
        float lastOffset = 0f;
        while (true)
        {
            elapsed += Time.deltaTime;

            if (!pickupTrigger.enabled && elapsed >= pickupDelay)
                pickupTrigger.enabled = true;

            float blend = Mathf.SmoothStep(0f, 1f, elapsed / 0.5f); // começa a flutuar suavemente
            float offset = (floatHeight + Mathf.Sin(elapsed * floatSpeed) * floatAmplitude) * blend;

            transform.position += Vector3.up * (offset - lastOffset);
            transform.RotateAround(center, Vector3.up, spinSpeed * Time.deltaTime);
            lastOffset = offset;

            yield return null;
        }
    }
}
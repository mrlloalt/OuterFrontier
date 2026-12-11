using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class Water_Settings : MonoBehaviour
{
    Material waterVolume;
    Material waterMaterial;

    void Update()
    {
        if(waterVolume == null)
        {
            waterVolume = (Material)Resources.Load("Water_Volume");
        }

        if (waterMaterial == null)
        {
            waterMaterial = GetComponent<MeshRenderer>().sharedMaterial;
        }

        if (waterVolume == null || waterMaterial == null ||
            !waterVolume.HasProperty("bounds") || !waterVolume.HasProperty("pos"))
            return;

        float displacementAmount = waterMaterial.HasProperty("_Displacement_Amount")
            ? waterMaterial.GetFloat("_Displacement_Amount")
            : 0f;

        float waterHeight = (waterVolume.GetVector("bounds").y / -2)
            + transform.position.y + (displacementAmount / 3f);
        waterVolume.SetVector("pos", new Vector4(0f, waterHeight, 0f, 0f));
    }
}

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

// WaterWorks - Water_Volume convertido para o Render Graph (Unity 6 / URP 17+)
public class Water_Volume : ScriptableRendererFeature
{
    class CustomRenderPass : ScriptableRenderPass
    {
        private readonly Material _material;

        public CustomRenderPass(Material mat)
        {
            _material = mat;
            // O shader usa depth e opaque texture
            ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Color);
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (_material == null) return;

            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            if (cameraData.cameraType == CameraType.Reflection || cameraData.cameraType == CameraType.Preview) return;

            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
            if (resourceData.isActiveTargetBackBuffer) return;

            TextureHandle source = resourceData.activeColorTexture;

            // Textura temporária com o mesmo formato da câmera
            TextureDesc desc = renderGraph.GetTextureDesc(source);
            desc.name = "_Water_Volume_Temp";
            desc.clearBuffer = false;
            TextureHandle temp = renderGraph.CreateTexture(desc);

            // 1) aplica o material: source -> temp
            renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, temp, _material, 0), "Water_Volume Effect");
            // 2) copia de volta: temp -> câmera
            renderGraph.AddCopyPass(temp, source, "Water_Volume Copy Back");
        }
    }

    [System.Serializable]
    public class _Settings
    {
        public Material material = null;
        public RenderPassEvent renderPass = RenderPassEvent.AfterRenderingSkybox;
    }

    public _Settings settings = new _Settings();

    CustomRenderPass m_ScriptablePass;

    public override void Create()
    {
        if (settings.material == null)
        {
            settings.material = (Material)Resources.Load("Water_Volume");
        }

        m_ScriptablePass = new CustomRenderPass(settings.material);
        m_ScriptablePass.renderPassEvent = settings.renderPass;
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (settings.material == null) return;
        renderer.EnqueuePass(m_ScriptablePass);
    }
}
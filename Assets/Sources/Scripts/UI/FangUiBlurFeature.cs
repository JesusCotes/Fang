using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

// Una textura compartida por todas las superficies de la cámara principal.
public class FangUiBlurFeature : ScriptableRendererFeature
{
    [SerializeField] private Material blurMaterial;
    private BlurPass pass;

    public override void Create()
    {
        pass = new BlurPass { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
    {
        var camera = data.cameraData.camera;
        if (blurMaterial == null || camera == null || camera.cameraType != CameraType.Game ||
            camera != Camera.main || !FangUiGlass.TryGetRadius(out float radius)) return;
        pass.Setup(blurMaterial, radius);
        renderer.EnqueuePass(pass);
    }

    protected override void Dispose(bool disposing)
    {
        pass?.Dispose();
        pass = null;
    }

    private sealed class BlurPass : ScriptableRenderPass
    {
        private static readonly int BlurTexture = Shader.PropertyToID("_FangUiBlurTexture");
        private static readonly int Radius = Shader.PropertyToID("_RadiusUV");
        private Material material;
        private float radius;
        private RTHandle output;
        private int width, height;

        public BlurPass()
        {
            // El renderer 2D necesita un color intermedio legible.
            ConfigureInput(ScriptableRenderPassInput.Color);
            requiresIntermediateTexture = true;
        }

        public void Setup(Material source, float pixels) { material = source; radius = pixels; }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            var camera = frameData.Get<UniversalCameraData>();
            if (resources.isActiveTargetBackBuffer || material == null) return;
            var source = resources.activeColorTexture;
            if (!source.IsValid()) return;
            int w = Mathf.Max(1, camera.cameraTargetDescriptor.width / 4);
            int h = Mathf.Max(1, camera.cameraTargetDescriptor.height / 4);
            if (output == null || width != w || height != h)
            {
                output?.Release();
                width = w; height = h;
                output = RTHandles.Alloc(w, h, depthBufferBits: DepthBits.None,
                    colorFormat: GraphicsFormat.R8G8B8A8_UNorm, filterMode: FilterMode.Bilinear,
                    wrapMode: TextureWrapMode.Clamp, name: "_FangUiBlur");
            }
            float screenScale = Mathf.Min(Mathf.Max(1, Screen.width) / 1280f, Mathf.Max(1, Screen.height) / 720f);
            material.SetVector(Radius, new Vector4(radius * screenScale / Mathf.Max(1, Screen.width),
                radius * screenScale / Mathf.Max(1, Screen.height), 0, 0));
            Shader.SetGlobalTexture(BlurTexture, output.rt);
            FangUiGlass.MarkBlurReady();
            var destination = graph.ImportTexture(output);
            var parameters = new RenderGraphUtils.BlitMaterialParameters(source, destination, material, 0);
            graph.AddBlitPass(parameters, passName: "Fang UI · fondo desenfocado");
        }

        public void Dispose() { output?.Release(); output = null; }
    }
}

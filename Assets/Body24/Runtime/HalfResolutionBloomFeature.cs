using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Body24
{
    /// <summary>Extracts bright pixels and blurs at half the camera's width and height.</summary>
    public sealed class HalfResolutionBloomFeature : ScriptableRendererFeature
    {
        [SerializeField] Shader shader;
        [Min(0f)] public float threshold = 1f;
        [Range(0f, 2f)] public float intensity = 0.35f;
        [Range(0.5f, 8f)] public float radius = 3f;
        Material material;
        BloomPass pass;

        public override void Create()
        {
            CoreUtils.Destroy(material);
            material = shader != null ? CoreUtils.CreateEngineMaterial(shader) : null;
            pass = new BloomPass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (material == null || intensity <= 0f ||
                renderingData.cameraData.cameraType == CameraType.Preview ||
                renderingData.cameraData.cameraType == CameraType.Reflection)
                return;
            pass.Setup(material, threshold, intensity, radius);
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);

        sealed class BloomPass : ScriptableRenderPass
        {
            Material material;
            float threshold, intensity, radius;
            sealed class CompositeData
            {
                public TextureHandle bloom;
                public Material material;
                public float intensity;
            }

            public void Setup(Material value, float cutoff, float strength, float spread)
            {
                material = value;
                threshold = cutoff;
                intensity = strength;
                radius = spread;
                requiresIntermediateTexture = true;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer) return;
                var color = resources.activeColorTexture;
                var desc = graph.GetTextureDesc(color);
                desc.width = Mathf.Max(1, desc.width / 2);
                desc.height = Mathf.Max(1, desc.height / 2);
                desc.msaaSamples = MSAASamples.None;
                desc.depthBufferBits = DepthBits.None;
                desc.clearBuffer = false;
                desc.filterMode = FilterMode.Bilinear;
                desc.name = "Bloom Half A";
                var a = graph.CreateTexture(desc);
                desc.name = "Bloom Half B";
                var b = graph.CreateTexture(desc);
                var properties = new MaterialPropertyBlock();
                properties.SetFloat("_Threshold", threshold);
                properties.SetVector("_BloomStep", new Vector4(radius / desc.width, radius / desc.height, 0f, 0f));
                const RenderGraphUtils.FullScreenGeometryType geometry = RenderGraphUtils.FullScreenGeometryType.ProceduralTriangle;
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(color, a, material, 0, properties, geometry), passName: "Bloom Half Extract");
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(a, b, material, 1, properties, geometry), passName: "Bloom Half Horizontal");
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(b, a, material, 2, properties, geometry), passName: "Bloom Half Vertical");

                // Additive blending loads the scene color without sampling it or copying it.
                using (var builder = graph.AddRasterRenderPass<CompositeData>("Bloom Half Composite", out var data))
                {
                    data.bloom = a;
                    data.material = material;
                    data.intensity = intensity;
                    builder.UseTexture(a, AccessFlags.Read);
                    builder.SetRenderAttachment(color, 0, AccessFlags.ReadWrite);
                    builder.SetRenderFunc(static (CompositeData d, RasterGraphContext ctx) =>
                    {
                        d.material.SetFloat("_Intensity", d.intensity);
                        Blitter.BlitTexture(ctx.cmd, d.bloom, new Vector4(1f, 1f, 0f, 0f), d.material, 3);
                    });
                }
            }
        }
    }
}

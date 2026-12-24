using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// Makes the finished picture of the level's camera brighter: each colour is raised to 1 / <see cref="Value"/>.
    /// Unity calls it for as long as it lives.
    /// </summary>
    internal sealed class Gamma : IDisposable
    {
        private const float UNCHANGED = 1f;

        private static readonly int POWER = Shader.PropertyToID("_Power");

        private readonly LevelCamera camera;
        private readonly Material material;
        private readonly Pass pass;

        public Gamma(LevelCamera camera, Shader shader)
        {
            this.camera = camera;
            material = UnityObjects.MakeMaterial(shader, "Gamma", 0);
            pass = new Pass(material);
            RenderPipelineManager.beginCameraRendering += Begin;
        }

        public float Value { get; set; } = UNCHANGED;

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            CoreUtils.Destroy(material);
        }

        private void Begin(ScriptableRenderContext context, Camera drawing)
        {
            if (Value != UNCHANGED && camera.Is(drawing))
            {
                material.SetFloat(POWER, 1 / Value);
                camera.Renderer.EnqueuePass(pass);
            }
        }

        /// <summary>What the pipeline does at the end of the picture.</summary>
        private sealed class Pass : ScriptableRenderPass
        {
            private readonly Material material;

            public Pass(Material material)
            {
                this.material = material;
                renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
                requiresIntermediateTexture = true;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var pictures = frame.Get<UniversalResourceData>();
                var seen = frame.Get<UniversalCameraData>();
                TextureHandle drawn = pictures.activeColorTexture;

                // In the size in which it is shown, and not in the one in which it was drawn: so a finer picture is
                // brought to its size first, and the colours of the finished one are raised.
                TextureDesc size = graph.GetTextureDesc(drawn);
                size.name = "Picture with gamma";
                size.sizeMode = TextureSizeMode.Explicit;
                size.width = seen.camera.pixelWidth;
                size.height = seen.camera.pixelHeight;
                size.msaaSamples = MSAASamples.None;
                size.bindTextureMS = false;
                size.clearBuffer = false;
                TextureHandle raised = graph.CreateTexture(size);
                graph.AddBlitPass(
                    new RenderGraphUtils.BlitMaterialParameters(drawn, raised, material, 0), "Gamma of the level");
                pictures.cameraColor = raised;
            }
        }
    }
}

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Overdue.Unity.Interface
{
    /// <summary>
    /// What the pipeline does between the picture of the level and its gamma, which comes with
    /// <see cref="RenderPassEvent.AfterRenderingPostProcessing"/>.
    /// </summary>
    internal sealed class InterfacePass : ScriptableRenderPass
    {
        private const string NAME = "Interface";

        private readonly Veil veil;
        private readonly PiecePainter pieces;

        public InterfacePass(Veil veil, PiecePainter pieces)
        {
            this.veil = veil;
            this.pieces = pieces;
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            using IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass(NAME, out Work work);
            Camera camera = frame.Get<UniversalCameraData>().camera;
            work.Pass = this;
            work.Width = camera.pixelWidth;
            work.Height = camera.pixelHeight;
            work.Drawn = frame.Get<UniversalResourceData>().activeColorTexture;
            builder.SetRenderAttachment(work.Drawn, 0, AccessFlags.ReadWrite);
            builder.SetRenderFunc(static (Work work, RasterGraphContext context) => work.Pass.Draw(work, context));
        }

        private void Draw(Work work, in RasterGraphContext context)
        {
            bool isTurned = SystemInfo.graphicsUVStartsAtTop
                && context.GetTextureUVOrigin(work.Drawn) == TextureUVOrigin.BottomLeft;
            veil.Draw(context.cmd);
            pieces.Draw(context.cmd, new DrawnWindow(work.Width, work.Height, isTurned));
        }

        /// <summary>What is kept for the time when the pipeline draws.</summary>
        private sealed class Work
        {
            public InterfacePass Pass { get; set; }

            public TextureHandle Drawn { get; set; }

            public int Width { get; set; }

            public int Height { get; set; }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdue.Unity.Interface
{
    /// <summary>Has the graphics card draw a <see cref="PieceList"/>.</summary>
    internal sealed class PiecePainter : IDisposable
    {
        private const int CORNERS_DRAWN = 6;

        private static readonly int PIECES = Shader.PropertyToID("_Pieces");
        private static readonly int PICTURE = Shader.PropertyToID("_Picture");
        private static readonly int FIRST = Shader.PropertyToID("_First");
        private static readonly int EDGES = Shader.PropertyToID("_Edges");
        private static readonly int WINDOW = Shader.PropertyToID("_Window");
        private static readonly int SCREEN = Shader.PropertyToID("_Screen");
        private static readonly int GOES_TO_SIDES = Shader.PropertyToID("_GoesToSides");

        private readonly PieceList list;
        private readonly Material material;
        private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();

        public PiecePainter(PieceList list, Shader shader)
        {
            this.list = list;
            material = CoreUtils.CreateEngineMaterial(shader);
        }

        /// <summary>As <see cref="InterfaceView.IsFine"/> says.</summary>
        public bool IsFine { get; set; }

        /// <summary>As <see cref="InterfaceView.GoesToSides"/> says.</summary>
        public bool GoesToSides { get; set; }

        public void Draw(RasterCommandBuffer commands, in DrawnWindow window)
        {
            IReadOnlyList<PieceRun> runs = list.Runs;
            if (runs.Count == 0)
            {
                return;
            }

            var screen = new GameScreen(window.Width, window.Height);
            properties.SetBuffer(PIECES, list.Buffer);
            properties.SetVector(WINDOW, new Vector4(window.Width, window.Height, window.IsTurned ? -1 : 1));
            properties.SetVector(SCREEN, new Vector4(screen.Left, screen.Top, screen.Scale, screen.Right));
            properties.SetInteger(GOES_TO_SIDES, GoesToSides ? 1 : 0);
            for (int index = 0; index < runs.Count; index++)
            {
                PieceRun run = runs[index];
                properties.SetInteger(FIRST, run.First);
                properties.SetInteger(EDGES, (int)EdgesOf(run.Picture, screen));
                properties.SetTexture(PICTURE, run.Picture == null ? Texture2D.whiteTexture : run.Picture.Texture);
                commands.DrawProcedural(
                    Matrix4x4.identity, material, 0, MeshTopology.Triangles, run.Count * CORNERS_DRAWN, 1, properties);
            }
        }

        public void Dispose() => CoreUtils.Destroy(material);

        private PictureEdges EdgesOf(KeptPicture picture, in GameScreen screen)
        {
            if (picture == null)
            {
                return PictureEdges.Squares;
            }

            return picture.IsTraced ? PictureEdges.Mean : IsFine ? PictureEdges.Fine : picture.EdgesOn(screen);
        }
    }
}

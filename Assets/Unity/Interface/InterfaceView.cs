using System;
using Overdue.Showing;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Overdue.Unity.Interface
{
    /// <summary>
    /// Draws windows, menus, letters and the veil into the picture of the level's camera, over all that is in it, and
    /// before its gamma. To be disposed of before the view of the level is.
    /// </summary>
    public sealed class InterfaceView : IInterfaceView, IDisposable
    {
        private readonly Camera camera;
        private readonly Veil veil;
        private readonly PieceList list = new PieceList();
        private readonly PiecePainter pieces;
        private readonly InterfacePass pass;

        /// <param name="camera">That of the view of the level, which was made before.</param>
        public InterfaceView(Camera camera, InterfaceShaders shaders)
        {
            this.camera = camera;
            veil = new Veil(shaders.Veil);
            pieces = new PiecePainter(list, shaders.Cutout);
            pass = new InterfacePass(veil, pieces);
            RenderPipelineManager.beginCameraRendering += Begin;
        }

        /// <summary>
        /// Whether all pictures are sharp at every size of the window, with even blocks for their pixels: only where
        /// two of them meet in one pixel of the window, that one is mixed.
        /// </summary>
        public bool IsFine
        {
            get => pieces.IsFine;
            set => pieces.IsFine = value;
        }

        /// <summary>
        /// Whether cutouts go to their sides of the window (<see cref="Cutout.Sides"/>). Otherwise all of them stay on the
        /// game's screen in the middle of it.
        /// </summary>
        public bool GoesToSides
        {
            get => pieces.GoesToSides;
            set => pieces.GoesToSides = value;
        }

        public void Show(Shown shown)
        {
            veil.Take(shown.Veil, shown.IsVeilAdded);
            list.Take(shown.Cutouts);
            if (shown.Soon != null)
            {
                list.MakeReady(shown.Soon);
            }
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            pieces.Dispose();
            list.Dispose();
            veil.Dispose();
        }

        private void Begin(ScriptableRenderContext context, Camera drawing)
        {
            if (drawing == camera && (veil.IsSeen || list.Runs.Count > 0))
            {
                camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass);
            }
        }
    }
}

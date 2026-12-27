using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Flow
{
    /// <summary>The wait between two scenes: pictures that take turns.</summary>
    internal sealed class SceneWait : IWaitFace
    {
        private static readonly IReadOnlyList<string> PICTURES = new[]
        {
            "graphics/menu/loading1.tga",
            "graphics/menu/loading2.tga",
            "graphics/menu/loading3.tga",
            "graphics/menu/loading4.tga",
        };

        private static readonly Vector2 PLACE = new Vector2(192f, 208f);

        private readonly IPainter painter;

        public SceneWait(IPainter painter)
        {
            this.painter = painter;
        }

        public void Paint(List<Cutout> to, int step) =>
            painter.Picture(to, PICTURES[step % PICTURES.Count], PLACE, null, Vector4.One);
    }
}

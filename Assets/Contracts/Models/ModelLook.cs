using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>One of the looks a model can have. Read by who draws it.</summary>
    public sealed class ModelLook
    {
        public ModelLook(IReadOnlyList<Skin> skins)
        {
            Skins = skins;
        }

        /// <summary>One for each of <see cref="IModel.Surfaces"/>, in their order.</summary>
        public IReadOnlyList<Skin> Skins { get; }
    }

    /// <summary>How a surface of a model is drawn.</summary>
    public sealed class Skin
    {
        public Skin(IReadOnlyList<Pass> passes, bool isSorted)
        {
            Passes = passes;
            IsSorted = isSorted;
        }

        /// <summary>The surface is drawn once for each, one right after the other. At least one.</summary>
        public IReadOnlyList<Pass> Passes { get; }

        /// <summary>
        /// Whether it is drawn after all that is solid, with what is seen through: what is farther off comes first, by
        /// the place of the one it belongs to.
        /// </summary>
        public bool IsSorted { get; }
    }

    /// <summary>
    /// One drawing of a surface: the picture's colour, times that of the light that <see cref="Light"/> says.
    /// </summary>
    public sealed class Pass
    {
        public Pass(
            string picture, Blend blend = Blend.Covers, AlphaTest alphaTest = AlphaTest.None,
            DepthTest depthTest = DepthTest.NotBehind, bool writesDepth = true, Sides sides = Sides.Front,
            PassLight light = PassLight.Whole, Layout layout = Layout.Corners, bool isRepeated = true,
            Vector2 drift = default)
        {
            Picture = picture;
            Blend = blend;
            AlphaTest = alphaTest;
            DepthTest = depthTest;
            WritesDepth = writesDepth;
            Sides = sides;
            Light = light;
            Layout = layout;
            IsRepeated = isRepeated;
            Drift = drift;
        }

        /// <summary>The name of a picture, such as "models/clerk/coat". Whether there is one is not said.</summary>
        public string Picture { get; }

        public Blend Blend { get; }

        public AlphaTest AlphaTest { get; }

        public DepthTest DepthTest { get; }

        /// <summary>Whether what is drawn later behind it is hidden by it.</summary>
        public bool WritesDepth { get; }

        public Sides Sides { get; }

        public PassLight Light { get; }

        public Layout Layout { get; }

        /// <summary>Whether the picture is repeated beyond its rim, and not its outermost pixels.</summary>
        public bool IsRepeated { get; }

        /// <summary>
        /// How many times its own size the picture is moved on in a second: what is added to a corner's place on it, to
        /// the right and down. It moves while something with this pass is drawn.
        /// </summary>
        public Vector2 Drift { get; }
    }

    /// <summary>What becomes of what is there already.</summary>
    public enum Blend
    {
        /// <summary>It is gone.</summary>
        Covers,

        /// <summary>It is covered as far as the picture's alpha says.</summary>
        Mixes,

        /// <summary>The picture times its alpha is added to it.</summary>
        Adds,

        /// <summary>It is multiplied by the picture.</summary>
        Multiplies,
    }

    /// <summary>Which pixels are drawn at all, by the picture's alpha.</summary>
    public enum AlphaTest
    {
        None,
        AboveZero,
        HalfOrMore,
        BelowHalf,
    }

    /// <summary>Where a pixel is drawn, by how far off what is there already is.</summary>
    public enum DepthTest
    {
        /// <summary>Where nothing is nearer.</summary>
        NotBehind,

        /// <summary>
        /// Only where all is farther off, so not where another pass of the surface has written depth.
        /// </summary>
        InFront,

        /// <summary>Only just where another pass of the surface has written depth.</summary>
        Same,
    }

    /// <summary>From where the triangles are seen.</summary>
    public enum Sides
    {
        Front,
        Back,
        Both,
    }

    /// <summary>Which light a pass is multiplied by.</summary>
    public enum PassLight
    {
        /// <summary>All that falls on it.</summary>
        Whole,

        /// <summary>Without that of the lamp.</summary>
        WithoutLamp,

        /// <summary>That of the lamp alone; where no lamp shines, as <see cref="Whole"/>.</summary>
        LampAlone,

        /// <summary>None: the picture's own colour.</summary>
        None,
    }

    /// <summary>How a picture lies on a surface.</summary>
    public enum Layout
    {
        /// <summary>As the corners say.</summary>
        Corners,

        /// <summary>
        /// The surface mirrors the picture like a ball of chrome. Let r be the way from the eye to a corner, thrown
        /// back by its normal, 1 long, in the eye's own space (X to the right, Y upwards, Z back to the eye), and s
        /// twice the length of r + (0, 0, 1). The corner lies at (0.5 + r.X / s, 0.5 - r.Y / s).
        /// </summary>
        Ball,

        /// <summary>
        /// The surface mirrors what is on the map's X side, which the picture holds as a disc. Here r is in the map's
        /// space, and s is 16 / 7 of 1 + r.X. The corner lies at (0.5 + r.Y / s, 0.5 - r.Z / s). Triangles whose three
        /// corners all have an r.X below -0.05 are not drawn.
        /// </summary>
        HalfAhead,

        /// <summary>
        /// The same for the other side: s is 16 / 7 of 1 - r.X, the corner lies at (0.5 - r.Y / s, 0.5 - r.Z / s), and
        /// triangles whose three corners all have an r.X above 0.05 are not drawn.
        /// </summary>
        HalfBehind,
    }
}

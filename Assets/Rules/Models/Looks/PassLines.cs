using System.Numerics;

namespace Overdue.Models
{
    /// <summary>Gathers what the lines of a pass say, and knows what holds without a line.</summary>
    internal sealed class PassLines
    {
        private const int WORDS_OF_A_DRIFT = 3;

        private string picture;
        private bool isRepeated = true;
        private Blend blend = Blend.Covers;
        private AlphaTest? alphaTest;
        private DepthTest depthTest = DepthTest.NotBehind;
        private bool isDepthWritten;
        private Sides sides = Sides.Front;
        private PassLight light = PassLight.Whole;
        private Layout layout = Layout.Corners;
        private Vector2 drift;

        /// <summary>Null as long as no line has named a picture.</summary>
        public Pass ToPass() => picture == null ? null : new Pass(
            picture, blend, alphaTest ?? TestOf(blend), depthTest, isDepthWritten || blend == Blend.Covers, sides,
            light, layout, isRepeated, drift);

        public void Add(TextLine line)
        {
            switch (line.First)
            {
                case "map":
                case "clampmap":
                    picture = line.Path();
                    isRepeated = line.First == "map";
                    break;
                case "blendmode":
                    blend = BlendOf(line);
                    break;
                case "alphafunc":
                    alphaTest = AlphaTestOf(line);
                    break;
                case "depthfunc":
                    depthTest = DepthTestOf(line);
                    break;
                case "depthwrite":
                    isDepthWritten = line.Word() == "1" ? true : throw line.Damage();
                    break;
                case "cull":
                    sides = SidesOf(line);
                    break;
                case "rgbgen":
                    light = LightOf(line);
                    break;
                case "uvgen":
                    layout = LayoutOf(line);
                    break;
                case "uvmod":
                    drift = DriftOf(line);
                    break;
                default:
                    throw line.Damage();
            }
        }

        // Where a picture is mixed or added, nothing is drawn of what is clear.
        private static AlphaTest TestOf(Blend blend) =>
            blend == Blend.Mixes || blend == Blend.Adds ? AlphaTest.AboveZero : AlphaTest.None;

        private static Blend BlendOf(TextLine line) => line.Word() switch
        {
            "none" => Blend.Covers,
            "normal" => Blend.Mixes,
            "add" => Blend.Adds,
            "multiply" => Blend.Multiplies,
            _ => throw line.Damage(),
        };

        private static AlphaTest AlphaTestOf(TextLine line) => line.Word() switch
        {
            "gt0" => AlphaTest.AboveZero,
            "ge128" => AlphaTest.HalfOrMore,
            "lt128" => AlphaTest.BelowHalf,
            _ => throw line.Damage(),
        };

        private static DepthTest DepthTestOf(TextLine line) => line.Word() switch
        {
            "less" => DepthTest.InFront,
            "equal" => DepthTest.Same,
            _ => throw line.Damage(),
        };

        private static Sides SidesOf(TextLine line) => line.Word() switch
        {
            "front" => Sides.Front,
            "back" => Sides.Back,
            "disable" => Sides.Both,
            _ => throw line.Damage(),
        };

        private static PassLight LightOf(TextLine line) => line.Word() switch
        {
            "identity" => PassLight.None,
            "ambient" => PassLight.WithoutLamp,
            "diffusezero" => PassLight.LampAlone,
            _ => throw line.Damage(),
        };

        private static Layout LayoutOf(TextLine line) => line.Word() switch
        {
            "sphere" => Layout.Ball,
            "parabxpos" => Layout.HalfAhead,
            "parabxneg" => Layout.HalfBehind,
            _ => throw line.Damage(),
        };

        private static Vector2 DriftOf(TextLine line)
        {
            line.Require(WORDS_OF_A_DRIFT);
            return line.Words[1] == "scroll"
                ? new Vector2(line.Number(2), line.Number(WORDS_OF_A_DRIFT))
                : throw line.Damage();
        }
    }
}

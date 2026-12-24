using System.Collections.Generic;
using System.Linq;

namespace Overdue.Models
{
    /// <summary>How models with bones are drawn: all alike, whatever is asked for.</summary>
    internal static class BoneLook
    {
        /// <param name="pictures">One for each surface.</param>
        /// <param name="hasColors">Whether the corners have alphas and colours.</param>
        public static Looks Of(IReadOnlyList<string> pictures, bool hasColors) =>
            Looks.Of(pictures.Select(picture => SkinOf(picture, hasColors)).ToArray());

        private static Skin SkinOf(string picture, bool hasColors)
        {
            // It hides what is behind it, also where it is seen through.
            var first = new Pass(
                picture, hasColors ? Blend.Mixes : Blend.Covers, writesDepth: true, light: PassLight.WithoutLamp);
            var second = new Pass(
                picture, Blend.Mixes, writesDepth: false, light: PassLight.Own, takesThingsAlpha: !hasColors);
            return new Skin(new[] { first }, isSorted: false, again: new Skin(new[] { second }, isSorted: true));
        }
    }
}

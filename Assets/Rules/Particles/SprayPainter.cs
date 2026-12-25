using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Particles
{
    /// <summary>Says what is to be seen of the particles of a spray.</summary>
    internal sealed class SprayPainter
    {
        private const float LARGEST = 250f;

        // By at least so much of its alpha the size is divided, or taken times.
        private const float LEAST_TO_GROW = 0.15f;
        private const float LEAST_TO_SHRINK = 0.02f;

        private static readonly Vector4 WHOLE_PICTURE = new Vector4(0f, 0f, 1f, 1f);
        private static readonly Sides LYING = new Sides(-Vector3.UnitY, -Vector3.UnitX);

        // The corners of a picture that is mirrored at the line from its upper left to its lower right one, from there
        // round. A quarter turn begins one further.
        private readonly Vector2[] mirrored =
        {
            new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f),
        };

        private readonly ColorChange change = new ColorChange();

        /// <param name="axes">The ways of the one who looks.</param>
        /// <param name="patches">Gets them.</param>
        public void Show(Spray spray, in Eye eye, in Axes axes, ICollection<Patch> patches)
        {
            if (spray.Paint == null)
            {
                return;
            }

            SprayRow row = spray.Row;
            bool isMirrored = row.Has(SprayBits.HasQuarters | SprayBits.Rolls);
            bool isLying = !isMirrored && row.Has(SprayBits.IsSureUpAndFlat);
            bool isStrip = !isMirrored && !isLying && row.Has(SprayBits.IsStrip);
            Sides sides = isLying ? LYING
                : row.Has(SprayBits.Rolls) ? axes.Sides.TurnedWithTheClock(row.Roll * spray.Age) : axes.Sides;
            for (int index = 0; index < spray.Count; index++)
            {
                Drop drop = spray[index];
                float age = spray.AgeOf(drop);
                Vector3 place = spray.PlaceOf(drop, age);
                float alpha = spray.AlphaOf(drop, age);
                if (alpha <= 0f)
                {
                    continue;
                }

                float size = SizeOf(row, alpha, age);
                Vector4 color = ColorOf(row, alpha, spray.PartsOf(drop));
                if (isStrip)
                {
                    ShowStrip(spray, drop.Start, place, eye.Place, size, color, patches);
                }
                else if (isMirrored)
                {
                    patches.Add(Square.Make(
                        spray.Paint, color, place, sides, size, Mirrored(drop.Quarters), Mirrored(drop.Quarters + 1),
                        Mirrored(drop.Quarters + 2), Mirrored(drop.Quarters - 1), null));
                }
                else
                {
                    patches.Add(Square.Make(spray.Paint, color, place, sides, size, WHOLE_PICTURE, null));
                }
            }
        }

        // One goes on in the way from its start, and is wide to the left of that. Without a way, or seen from its end,
        // there is nothing to be seen.
        private static void ShowStrip(
            Spray spray, Vector3 start, Vector3 place, Vector3 eye, float size, Vector4 color,
            ICollection<Patch> patches)
        {
            if (!Direction.TryMake(place - start, out Vector3 way)
                || !Direction.TryMake(Vector3.Cross(way, place - eye), out Vector3 left))
            {
                return;
            }

            Vector3 end = place + way * (spray.Row.Growth + 1f);
            left *= size;
            patches.Add(new Patch(
                spray.Paint, color, new PatchCorner(place, new Vector2(0f, 0f)),
                new PatchCorner(end, new Vector2(1f, 0f)), new PatchCorner(end + left, new Vector2(1f, 1f)),
                new PatchCorner(place + left, new Vector2(0f, 1f)), null));
        }

        private static float SizeOf(SprayRow row, float alpha, float age)
        {
            float size = row.Has(SprayBits.GrowsAsItFades) ? row.Size / MathF.Max(alpha, LEAST_TO_GROW)
                : row.Has(SprayBits.Shrinks) ? row.Size * MathF.Max(alpha, LEAST_TO_SHRINK)
                : row.Has(SprayBits.Grows) ? row.Growth * age
                : row.Size;
            return MathF.Min(size, LARGEST);
        }

        private Vector4 ColorOf(SprayRow row, float alpha, long parts)
        {
            Vector3 color = row.Has(SprayBits.ChangesColor)
                ? Vector3.Lerp(row.SecondColor, row.Color, change.LeftAfter(parts)) : row.Color;
            return new Vector4(color, row.Has(SprayBits.IsOpaque) ? 1f : alpha);
        }

        // A corner that is so many further round.
        private Vector2 Mirrored(int corner) => mirrored[(corner + mirrored.Length) % mirrored.Length];
    }
}

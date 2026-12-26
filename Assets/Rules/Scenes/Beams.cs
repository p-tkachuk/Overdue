using System.Collections.Generic;
using System.Numerics;
using Overdue.Chance;
using Overdue.Cutscenes;
using Overdue.Levels;
using Overdue.Pictures;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Scenes
{
    /// <summary>The beams of a level, each from somebody to somebody else for its time.</summary>
    internal sealed class Beams
    {
        private readonly List<(IBeam Beam, Entity Source, Entity Target)> all = new List<(IBeam, Entity, Entity)>();
        private readonly Level level;
        private readonly Clock clock;
        private readonly Spots spots;
        private readonly BeamPaints paints;
        private readonly SteadyDice dice;
        private readonly BeamSurroundings around = new BeamSurroundings();

        public Beams(Level level, Clock clock, Spots spots, BeamPaints paints, Dice dice)
        {
            this.level = level;
            this.clock = clock;
            this.spots = spots;
            this.paints = paints;
            this.dice = new SteadyDice(dice);
            around.Random = this.dice.Share;
        }

        /// <summary>Nothing comes of it when one of the three is missing.</summary>
        public void Add(IBeam beam, Entity source, Entity target)
        {
            if (beam != null && level.Has(source) && level.Has(target))
            {
                all.Add((beam, source, target));
            }
        }

        /// <summary>Ends all that start from somebody.</summary>
        public void End(Entity source) => all.RemoveAll(one => one.Source == source);

        /// <summary>One frame, after the eye and everybody is where he is seen.</summary>
        public void Show(Shown shown)
        {
            if (all.Count == 0)
            {
                return;
            }

            dice.Begin(clock.Seconds <= 0f);
            around.Eye = shown.Eye.Place;
            around.Seconds = (float)clock.Now;
            int left = 0;
            for (int at = 0; at < all.Count; at++)
            {
                (IBeam beam, Entity source, Entity target) = all[at];
                if (level.Has(source) && level.Has(target))
                {
                    Show(beam, EndAt(source, beam.SourceSpot), EndAt(target, beam.TargetSpot), shown.Patches);
                    if (beam.Step(clock.Seconds))
                    {
                        all[left++] = (beam, source, target);
                    }
                }
            }

            all.RemoveRange(left, all.Count - left);
        }

        private void Show(IBeam beam, Vector3 source, Vector3 target, List<Patch> patches)
        {
            PatchPaint painted = paints.Of(beam.Picture);
            Picture picture = painted.Picture;
            around.PictureWidth = picture?.Width ?? 0;
            around.PictureHeight = picture?.Height ?? 0;
            Vector3 middle = (source + target) / 2f;
            IReadOnlyList<BeamSquare> squares = beam.Squares(source, target, around);
            for (int at = 0; at < squares.Count; at++)
            {
                BeamSquare square = squares[at];
                patches.Add(new Patch(
                    square.HasPicture ? painted : paints.Plain, new Vector4(square.Color, 1f), CornerOf(square.A),
                    CornerOf(square.B), CornerOf(square.C), CornerOf(square.D), middle));
            }
        }

        private Vector3 EndAt(Entity whose, string spot) =>
            spots.TryFind(whose, spot, out SpotOnModel found) ? found.At(Drawn.StanceOf(whose, clock.Share)).Middle
                : Drawn.PlaceOf(whose, clock.Share);

        private static PatchCorner CornerOf(in BeamCorner corner) =>
            new PatchCorner(corner.Place, corner.InPicture, corner.Alpha);
    }
}

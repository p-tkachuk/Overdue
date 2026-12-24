using System;
using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Collision
{
    /// <summary>Lets a move meet the solids of a body that stands somewhere, or somebody's box.</summary>
    internal sealed class SolidMeeter
    {
        private static readonly Vector3d X = new Vector3d(1, 0, 0);
        private static readonly Vector3d Y = new Vector3d(0, 1, 0);
        private static readonly Vector3d Z = new Vector3d(0, 0, 1);

        private readonly Approach approach;

        /// <param name="mostSides">The most sides that a solid has, with those that are added to a turned one.</param>
        public SolidMeeter(int mostSides)
        {
            approach = new Approach(mostSides);
        }

        /// <param name="obstacles">What stops the move; a solid with none of it is not there.</param>
        /// <param name="owner">Whose body it is; null for the map itself.</param>
        public void Meet(
            BodyShape body, in Stand stand, in Path path, Matter obstacles, Entity owner, ref Outcome outcome)
        {
            Path inBody = path.SeenFrom(stand);
            Path fromPlace = path.CountedFrom(stand.Place);
            int position = 0;
            while (body.FindNext(ref position, inBody, outcome.Until, out SolidShape solid))
            {
                if ((solid.Matter & obstacles) != 0 && AddSides(solid, stand, fromPlace))
                {
                    AddTo(ref outcome, owner, stand.Place, solid.Matter, solid);
                }
            }
        }

        /// <summary>Meets the box of somebody.</summary>
        /// <param name="box">Around his place.</param>
        public void MeetBox(in Bounds box, Entity owner, in Path path, ref Outcome outcome)
        {
            approach.Clear();
            if (AddUprightBox(box.Lowest, box.Highest, path.CountedFrom(owner.Place)))
            {
                AddTo(ref outcome, owner, owner.Place, Matter.Somebody, null);
            }
        }

        // Adds what comes of the solid whose sides have been added.
        private void AddTo(ref Outcome outcome, Entity owner, in Vector3d place, Matter matter, SolidShape solid)
        {
            Encounter encounter = approach.Meet();
            if (encounter == Encounter.BeginsInside)
            {
                outcome.AddBeginning(owner, matter, approach.EndsInside);
            }
            else if (encounter == Encounter.Stops && outcome.AddStop(owner, approach.Time))
            {
                FlatSide side = approach.Side;
                int number = approach.SideNumber;
                // Its own sides are added first. The others have no picture, and neither has a box.
                bool isOwn = solid != null && number < solid.Sides.Length;
                outcome.Name(
                    owner, approach.Time, matter,
                    new FlatSide(side.Normal, side.Distance + Vector3d.Dot(side.Normal, place)),
                    isOwn ? solid.PictureOf(number) : null);
            }
        }

        // False when one of the sides lets the move through.
        private bool AddSides(SolidShape solid, in Stand stand, in Path path)
        {
            approach.Clear();
            foreach (FlatSide side in solid.Sides)
            {
                if (!approach.Add(new FlatSide(stand.Apply(side.Normal), side.Distance), path))
                {
                    return false;
                }
            }

            // A line is in a solid exactly where it is behind all of the solid's own sides.
            return !stand.IsTurned || path.IsLine || AddReach(solid, stand, path);
        }

        // Adds the box that stands upright around a turned solid.
        private bool AddReach(SolidShape solid, in Stand stand, in Path path)
        {
            IReadOnlyList<Vector3d> corners = solid.Corners;
            var lowest = new Vector3d(double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity);
            var highest = lowest * -1;
            for (int index = 0; index < corners.Count; index++)
            {
                Vector3d corner = stand.Apply(corners[index]);
                lowest = new Vector3d(
                    Math.Min(lowest.X, corner.X), Math.Min(lowest.Y, corner.Y), Math.Min(lowest.Z, corner.Z));
                highest = new Vector3d(
                    Math.Max(highest.X, corner.X), Math.Max(highest.Y, corner.Y), Math.Max(highest.Z, corner.Z));
            }

            return AddUprightBox(lowest, highest, path);
        }

        private bool AddUprightBox(in Vector3d lowest, in Vector3d highest, in Path path) =>
            AddUnlessThere(X, highest.X, path) && AddUnlessThere(X * -1, -lowest.X, path)
            && AddUnlessThere(Y, highest.Y, path) && AddUnlessThere(Y * -1, -lowest.Y, path)
            && AddUnlessThere(Z, highest.Z, path) && AddUnlessThere(Z * -1, -lowest.Z, path);

        // A side of the solid itself is better, as it has a picture. But it may lie farther out than the solid reaches.
        private bool AddUnlessThere(in Vector3d normal, double distance, in Path path)
        {
            var side = new FlatSide(normal, distance);
            return approach.HasSideLike(side) || approach.Add(side, path);
        }
    }
}

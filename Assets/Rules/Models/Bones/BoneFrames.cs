using System;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>Moves the places of a model by its bones.</summary>
    internal sealed class BoneFrames : IFrames
    {
        private readonly Skeleton skeleton;
        private readonly BonePlaces followers;

        public BoneFrames(int count, Skeleton skeleton, BonePlaces followers)
        {
            this.skeleton = skeleton;
            this.followers = followers;
            Count = count;
        }

        public int Count { get; }

        public int PlaceCount => followers.Count;

        public void Pose(Moment moment, Span<Vector3> places, Span<Vector3> normals)
        {
            FramePair pair = FramePair.Of(moment, Count);
            int bones = skeleton.Count;
            Span<Transfer> one = bones <= Transfer.MOST_ON_STACK ? stackalloc Transfer[bones] : new Transfer[bones];
            Span<Transfer> other = one;
            skeleton.Stand(pair.One, skeleton.All, one);
            if (!pair.IsSingle)
            {
                other = bones <= Transfer.MOST_ON_STACK ? stackalloc Transfer[bones] : new Transfer[bones];
                skeleton.Stand(pair.Other, skeleton.All, other);
            }

            Place(pair, one, other, places.Slice(0, PlaceCount));
            if (!normals.IsEmpty)
            {
                if (!pair.IsSingle)
                {
                    Transfer.Mix(pair, one, other);
                }

                Turn(one, normals.Slice(0, PlaceCount));
            }
        }

        public Vector3 PlaceAt(int place, Moment moment)
        {
            FramePair pair = FramePair.Of(moment, Count);
            Vector3 inOne = PlaceIn(pair.One, place);
            return pair.IsSingle ? inOne : pair.Mix(inOne, PlaceIn(pair.Other, place));
        }

        public Box BoxOf(int frame)
        {
            if (PlaceCount == 0)
            {
                return default;
            }

            int bones = skeleton.Count;
            Span<Transfer> standing =
                bones <= Transfer.MOST_ON_STACK ? stackalloc Transfer[bones] : new Transfer[bones];
            skeleton.Stand(FramePair.Known(frame, Count), skeleton.All, standing);

            var lowest = new Vector3(float.MaxValue);
            var highest = new Vector3(float.MinValue);
            for (int index = 0; index < followers.Count; index++)
            {
                Vector3 place = standing[followers.Bones[index]].Place(followers.Places[index]).OrOrigin();
                lowest = Vector3.Min(lowest, place);
                highest = Vector3.Max(highest, place);
            }

            return new Box(lowest, highest);
        }

        /// <remarks>
        /// The whole model is always scaled, about its origin. The scale is meant for the file's axes, of which X and Y
        /// are exchanged.
        /// </remarks>
        public Standing Stand(in Stance stance, Moment moment) => new Standing(
            new Vector3(stance.Scale.Y, stance.Scale.X, stance.Scale.Z), Turning.Of(stance.Angles),
            stance.Place + stance.Offset);

        private Vector3 PlaceIn(int frame, int place) =>
            skeleton.Stand(frame, followers.Bones[place]).Place(followers.Places[place]).OrOrigin();

        // Whether a place is too far off is asked in each of the two frames, so they are mixed only afterwards.
        private void Place(in FramePair pair, Span<Transfer> one, Span<Transfer> other, Span<Vector3> places)
        {
            int[] bones = followers.Bones;
            Vector3[] still = followers.Places;
            for (int index = 0; index < places.Length; index++)
            {
                int bone = bones[index];
                Vector3 place = still[index];
                places[index] = pair.Mix(one[bone].Place(place).OrOrigin(), other[bone].Place(place).OrOrigin());
            }
        }

        private void Turn(ReadOnlySpan<Transfer> standing, Span<Vector3> normals)
        {
            int[] bones = followers.Bones;
            Vector3[] still = followers.Normals;
            for (int index = 0; index < normals.Length; index++)
            {
                Vector3 normal = still[index];
                Vector3 turned = standing[bones[index]].Way(normal);
                normals[index] = IsNothing(normal) || !IsNumber(turned) ? Vector3.UnitZ : turned;
            }
        }

        // Those that the file does not have. One that lies between two opposite ones may be nothing too, and stays so.
        private static bool IsNothing(Vector3 normal) => normal.X == 0f && normal.Y == 0f && normal.Z == 0f;

        // Whatever is added to what is no number gives none either.
        private static bool IsNumber(Vector3 normal) => !float.IsNaN(normal.X + normal.Y + normal.Z);
    }
}

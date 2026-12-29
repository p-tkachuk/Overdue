using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Walks
{
    /// <summary>
    /// Where somebody can stand. A step is not a way through the air: it is asked whether the ground at its end holds
    /// him.
    /// </summary>
    internal sealed class Footing
    {
        // So much higher or lower than he stands he can step.
        private const float STEP = 18f;

        // The ground may be so far under each corner of his box.
        private const float DEEPEST = 36f;

        // With something no farther than this under each corner he needs nothing under the middle.
        private const float RIGHT_UNDER = 1f;

        private const int CORNERS = 4;

        private readonly ISpace space;

        public Footing(ISpace space)
        {
            this.space = space;
        }

        /// <summary>Whether he can stand where a step takes him, and at what height.</summary>
        /// <param name="step">Over the ground.</param>
        public Foothold Find(Entity who, Vector2 step, in Obstacles obstacles) =>
            FindAt(who, who.Place + new Vector3(step, 0f), obstacles);

        /// <summary>The same for a place that may be higher or lower than he stands.</summary>
        public Foothold FindAt(Entity who, Vector3 place, in Obstacles obstacles)
        {
            Meeting down = Lower(who, place, obstacles);
            Entity holder = down.BeginsIn ?? down.Entity;
            if (holder != null && Barriers.IsDoor(holder))
            {
                return Foothold.Behind(holder);
            }

            bool isOnSomebody = (down.Matter & Matter.Somebody) != 0;
            return down.BeginsInside || isOnSomebody || !HasGround(who, down.Place, obstacles)
                ? Foothold.NONE
                : Foothold.At(down.Place);
        }

        /// <summary>
        /// Where a step takes him that nothing refuses: down to what is under him, as far as he can step, and into a
        /// wall as high as he is.
        /// </summary>
        /// <param name="step">Over the ground.</param>
        public Vector3 Through(Entity who, Vector2 step, in Obstacles obstacles)
        {
            Vector3 place = who.Place + new Vector3(step, 0f);
            Meeting down = Lower(who, place, obstacles);
            return down.BeginsInside ? place : down.Place;
        }

        /// <summary>
        /// Where he would stand at a place, as high or low as a step can take him; without a floor as low as that.
        /// </summary>
        public Vector3 Under(Entity who, Vector3 place, in Obstacles obstacles) =>
            Lower(who, place, obstacles).Place;

        /// <summary>
        /// Whether he can be set down at a place: with nothing in the way there, and something to stand on.
        /// </summary>
        /// <param name="deepest">How far down that may be.</param>
        public bool TrySetDown(Entity who, Vector3 place, float deepest, in Obstacles obstacles, out Vector3 ground)
        {
            Meeting down = Drop(who, place, place - Vector3.UnitZ * deepest, obstacles);
            ground = down.Place;
            return !down.BeginsInside && down.IsStopped && (down.Matter & Matter.Somebody) == 0;
        }

        /// <summary>
        /// The same also for a place that is so little below a ceiling that he would be in it there. The place itself
        /// has to be in the open, with nothing between it and the ground.
        /// </summary>
        public bool TryLetOut(Entity who, Vector3 place, float deepest, in Obstacles obstacles, out Vector3 ground)
        {
            Meeting down = Drop(who, place, place - Vector3.UnitZ * deepest, obstacles);
            ground = down.Place;
            if (down.BeginsIn != null || down.StaysInside || !down.IsStopped || (down.Matter & Matter.Somebody) != 0)
            {
                return false;
            }

            Vector3 overGround = ground + Vector3.UnitZ * RIGHT_UNDER;
            Meeting line = space.Move(place, overGround, Vector3.Zero, Vector3.Zero, obstacles);
            return !line.BeginsInside && !line.IsStopped;
        }

        /// <summary>
        /// Lets him down at a place from some way above it to as far below, also when there is nothing there to stand
        /// on.
        /// </summary>
        /// <returns>Whether there is room for him above it.</returns>
        public bool TryLower(Entity who, Vector3 place, float way, in Obstacles obstacles, out Vector3 ground)
        {
            Vector3 up = Vector3.UnitZ * way;
            Meeting down = Drop(who, place + up, place - up, obstacles);
            ground = down.Place;
            return !down.BeginsInside;
        }

        /// <summary>
        /// Lets him down from a place to whatever is under it, also out of what he is in there, such as a ceiling right
        /// above him.
        /// </summary>
        /// <param name="deepest">How far down that may be.</param>
        /// <returns>The place itself when there is nothing.</returns>
        public Vector3 LetDown(Entity who, Vector3 place, float deepest, in Obstacles obstacles)
        {
            Meeting down = Drop(who, place, place - Vector3.UnitZ * deepest, obstacles);
            return down.IsStopped && !down.StaysInside ? down.Place : place;
        }

        /// <summary>Whether nothing is in his way when he is at a place.</summary>
        public bool HasRoom(Entity who, Vector3 place, in Obstacles obstacles) =>
            !Drop(who, place, place, obstacles).BeginsInside;

        // Lets his box down at a place from as high as he can step.
        private Meeting Lower(Entity who, Vector3 place, in Obstacles obstacles)
        {
            Vector3 low = place - Vector3.UnitZ * STEP;
            Meeting down = Drop(who, place + Vector3.UnitZ * STEP, low, obstacles);

            // There may be a ceiling too low for a step up, but not for him.
            return down.BeginsInside ? Drop(who, place, low, obstacles) : down;
        }

        // Lets a plumb line down from each lower corner of his box, and from the middle where that is needed.
        private bool HasGround(Entity who, Vector3 place, in Obstacles obstacles)
        {
            bool isRightUnder = true;
            for (int corner = 0; corner < CORNERS; corner++)
            {
                float x = (corner & 1) == 0 ? who.Lowest.X : who.Highest.X;
                float y = (corner & 2) == 0 ? who.Lowest.Y : who.Highest.Y;
                Meeting line = Plumb(place + new Vector3(x, y, who.Lowest.Z), obstacles);
                if (!line.IsStopped)
                {
                    return false;
                }

                isRightUnder &= line.Share * DEEPEST <= RIGHT_UNDER;
            }

            Vector2 middle = (Yaws.Ground(who.Lowest) + Yaws.Ground(who.Highest)) / 2f;
            return isRightUnder || Plumb(place + new Vector3(middle, who.Lowest.Z), obstacles).IsStopped;
        }

        private Meeting Plumb(Vector3 from, in Obstacles obstacles) =>
            space.Move(from, from - Vector3.UnitZ * DEEPEST, Vector3.Zero, Vector3.Zero, obstacles);

        private Meeting Drop(Entity who, Vector3 from, Vector3 to, in Obstacles obstacles) =>
            space.Move(from, to, who.Lowest, who.Highest, obstacles);
    }
}

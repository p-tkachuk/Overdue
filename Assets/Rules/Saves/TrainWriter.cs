using System;
using System.Numerics;
using Overdue.Basics;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// Writes what the trains of a level do: to which corner they go, or for how long they wait at one.
    /// </summary>
    internal sealed class TrainWriter
    {
        private readonly TrainCorners corners;

        public TrainWriter(TrainCorners corners)
        {
            this.corners = corners;
        }

        /// <param name="change">Of a train, with a <see cref="Entity.Mover"/>.</param>
        /// <param name="tick">The one that the level is in.</param>
        public void Write(EntityChange change, long tick)
        {
            if (!HasChanged(change))
            {
                return;
            }

            // Who reads the save sets it going again.
            change.Numbers.Three(EntityPlaces.VELOCITY, Vector3.Zero);
            change.Numbers.Three(EntityPlaces.TURNING, Vector3.Zero);
            Motion now = change.Now.Mover;
            Entity stands = CornerOfWait(change);
            bool goes = false;
            if (now.Corner == null)
            {
                WriteCorners(change, now.StaysOn, null, string.Empty, null);
                change.PlanNothing();
            }
            else if (stands != null)
            {
                WriteCorners(change, true, stands, now.Corner.Words.Find(WordKeys.NAME), null);
                change.Plan(now.Due, Deeds.TRAIN_LEAVES);
            }
            else
            {
                goes = now.IsOn;
                WriteCorners(
                    change, goes, now.Corner, now.Corner.Words.Find(WordKeys.TARGET), now.HasFired ? null : now.Corner);
                change.Numbers.Number(EntityPlaces.WAIT_AT_CORNER, WaitAt(now.Corner, now.StaysOn));
                WriteWay(change, tick);
            }

            HumWriter.WriteOfWay(change, goes);
        }

        private static bool HasChanged(EntityChange change)
        {
            Motion now = change.Now.Mover;
            Motion was = change.Was.Mover;
            return now.IsOn != was.IsOn || now.Corner != was.Corner || now.Due != was.Due
                || now.HasFired != was.HasFired || now.StaysOn != was.StaysOn || change.Now.Place != change.Was.Place;
        }

        // The corner at which a train waits to go on; null for one that does not.
        private Entity CornerOfWait(EntityChange change)
        {
            Motion now = change.Now.Mover;
            return now.Corner != null && now.IsOn && now.Due != 0 && !now.HasFired
                ? corners.At(LowestOf(change.Now)) : null;
        }

        // The game has whatever comes by itself to the last corner of its way stay there, and what was called there not
        // wait.
        private static float WaitAt(Entity corner, bool isCalled)
        {
            if (corner.Words.Find(WordKeys.TARGET).Length == 0)
            {
                return isCalled ? 0f : TrainMaker.STAYS;
            }

            return (float)LeadingNumber.Of(corner.Words.Find(WordKeys.WAIT));
        }

        private static void WriteWay(EntityChange change, long tick)
        {
            Entity train = change.Now;
            Motion now = train.Mover;
            if (!now.IsOn)
            {
                change.PlanNothing();
                return;
            }

            change.Plan(Math.Max(tick + 1, now.Due), Deeds.GOES_ON);
            Vector3 direction = change.PlanWay(now.Corner.Place - train.Lowest, Deeds.TRAIN_IS_THERE);
            if (TrainCorners.IsAt(now.Corner, LowestOf(train)))
            {
                // Without a speed it would be read as one that waits there.
                change.Numbers.Three(EntityPlaces.VELOCITY, direction);
            }
        }

        /// <param name="leftFor">Null for none, as is <paramref name="notTouched"/>.</param>
        /// <param name="next">The name of the corner after that one.</param>
        private static void WriteCorners(
            EntityChange change, bool isSetGoing, Entity leftFor, string next, Entity notTouched)
        {
            Draft numbers = change.Numbers;
            numbers.Bits(EntityPlaces.FLAGS, FlagBits.TRAIN_IS_SET_GOING, isSetGoing);
            numbers.Whole(EntityPlaces.LEFT_FOR, leftFor?.Number ?? EntityBits.NOBODY);
            numbers.Whole(EntityPlaces.NOT_TOUCHED, notTouched?.Number ?? EntityBits.NOBODY);
            numbers.Field(EntityPlaces.TARGET, EntityPlaces.WORD_SIZE, next);
        }

        // It is the lowest corner of a train's box that comes to a corner of the way.
        private static Vector3 LowestOf(Entity train) => train.Place + train.Lowest;
    }
}

using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// Writes what doors, buttons and lifts do, which go or turn to and fro between two ends. A save has far more about
    /// a way than the level: the rest of it is worked out anew here.
    /// </summary>
    internal static class WayWriter
    {
        private const float TICKS_A_SECOND = 10f;

        private static readonly IReadOnlyDictionary<string, Ways> WAYS = new Dictionary<string, Ways>
        {
            [Classes.DOOR] = new Ways(Deeds.DOOR_RETURNS, Deeds.GOES_ON,
                new End(EntityPlaces.SECOND_END, Deeds.DOOR_IS_AWAY),
                new End(EntityPlaces.FIRST_END, Deeds.DOOR_IS_HOME)),
            [Classes.BUTTON] = new Ways(Deeds.BUTTON_RETURNS, Deeds.GOES_ON,
                new End(EntityPlaces.SECOND_END, Deeds.BUTTON_IS_AWAY),
                new End(EntityPlaces.FIRST_END, Deeds.BUTTON_IS_HOME)),
            [Classes.LIFT] = new Ways(Deeds.LIFT_RETURNS, Deeds.LIFT_GOES_ON,
                new End(EntityPlaces.FIRST_END, Deeds.LIFT_IS_AWAY),
                new End(EntityPlaces.SECOND_END, Deeds.LIFT_IS_HOME)),

            // Here the ends are angles. How it goes on is worked out by the class for it.
            [Classes.TURNING_DOOR] = new Ways(Deeds.DOOR_RETURNS, Deeds.DOOR_TURNS_ON,
                new End(EntityPlaces.AWAY_ANGLES, Deeds.DOOR_IS_AWAY),
                new End(EntityPlaces.HOME_ANGLES, Deeds.DOOR_IS_HOME)),
        };

        /// <summary>Whether a class is one of these.</summary>
        public static bool Knows(string name) => WAYS.ContainsKey(name);

        /// <param name="change">Of one of these classes, with a <see cref="Entity.Mover"/>.</param>
        /// <param name="tick">The one that the level is in.</param>
        public static void Write(EntityChange change, long tick)
        {
            if (!HasChanged(change))
            {
                return;
            }

            Motion now = change.Now.Mover;
            Ways ways = WAYS[change.Class];
            Draft numbers = change.Numbers;
            numbers.Whole(EntityPlaces.STAGE, SavedNames.NumberOf(now.Stage));

            // Who reads the save sets these going again, but for the two below.
            numbers.Three(EntityPlaces.VELOCITY, Vector3.Zero);
            numbers.Three(EntityPlaces.TURNING, Vector3.Zero);
            bool isOnWay = MoverMaker.IsOnWay(now.Stage);
            End end = now.Stage == Stage.Leaving ? ways.Away : ways.Home;
            if (change.Class == Classes.TURNING_DOOR)
            {
                numbers.Three(EntityPlaces.AWAY_ANGLES, now.AwayAngles);
            }

            if (!isOnWay)
            {
                change.Plan(now.Stage == Stage.Away ? now.Due : 0, ways.Returns);
            }
            else if (change.Class == Classes.TURNING_DOOR)
            {
                Vector3 angles = now.Stage == Stage.Leaving ? now.AwayAngles : change.Saved.Three(end.At);
                TurnWriter.Write(change, angles - change.Now.Angles, tick);
                numbers.Whole(EntityPlaces.DEED_AT_END, end.Deed);
            }
            else
            {
                change.Plan(tick + 1, ways.GoesOn);
                Vector3 direction = change.PlanWay(change.Saved.Three(end.At), end.Deed);
                if (change.Class == Classes.LIFT)
                {
                    WriteSpeed(change, direction);
                }
            }

            HumWriter.WriteOfWay(change, isOnWay);
        }

        private static bool HasChanged(EntityChange change)
        {
            Motion now = change.Now.Mover;
            Motion was = change.Was.Mover;
            return now.Stage != was.Stage || change.IsElsewhere
                || (now.Stage == Stage.Away && now.Due != was.Due)
                || (change.Class == Classes.TURNING_DOOR && now.AwayAngles != was.AwayAngles)
                || (change.Class == Classes.LIFT && MoverMaker.IsOnWay(now.Stage) && now.Step != was.Step);
        }

        // A lift goes on as fast as it went, and gets slower in time.
        private static void WriteSpeed(EntityChange change, Vector3 direction)
        {
            Draft numbers = change.Numbers;
            float step = change.Now.Mover.Step;
            float speed = change.Saved.Numbers.Number(EntityPlaces.SPEED);
            float slowsBy = change.Saved.Numbers.Number(EntityPlaces.SLOWS_BY);
            numbers.Number(EntityPlaces.STEP, step);
            numbers.Number(EntityPlaces.SPEED_AGAIN, speed);
            numbers.Number(EntityPlaces.NOTHING_ON_WAY, 0f);
            numbers.Three(EntityPlaces.VELOCITY, direction * step * TICKS_A_SECOND);
            numbers.Number(EntityPlaces.HALTS_WITHIN, (speed / slowsBy + 1f) * speed / 2f);
        }

        /// <summary>What a class has in a save for its way out and its way home.</summary>
        private sealed class Ways
        {
            public Ways(int returns, int goesOn, End away, End home)
            {
                Returns = returns;
                GoesOn = goesOn;
                Away = away;
                Home = home;
            }

            /// <summary>The deed for when it has been away long enough.</summary>
            public int Returns { get; }

            /// <summary>The deed for each tick on its way.</summary>
            public int GoesOn { get; }

            public End Away { get; }

            public End Home { get; }
        }

        private readonly struct End
        {
            public End(int at, int deed)
            {
                At = at;
                Deed = deed;
            }

            /// <summary>Where the block has it.</summary>
            public int At { get; }

            /// <summary>What is done there.</summary>
            public int Deed { get; }
        }
    }
}

using System;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>Has people do what they were sent for: to go to a place and turn there, or after somebody.</summary>
    internal sealed class Errands
    {
        // His own box counts as so many times as large when he goes to touch somebody.
        private const float LARGER = 1.5f;

        // For ten seconds he may be held up. Then he is put there, so that whoever waits for him goes on.
        private const int LONGEST = 100;

        private readonly Level level;
        private readonly Notebook notebook;
        private readonly Walking walking;
        private readonly Ways ways;
        private readonly WayWalking wayWalking;
        private readonly Rescue rescue;

        public Errands(
            Level level, Notebook notebook, Walking walking, Ways ways, WayWalking wayWalking, Rescue rescue)
        {
            this.level = level;
            this.notebook = notebook;
            this.walking = walking;
            this.ways = ways;
            this.wayWalking = wayWalking;
            this.rescue = rescue;
        }

        /// <summary>Gives him an errand in place of the one that he has. He sets out in his next tick for it.</summary>
        public void Give(Entity who, Errand errand)
        {
            who.Walk.Errand = errand;
            ways.Leave(who);
            notebook.Of(who).IsSettingOut = true;
        }

        /// <summary>A tick of his errand. Anything can have happened to him after that.</summary>
        /// <param name="step">His last step; nothing when he begins from rest.</param>
        public void GoOn(Entity who, Vector2 step)
        {
            Errand errand = who.Walk.Errand;
            if (errand.After != null)
            {
                if (level.Find(errand.After.Number) != errand.After)
                {
                    End(who);
                    return;
                }

                errand.Place = errand.After.Place;
            }

            if (errand.IsThere)
            {
                TurnThere(who, errand);
                return;
            }

            bool setsOut = notebook.Of(who).IsSettingOut;
            if (setsOut)
            {
                SetOut(who, errand);

                // Who was walking already goes on as fast, and straight there.
                step = Yaws.DirectionOf(who.Angles.Y) * step.Length();
            }

            if (errand.After != null)
            {
                GoAfter(who, step, errand);
            }
            else
            {
                GoTo(who, step, errand, setsOut);
            }
        }

        /// <summary>
        /// The player walks him meanwhile, and his errand waits. When it goes on he sets out from where he is then,
        /// also when he had come there already and only turned.
        /// </summary>
        public void Rest(Entity who)
        {
            Notes notes = notebook.Of(who);
            Errand errand = who.Walk.Errand;
            if (errand != null && !notes.IsSettingOut)
            {
                ways.Leave(who);
                errand.IsThere = false;
                notes.IsSettingOut = true;
            }
        }

        /// <summary>His errand is over, wherever he is, and counts as done.</summary>
        public void Finish(Entity who)
        {
            End(who);
            who.Walk.Finished++;
        }

        private void SetOut(Entity who, Errand errand)
        {
            Notes notes = notebook.Of(who);
            notes.IsSettingOut = false;
            notes.ForgetGoal();
            who.Walk.Refused = 0;
            if (who == level.Leader)
            {
                // A dialog that had him play something may have let go of him without ending that, and he would slide.
                who.Animation.Clear();
            }

            Turns.FaceAtOnce(who, errand.Place);
        }

        private void GoAfter(Entity who, Vector2 step, Errand errand)
        {
            GoOver(who, step, errand, Vector2.Distance(Yaws.Ground(who.Place), Yaws.Ground(errand.Place)));
            if (who.Walk?.Errand == errand && Touches(who, errand.After))
            {
                Finish(who);
            }
        }

        private void GoTo(Entity who, Vector2 step, Errand errand, bool setsOut)
        {
            float left = Vector2.Distance(Yaws.Ground(who.Place), Yaws.Ground(errand.Place));
            bool isThere = left < Math.Max(errand.Reach, Pace.Of(who, errand.IsRunning).Longest);
            if (setsOut && !isThere)
            {
                ways.SetOut(who);
            }

            Way way = ways.Of(who);
            if (way != null)
            {
                GoAlong(who, way, errand);
            }
            else if (isThere)
            {
                if (errand.IsExact)
                {
                    who.MoveTo(new Vector3(Yaws.Ground(errand.Place), who.Place.Z), who.Angles);
                }

                Arrive(who, errand);
            }
            else
            {
                GoOver(who, step, errand, left);
            }
        }

        // Nothing may keep him from the place for good, or from the one after whom he goes.
        private void GoOver(Entity who, Vector2 step, Errand errand, float left)
        {
            Delay delay = notebook.Of(who).Delay;
            if (!delay.IsTooLong(left, LONGEST))
            {
                if (walking.Go(who, step, Goal.Of(errand)))
                {
                    delay.Count();
                }
            }
            else if (errand.After != null)
            {
                walking.TryPutAt(who, Goal.Of(errand));
            }
            else
            {
                rescue.PutJustAt(who, errand.Place);
                Arrive(who, errand);
            }
        }

        // The end of the way is as good as the place itself.
        private void GoAlong(Entity who, Way way, Errand errand)
        {
            notebook.Of(who).WentIn = level.Ticks;
            wayWalking.Go(who, way, errand.IsRunning);
            if (way.IsOver && ways.IsOn(who, way))
            {
                ways.Leave(who);
                Arrive(who, errand);
            }
        }

        private void Arrive(Entity who, Errand errand)
        {
            errand.IsThere = true;
            TurnThere(who, errand);
        }

        private void TurnThere(Entity who, Errand errand)
        {
            if (errand.Yaw != null)
            {
                notebook.Of(who).WentIn = level.Ticks;
            }

            if (errand.Yaw == null || Turns.Toward(who, errand.Yaw.Value))
            {
                Finish(who);
            }
        }

        // What he did before goes on from here.
        private void End(Entity who)
        {
            who.Walk.Errand = null;
            who.Walk.Refused = 0;
            ways.Leave(who);
            notebook.Of(who).ForgetGoal();
        }

        private static bool Touches(Entity who, Entity other)
        {
            Vector3 lowest = who.Place + who.Lowest * LARGER;
            Vector3 highest = who.Place + who.Highest * LARGER;
            Vector3 from = other.Place + other.Lowest;
            Vector3 to = other.Place + other.Highest;
            return lowest.X <= to.X && highest.X >= from.X && lowest.Y <= to.Y && highest.Y >= from.Y
                && lowest.Z <= to.Z && highest.Z >= from.Z;
        }
    }
}

using System.Collections.Generic;
using System.Numerics;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Walks;

namespace Overdue.Talks
{
    /// <summary>
    /// What those do from tick to tick who talk or have just talked: they turn to each other and stand, look after the
    /// other one, and turn back.
    /// </summary>
    internal sealed class TalkTicks : ITalksRun
    {
        // So many units away somebody is still looked after.
        private const float FARTHEST_WATCHED = 128f;

        private readonly Level level;
        private readonly IWalksRun walks;
        private readonly Holds holds;

        public TalkTicks(Level level, IWalksRun walks, Holds holds)
        {
            this.level = level;
            this.walks = walks;
            this.holds = holds;
        }

        /// <inheritdoc/>
        public void Tick()
        {
            // By index, as going through them in another way makes garbage. Nothing here adds or removes any.
            IReadOnlyList<Entity> all = level.Entities;
            for (int index = 0; index < all.Count; index++)
            {
                Entity who = all[index];
                if (IsThePlayers(who))
                {
                    who.LetGo(Driver.Talk);
                }
                else if (who.Talk != null && who.Driver <= Driver.Talk)
                {
                    GoOn(who, who.Talk);
                }
            }
        }

        // A leader of whom another window has let go is walked by the player, whoever talks to him.
        private bool IsThePlayers(Entity who) => who == level.Leader && holds.Of(Things.Leader) == Holder.Walking;

        // The first that he has to do is done, and the rest waits for it.
        private void GoOn(Entity who, TalkState talk)
        {
            if (talk.IsTalking)
            {
                Hold(who);
                Stand(who, talk);
            }
            else if (People.Waits(who))
            {
                who.LetGo(Driver.Talk);
            }
            else if (talk.TurnsBack)
            {
                Hold(who);
                TurnBack(who);
            }
            else if (talk.WatchesUntil != 0 && !People.HasErrand(who))
            {
                Hold(who);
                Watch(who, talk);
            }
            else
            {
                who.LetGo(Driver.Talk);
            }
        }

        // What Walks has for him waits. A leader for whom it has nothing is not taken, as he would not fall then; that
        // the player does not walk him is for the holds.
        private void Hold(Entity who)
        {
            if (who == level.Leader && !People.Waits(who) && !People.HasErrand(who) && !People.HasWay(who))
            {
                who.LetGo(Driver.Talk);
                return;
            }

            who.Take(Driver.Talk);
            who.Velocity = Vector3.Zero;
        }

        private void Stand(Entity who, TalkState talk)
        {
            if (who.Walk?.TurnsTo != null)
            {
                // The turn of a wait becomes one to the other, if it is not made yet.
                talk.Turns |= !Yaws.IsSame(who.Walk.TurnsTo.Value, who.Angles.Y);
                who.Walk.TurnsTo = null;
            }

            if (talk.Turns)
            {
                talk.Turns = IsThere(talk.With) && !TurnTo(who, talk.With);
            }
        }

        private void Watch(Entity who, TalkState talk)
        {
            if (level.Ticks > talk.WatchesUntil || !IsThere(talk.With)
                || Vector3.Distance(who.Place, talk.With.Place) > FARTHEST_WATCHED)
            {
                talk.WatchesUntil = 0;
                talk.TurnsBack = true;
                return;
            }

            TurnTo(who, talk.With);
        }

        private void TurnBack(Entity who)
        {
            if (!walks.Turn(who, who.HomeYaw))
            {
                return;
            }

            who.Talk = null;
            who.LetGo(Driver.Talk);
            if (People.HasWay(who))
            {
                // Else he would walk on in what he played as he talked.
                who.Animation.Clear();
            }
        }

        private bool TurnTo(Entity who, Entity other) => walks.Turn(who, Yaws.Toward(who, other));

        private bool IsThere(Entity other) => other != null && level.Find(other.Number) == other;
    }
}

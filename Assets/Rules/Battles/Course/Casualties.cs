using System.Linq;
using Overdue.Settings;

namespace Overdue.Battles
{
    /// <summary>Those who die in a battle or are taken out of it, and what becomes of them.</summary>
    internal sealed class Casualties
    {
        private const string FALLS = "event_monsterdie_start", GONE = "event_monsterdie_finish";
        private const string ENEMY_FELL = "event_monsterdie", ANY_ENEMY_FELL = "event_globalmonsterdie";
        private const string FRIEND_FELL = "event_partydie";

        private readonly CourseState state;
        private readonly Decision decision;
        private readonly WaitingTurns waiting;
        private readonly IDeeds deeds;
        private readonly IBattleSpells spells;
        private readonly IStage stage;
        private readonly IFighters fighters;
        private readonly Choices choices;

        // Whether the time stands still because the battle seemed to be decided.
        private bool hasStopped;

        public Casualties(
            CourseState state, Decision decision, WaitingTurns waiting, IDeeds deeds, IBattleSpells spells,
            IStage stage, IFighters fighters, Choices choices)
        {
            this.state = state;
            this.decision = decision;
            this.waiting = waiting;
            this.deeds = deeds;
            this.spells = spells;
            this.stage = stage;
            this.fighters = fighters;
            this.choices = choices;
        }

        /// <summary>Another battle begins.</summary>
        public void Begin() => hasStopped = false;

        /// <summary>
        /// Looks for those who have died and has them fall. The time is stopped when the battle seems to be decided, so
        /// that nobody begins anything while the last one falls. That stop stays, unless <see cref="LookAgain"/> takes it
        /// away.
        /// </summary>
        public void Look()
        {
            // Entries can let people leave and others come meanwhile.
            foreach (Fighter one in state.Battle.Fighters.ToArray())
            {
                if (one.IsDead && !one.HasFallen && state.Battle.Fighters.Contains(one))
                {
                    Fall(one);
                    if (state.IsOver)
                    {
                        return;
                    }
                }
            }

            // In the game each look adds a stop. One that is to be taken away has to be alone.
            if (decision.SeemsMade() && !(choices.MendsBattles && hasStopped && state.Battle.IsStill))
            {
                hasStopped = true;
                state.StopTime();
            }
        }

        /// <summary>
        /// Lets the time go on if the battle does not seem to be decided any more, as somebody has come or lives again.
        /// In the game it stands still for ever then.
        /// </summary>
        public void LookAgain()
        {
            if (hasStopped && choices.MendsBattles && !decision.SeemsMade())
            {
                hasStopped = false;
                state.LetTimeGoOn();
            }
        }

        /// <summary>One of the others leaves the battle as if he had died.</summary>
        public void Remove(Fighter who)
        {
            if (!Part(who))
            {
                return;
            }

            Spot spot = who.Spot;
            stage.Remove(who);
            Leave(who);
            if (state.TellAndGoOn(spot?.Block, GONE))
            {
                who.Member.Health = 0f;
            }
        }

        private void Fall(Fighter who)
        {
            if (!state.TellAndGoOn(who.Spot?.Block, FALLS))
            {
                return;
            }

            who.HasFallen = true;
            decision.BeginFall(who);
            waiting.Drop(who);
            deeds.Fall(who, state.Later(() => EndFall(who)));
            if (!state.IsOver && Decision.IsBoss(who) && !Decision.DiesAsOthersDo(who))
            {
                state.Battle.Bosses--;
            }
        }

        // His fall has been shown. He can have left the battle meanwhile.
        private void EndFall(Fighter who)
        {
            if (!state.Battle.Fighters.Contains(who))
            {
                return;
            }

            if (Decision.IsBoss(who) && Decision.DiesAsOthersDo(who))
            {
                state.Battle.Bosses--;
            }

            if (!Part(who))
            {
                return;
            }

            Spot spot = who.Spot;
            if (!stage.LeaveDead(who))
            {
                Leave(who);
            }

            if (state.TellAndGoOn(spot?.Block, GONE))
            {
                decision.EndFall(who);
            }
        }

        /// <summary>
        /// All that comes before somebody is taken away: his entries, what he leaves, and that his turns are off.
        /// </summary>
        /// <returns>Whether the battle still goes on.</returns>
        private bool Part(Fighter who)
        {
            if (who.IsFriend)
            {
                if (!state.TellAndGoOn(who.Spot?.Block, FRIEND_FELL))
                {
                    return false;
                }
            }
            else
            {
                if (!state.TellAndGoOn(who.Spot?.Block, ENEMY_FELL)
                    || !state.TellAndGoOn(state.Battle.Layout.Arena, ANY_ENEMY_FELL))
                {
                    return false;
                }

                // Nothing is to be had of one who lives, be it that he got health while he fell.
                if (who.IsDead)
                {
                    fighters.Reward(state.Story, state.Battle, who);
                }
            }

            waiting.Drop(who);
            spells.Hide(who);
            return true;
        }

        private void Leave(Fighter who)
        {
            state.Battle.Fighters.Remove(who);
            who.Spot = null;
        }
    }
}

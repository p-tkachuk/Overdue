using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Scenes;
using Overdue.Walks;

namespace Overdue.Battles
{
    /// <summary>
    /// The bodies of those who fight. All that belongs to one battle is in <see cref="BattleBodies"/>; this has the
    /// battle that there is, and passes over whoever has no body, or no spot where he would need one.
    /// </summary>
    public sealed class BattleStage : IStage
    {
        private readonly BodyMakers makers;

        // Null while there is no battle.
        private BattleBodies bodies;

        /// <param name="log">Gets a line for each body, armour or weapon that is not to be had.</param>
        public BattleStage(
            ILevels levels, IKinds kinds, IGameRecords records, IThings things, IHands hands, Action<string> log) =>
            makers = new BodyMakers(levels, kinds, records, things, hands, log);

        public void Begin(Battle battle, IWalksRun walks)
        {
            // It can be in the middle of a tick, which must not go on then.
            bodies?.Forget();
            bodies = new BattleBodies(battle, walks, makers);
        }

        public bool Bring(Fighter who) => bodies != null && bodies.Bring(who);

        public void Arm(Fighter who)
        {
            if (HasBody(who))
            {
                bodies.Arm(who);
            }
        }

        public void Arrive(Fighter who, Action then)
        {
            if (HasBodyAndSpot(who))
            {
                bodies.Arrive(who, then);
            }
            else
            {
                then();
            }
        }

        public void Step(Fighter who, Action then)
        {
            if (HasBodyAndSpot(who))
            {
                bodies.Step(who, then);
            }
            else
            {
                then();
            }
        }

        public void GoBack(Fighter who)
        {
            if (HasBodyAndSpot(who))
            {
                bodies.GoBack(who);
            }
        }

        public void Settle(IReadOnlyList<Fighter> them) => bodies?.Settle(them.Where(HasBodyAndSpot).ToList());

        public bool LeaveDead(Fighter who) => HasBody(who) && bodies.LeaveDead(who);

        public void Raise(Fighter who)
        {
            if (HasBody(who))
            {
                bodies.Raise(who);
            }
        }

        public void Remove(Fighter who)
        {
            if (HasBody(who))
            {
                bodies.Remove(who);
            }
        }

        public void Tick() => bodies?.Tick();

        public void End()
        {
            bodies?.End();
            bodies = null;
        }

        private bool HasBody(Fighter who) => bodies != null && who.Body != null;

        private bool HasBodyAndSpot(Fighter who) => HasBody(who) && who.Spot != null;
    }
}

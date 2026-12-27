using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Walks;

namespace Overdue.Battles
{
    /// <summary>
    /// The bodies of one battle, from the first that is brought to the end. Whoever is handed in has a body, and a spot
    /// where one is needed.
    /// </summary>
    internal sealed class BattleBodies
    {
        // How those stand who are no members of the party: as if ready to jump.
        private const string READY = "atakamb_a";

        private readonly Battle battle;
        private readonly Level level;
        private readonly IWalksRun walks;
        private readonly BodyGround ground;
        private readonly BodyFinder finder;
        private readonly BodyDress dress;
        private readonly BodyWays ways;
        private readonly BodySender sender;

        public BattleBodies(Battle battle, IWalksRun walks, BodyMakers makers)
        {
            this.battle = battle;
            this.walks = walks;
            level = battle.Level;
            ground = new BodyGround(level);
            finder = new BodyFinder(battle, walks, makers, ground);
            dress = new BodyDress(level, makers);
            ways = new BodyWays(walks);
            sender = new BodySender(battle, ways, ground);
        }

        /// <param name="who">He need not have anything yet.</param>
        public bool Bring(Fighter who) => finder.TryBring(who);

        public void Arm(Fighter who)
        {
            Entity body = who.Body;
            StopWalking(body);

            // What the opening has a companion play or say goes on.
            if (battle.Phase == Phase.Fighting || !level.Companions.Any(one => one == body))
            {
                body.Talk = null;
                body.LetGo(Driver.Talk);
                body.Animation.Clear();
            }

            if (BodyWords.IsOfParty(who))
            {
                dress.PutOn(who);
            }
            else
            {
                body.Animation.Own = READY;
            }
        }

        public void Arrive(Fighter who, Action then) => sender.Arrive(who, then);

        public void Step(Fighter who, Action then) => sender.Step(who, then);

        public void GoBack(Fighter who)
        {
            if (!who.IsDead && !BodyWords.IsRooted(who))
            {
                Vector3 spot = who.Spot.Place;
                who.Body.MoveTo(new Vector3(spot.X, spot.Y, who.Body.Place.Z), who.Body.Angles);
            }
        }

        public void Settle(IReadOnlyList<Fighter> them)
        {
            foreach (Fighter who in them)
            {
                who.Body.MoveTo(who.Spot.Place, who.Body.Angles);
                who.Body.Animation.Clear();
            }

            // Not before all have left their old spots, or one would land on the head of another.
            foreach (Fighter who in them)
            {
                who.Body.MoveTo(ground.Under(who.Body, who.Body.Place), who.Body.Angles);
            }
        }

        public bool LeaveDead(Fighter who)
        {
            if (BodyWords.IsOfParty(who) || BodyWords.Stays(who))
            {
                who.Body.Stops = Stops.Nothing;
                return true;
            }

            ways.End(who);
            level.Remove(who.Body);
            return false;
        }

        public void Raise(Fighter who) => who.Body.Stops = Stops.Box;

        public void Remove(Fighter who)
        {
            ways.End(who);
            if (BodyWords.IsOfParty(who))
            {
                MakeAsBefore(who);
            }
            else
            {
                level.Remove(who.Body);
            }
        }

        public void Tick() => ways.Tick();

        /// <summary>Another battle begins: nobody goes on, and all stay as they are.</summary>
        public void Forget() => ways.EndAll();

        public void End()
        {
            ways.EndAll();
            foreach (Fighter who in battle.Fighters.Where(one => one.Body != null))
            {
                if (BodyWords.IsOfParty(who))
                {
                    MakeAsBefore(who);
                }
                else if (BodyWords.Stays(who))
                {
                    LeaveInLevel(who);
                }
                else
                {
                    level.Remove(who.Body);
                }
            }

            foreach (Spot spot in battle.Spots)
            {
                level.Remove(spot.Entity);
            }
        }

        // One who follows and the one he follows may be seen through. That ends with it.
        private void StopWalking(Entity body)
        {
            Entity followed = body.Walk?.Follows;
            walks.Stop(body);
            if (followed != null)
            {
                ShowWhole(body);
                ShowWhole(followed);
            }
        }

        private static void ShowWhole(Entity body)
        {
            body.Look.Blend = Blend.Covers;
            body.Look.Alpha = 1f;
        }

        // One of the party goes on in the level as if there had been no battle.
        private void MakeAsBefore(Fighter who)
        {
            dress.TakeOff(who);
            who.Body.Look.Scale = Vector3.One;
            who.Body.Animation.Clear();
            who.Body.Stops = Stops.Box;
            LetGo(who.Body);
        }

        // From now on one who was drawn beside his place stands where he is seen.
        private void LeaveInLevel(Fighter who)
        {
            Entity body = who.Body;
            if (BodyWords.IsRooted(who))
            {
                body.PutAt(body.Place + body.Look.Offset, body.Angles);
                body.Look.Offset = Vector3.Zero;
            }

            LetGo(body);
        }

        private void LetGo(Entity body)
        {
            walks.Stop(body);
            body.LetGo(Driver.Battle);
        }
    }
}

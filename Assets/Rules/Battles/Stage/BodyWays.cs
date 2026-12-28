using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;
using Overdue.Walks;

namespace Overdue.Battles
{
    /// <summary>
    /// Those who are on their way to a spot. The walkers of the level take them there; this asks for each of their
    /// ticks, and tells whoever waits when they are there.
    /// </summary>
    internal sealed class BodyWays
    {
        private const float REACH = 16f;

        private readonly IWalksRun walks;

        // One for each at most, in the order in which they were sent.
        private readonly List<BodyWay> all = new List<BodyWay>();

        public BodyWays(IWalksRun walks) => this.walks = walks;

        /// <summary>Sends somebody to his spot. If he is on his way already, that one is forgotten.</summary>
        /// <param name="yaw">To which he turns there, in degrees.</param>
        /// <param name="isStep">Whether he is put there when it takes too long.</param>
        /// <param name="then">Is run when he is there, unless his way ends before.</param>
        public void Send(Fighter who, float yaw, bool isStep, Action then)
        {
            var errand = new Errand
            {
                Place = who.Spot.Place,
                Yaw = yaw,
                Reach = REACH,
                IsExact = true,
                IsStraight = true,
                IsRunning = BodyWords.IsOfParty(who),
            };
            walks.Send(who.Body, errand, isAtOnce: true);
            End(who);
            all.Add(new BodyWay(who, isStep, then));
        }

        /// <summary>He is on his way no more, and nobody is told.</summary>
        public void End(Fighter who) => all.RemoveAll(one => one.Who == who);

        public void EndAll() => all.Clear();

        public void Tick()
        {
            // Whoever is told can send others, end their ways, or end the battle. That counts at once.
            foreach (BodyWay way in all.OrderBy(one => one.Body.Number).ToArray())
            {
                if (all.Contains(way))
                {
                    GoOn(way);
                }
            }
        }

        private void GoOn(BodyWay way)
        {
            // While a scene has him he does not walk for the battle, and wherever that sends him is not his spot.
            bool isOurs = way.Body.Driver == Driver.Battle;
            if (isOurs)
            {
                // A step can touch something in the level that does anything too.
                walks.Tick(way.Body);
            }

            way.Count();
            bool isThere = isOurs && way.IsThere;
            if (!all.Contains(way) || !(isThere || way.IsTooLong))
            {
                return;
            }

            all.Remove(way);
            if (!isThere)
            {
                way.Body.PutAt(way.End, way.Body.Angles);
                walks.Stop(way.Body);
            }

            way.Then();
        }
    }
}

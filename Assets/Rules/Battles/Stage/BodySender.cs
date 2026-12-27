using System;
using System.Numerics;

namespace Overdue.Battles
{
    /// <summary>Decides how somebody comes to his spot, and which way he looks there.</summary>
    internal sealed class BodySender
    {
        // Whoever of the party is farther from his spot, or higher above it, is not seen going there.
        private const float FAR = 256f, HIGH = 16f;

        private const float DEGREES = 180f / MathF.PI;

        private readonly Battle battle;
        private readonly BodyWays ways;
        private readonly BodyGround ground;

        public BodySender(Battle battle, BodyWays ways, BodyGround ground)
        {
            this.battle = battle;
            this.ways = ways;
            this.ground = ground;
        }

        /// <summary>He comes to his first spot.</summary>
        public void Arrive(Fighter who, Action then)
        {
            bool isOfParty = BodyWords.IsOfParty(who);
            if (!isOfParty && BodyWords.IsRooted(who))
            {
                then();
                return;
            }

            if (isOfParty && battle.Phase == Phase.Fighting)
            {
                who.Body.Animation.Clear();
            }
            else if (isOfParty && IsFar(who))
            {
                ways.End(who);
                who.Body.PutAt(ground.Under(who.Body, who.Spot.Place), who.Spot.Entity.Angles);
                then();
                return;
            }

            ways.Send(who, who.Spot.Entity.Angles.Y, false, then);
        }

        /// <summary>He goes from one spot to the next.</summary>
        public void Step(Fighter who, Action then)
        {
            who.Body.Animation.Clear();
            float yaw = BodyWords.KeepsFacing(who) ? who.Body.Angles.Y : YawToFoes(who);
            ways.Send(who, yaw, true, then);
        }

        private static bool IsFar(Fighter who)
        {
            Vector3 place = who.Body.Place, spot = who.Spot.Place;
            return Vector3.Distance(place, spot) > FAR || place.Z - spot.Z > HIGH;
        }

        // From the spot he goes half of the way to each of them in turn, and looks at where that ends. So the last ones
        // count most.
        private float YawToFoes(Fighter who)
        {
            Vector3 spot = who.Spot.Place;
            Vector3 end = spot;
            foreach (Fighter other in battle.Fighters)
            {
                if (other.Body != null && BodyWords.IsOfParty(other) != BodyWords.IsOfParty(who))
                {
                    end = (end + other.Body.Place) / 2f;
                }
            }

            Vector3 way = end - spot;
            return way.X == 0f && way.Y == 0f ? who.Spot.Entity.Angles.Y : MathF.Atan2(way.Y, way.X) * DEGREES;
        }
    }
}

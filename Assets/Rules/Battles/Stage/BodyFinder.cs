using System.Linq;
using System.Numerics;
using Overdue.Levels;
using Overdue.Walks;

namespace Overdue.Battles
{
    /// <summary>Finds the bodies of those who come into a battle, or makes them.</summary>
    internal sealed class BodyFinder
    {
        private const string PARTY_CLASS = "character_";

        // Words of blocks and of those who wait in the map. By what a block has as its name, the other has a message.
        private const string GROUP = "battlegroupname", NAME = "targetname", MESSAGE = "message", ENTRY = "sequence";

        private readonly Battle battle;
        private readonly Level level;
        private readonly IWalksRun walks;
        private readonly BodyMakers makers;
        private readonly BodyGround ground;

        public BodyFinder(Battle battle, IWalksRun walks, BodyMakers makers, BodyGround ground)
        {
            this.battle = battle;
            this.walks = walks;
            this.makers = makers;
            this.ground = ground;
            level = battle.Level;
        }

        /// <summary>Sees to it that somebody has a body in the level, and that the battle drives it.</summary>
        /// <returns>False when there is none for him.</returns>
        public bool TryBring(Fighter who)
        {
            if (who.Body == null)
            {
                who.Body = BodyWords.IsOfParty(who) ? FindMember(who) : FindOrMake(who);
            }
            else if (level.Find(who.Body.Number) == who.Body)
            {
                PutOnHisFeet(who);
            }
            else
            {
                return false;
            }

            who.Body?.Take(Driver.Battle);
            return who.Body != null;
        }

        // A script has made him, and has left him somewhere near his spot, maybe in the air.
        private void PutOnHisFeet(Fighter who)
        {
            Entity body = who.Body;
            walks.Stop(body);
            body.Stops = Stops.Box;
            if (who.Spot == null)
            {
                return;
            }

            Vector3 landed = ground.Under(body, body.Place);
            if (BodyWords.IsRooted(who))
            {
                // He is met on his spot, but seen where the script has left him.
                body.PutAt(who.Spot.Place, body.Angles);
                body.Look.Offset = landed - who.Spot.Place;
            }
            else
            {
                body.MoveTo(landed, who.Spot.Entity.Angles);
            }
        }

        private Entity FindMember(Fighter who)
        {
            string className = PARTY_CLASS + who.Member.Name;
            Entity body = level.Companions.Prepend(level.Leader).Concat(level.Entities)
                .FirstOrDefault(one => one != null && BodyWords.Is(one, BodyWords.CLASS, className));
            if (body == null)
            {
                Miss(who, $"no {className} is in the level");
            }

            return body;
        }

        private Entity FindOrMake(Fighter who)
        {
            if (who.Block == null)
            {
                Miss(who, "he has neither a block nor a body");
                return null;
            }

            string className = who.Record.Text(BodyWords.CLASS);
            bool isWaiting = who.Block.Word(GROUP).Length > 0;
            Entity body = isWaiting
                ? FindWaiting(who.Block, className)
                : makers.Make(level, className, who.Block.Place, Vector3.UnitY * who.Block.Angles.Y);
            if (body == null)
            {
                Miss(who, isWaiting ? $"no {className} waits for it in the map" : $"no {className} can be made");
                return null;
            }

            TakeWords(body, who.Block);
            return body;
        }

        private Entity FindWaiting(Block block, string className) => level.Entities.FirstOrDefault(one =>
            BodyWords.Is(one, GROUP, block.Word(GROUP)) && BodyWords.Is(one, MESSAGE, block.Word(NAME))
            && BodyWords.Is(one, BodyWords.CLASS, className));

        // What his block says of him counts from now on, also for whoever is looked for next.
        private static void TakeWords(Entity body, Block block)
        {
            body.Animation.Clear();
            body.Look.ScalesWhole = true;
            foreach (string key in new[] { MESSAGE, NAME, ENTRY })
            {
                // A single letter means nothing.
                string word = block.Word(key);
                if (word.Length > 1)
                {
                    body.SetWord(key, word);
                }
            }
        }

        private void Miss(Fighter who, string why) =>
            makers.Log($"{who.Member.Name} takes no part in the battle {battle.Name}: {why}.");
    }
}

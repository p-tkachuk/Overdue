using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>The armour and the weapons in which the party is seen in a battle.</summary>
    internal sealed class BodyDress
    {
        private const string ARMOUR = "_com";

        // By which spot of its own a weapon is held, and in which one of the hand.
        private const string GRIP = "glue_a", HAND = "hand_r";

        private readonly Level level;
        private readonly BodyMakers makers;
        private readonly Dictionary<Fighter, Worn> all = new Dictionary<Fighter, Worn>();

        public BodyDress(Level level, BodyMakers makers)
        {
            this.level = level;
            this.makers = makers;
        }

        public void PutOn(Fighter who)
        {
            TakeOff(who);
            string before = who.Body.Look.Model;
            PutArmourOn(who.Body);
            all[who] = new Worn(before, GiveWeapon(who));
        }

        /// <summary>He looks as before. Nothing changes for one who has put nothing on.</summary>
        public void TakeOff(Fighter who)
        {
            if (!all.Remove(who, out Worn worn))
            {
                return;
            }

            // One that is given counts as another, also when it is the same.
            if (who.Body.Look.Model != worn.ModelBefore)
            {
                who.Body.Look.Model = worn.ModelBefore;
            }

            if (worn.Weapon != null)
            {
                level.Remove(worn.Weapon);
            }
        }

        private void PutArmourOn(Entity body)
        {
            string className = BodyWords.ClassOf(body) + ARMOUR;
            EntityKind armour = makers.Kinds.Find(className);
            if (armour == null)
            {
                makers.Log($"There is no {className}, so {BodyWords.ClassOf(body)} fights as he is.");
            }
            else
            {
                body.Look.Model = armour.Model;
            }
        }

        /// <returns>What he has in his hand then; null for nothing.</returns>
        private Entity GiveWeapon(Fighter who)
        {
            GameRecord record = who.Member.Worn.Select(one => makers.Records.Find(one.Name))
                .FirstOrDefault(one => one != null && makers.Things.SlotOf(one) == Slot.Weapon);
            string className = record?.Text(BodyWords.CLASS);
            if (string.IsNullOrEmpty(className))
            {
                return null;
            }

            Entity weapon = makers.Make(level, className, who.Body.Place, who.Body.Angles);
            if (weapon == null)
            {
                makers.Log($"No {className} can be made for the hand of {who.Member.Name}.");
                return null;
            }

            weapon.Stops = Stops.Nothing;
            makers.Hands.Hold(weapon, GRIP, who.Body, HAND);
            return weapon;
        }

        // What somebody has on, and what he wore before.
        private readonly struct Worn
        {
            public Worn(string modelBefore, Entity weapon)
            {
                ModelBefore = modelBefore;
                Weapon = weapon;
            }

            public string ModelBefore { get; }

            public Entity Weapon { get; }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Overdue.Files;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>Makes the numbers and words that rise from those whom a spell has reached.</summary>
    internal sealed class SpellNumbers
    {
        private const string MISS_TEXT = "Miss", LEFT_TEXT = "LeftOfHealth";
        private const string SEES_HEALTH = "see_hp";
        private const string GIFT = "boon", GIFT_OF_THING = "add_hp";
        private const double HALF = 0.5;

        private readonly Battle battle;
        private readonly IGameTexts texts;

        public SpellNumbers(Battle battle, IGameTexts texts)
        {
            this.battle = battle;
            this.texts = texts;
        }

        /// <summary>
        /// Those of a spell, in the order of its hits. Asked when all of it is worked out, as they can say what is left
        /// of somebody's health.
        /// </summary>
        public IReadOnlyList<Rising> Of(IReadOnlyList<SpellHit> hits)
        {
            bool isLeftSeen = battle.Fighters.Any(one => one.Side == Side.Party && SpellFacts.Has(one, SEES_HEALTH));
            return hits.Select(one => Of(one, isLeftSeen)).Where(one => one != null).ToArray();
        }

        // Null when nothing is to be seen.
        private Rising Of(SpellHit hit, bool isLeftSeen)
        {
            if (hit.HasMissed)
            {
                return new Rising(hit.Who, texts.Text(MISS_TEXT), RisingKind.Harm);
            }

            if (hit.Harm != 0)
            {
                bool hasLeft = isLeftSeen && !SpellFacts.IsCharacter(hit.Who);
                return new Rising(hit.Who, Written(hit.Harm) + (hasLeft ? Left(hit.Who) : ""), RisingKind.Harm);
            }

            int help = (int)hit.Done.LastOrDefault(IsGift).Amount;
            return help == 0 ? null : new Rising(hit.Who, Written(help), RisingKind.Help);
        }

        private static bool IsGift(Effect effect) =>
            (effect.Name == GIFT || effect.Name == GIFT_OF_THING) && effect.Amount != 0f;

        private static string Written(int number) => number.ToString(CultureInfo.InvariantCulture);

        private string Left(Fighter who) =>
            "/" + Written((int)Math.Floor(who.Member.Health + HALF)) + texts.Text(LEFT_TEXT);
    }
}

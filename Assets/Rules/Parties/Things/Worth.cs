using System.Collections.Generic;

namespace Overdue.Parties
{
    /// <summary>
    /// What a thing is worth to who wears it, by the texts of its record or, for a MysTech device, by what is inside.
    /// </summary>
    internal sealed class Worth
    {
        private const string SHIELDS = "add_max_shields";
        private const string DOUBLING = "doubling";

        private static readonly IReadOnlyList<string> KEYS =
            new[] { RecordWords.EFFECT, RecordWords.DAMAGE, RecordWords.RANGE_DAMAGE };

        // One for each key, or a single one for a device; null where the record says nothing.
        private readonly double?[] parts;

        private Worth(double?[] parts)
        {
            this.parts = parts;
        }

        public static Worth OfDevice(float inside) => new Worth(new double?[] { inside });

        public static Worth OfThing(GameRecord record, EffectTexts effects)
        {
            var parts = new double?[KEYS.Count];
            for (int key = 0; key < parts.Length; key++)
            {
                if (record.Says(KEYS[key]))
                {
                    parts[key] = Of(effects.Read(record.Text(KEYS[key])));
                }
            }

            return new Worth(parts);
        }

        /// <summary>What the amounts add up to. Room for shields counts against a cell.</summary>
        public static double Of(IReadOnlyList<Effect> effects)
        {
            double sum = 0;
            for (int index = 0; index < effects.Count; index++)
            {
                Effect effect = effects[index];
                sum += effect.Name switch
                {
                    SHIELDS => -effect.Amount,
                    DOUBLING => 0,
                    _ => effect.Amount,
                };
            }

            return sum;
        }

        /// <summary>
        /// Whether this is more than that of another thing for the same place. Only what both have counts, so of three
        /// each can be worth more than the next.
        /// </summary>
        public bool IsMoreThan(Worth other)
        {
            double more = 0;
            for (int part = 0; part < parts.Length; part++)
            {
                more += parts[part] - other.parts[part] ?? 0;
            }

            return more > 0;
        }
    }
}

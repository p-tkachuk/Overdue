using System;
using System.Collections.Generic;
using Overdue.Basics;
using Overdue.Stories;

namespace Overdue.Parties
{
    /// <summary>
    /// What texts such as "add_block=17;prot_slow=1" say. Each is read once, as the screens ask for the same ones in
    /// every picture.
    /// </summary>
    internal sealed class EffectTexts
    {
        private const char BETWEEN = ';';
        private const char BEFORE_AMOUNT = '=';

        private readonly IGameRecords records;
        private readonly Dictionary<string, IReadOnlyList<Effect>> known =
            new Dictionary<string, IReadOnlyList<Effect>>();

        public EffectTexts(IGameRecords records)
        {
            this.records = records;
        }

        /// <summary>The effects of a text in their order; none for null.</summary>
        public IReadOnlyList<Effect> Read(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return Array.Empty<Effect>();
            }

            if (!known.TryGetValue(text, out IReadOnlyList<Effect> effects))
            {
                effects = Divide(text);
                known.Add(text, effects);
            }

            return effects;
        }

        /// <summary>The effects of everything that a member wears.</summary>
        public IReadOnlyList<Effect> Of(Member member)
        {
            var effects = new List<Effect>();
            foreach (Thing worn in member.Worn)
            {
                effects.AddRange(Read(records.Find(worn.Name)?.Text(RecordWords.EFFECT)));
            }

            return effects;
        }

        private static IReadOnlyList<Effect> Divide(string text)
        {
            var effects = new List<Effect>();
            foreach (string piece in text.Split(BETWEEN))
            {
                int end = piece.IndexOf(BEFORE_AMOUNT);
                string name = (end < 0 ? piece : piece.Substring(0, end)).Trim().ToLowerInvariant();
                if (name.Length > 0)
                {
                    double amount = end < 0 ? 0 : LeadingNumber.Of(piece.Substring(end + 1));
                    effects.Add(new Effect(name, (float)amount));
                }
            }

            return effects.AsReadOnly();
        }
    }
}

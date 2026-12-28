using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Models
{
    /// <summary>The looks that a model can have, and which of them it has.</summary>
    internal sealed class Looks
    {
        /// <summary>How many letters of a look's name count.</summary>
        public const int NAME = 4;

        private readonly Choice[] choices;

        private Looks(Choice[] choices, IReadOnlyList<string> names)
        {
            this.choices = choices;
            Names = names;
        }

        /// <summary>What the text calls them, in its order; empty when they are of no text.</summary>
        public IReadOnlyList<string> Names { get; }

        /// <summary>Those of a text, for a model with so many surfaces.</summary>
        public static Looks Of(IReadOnlyList<Profile> profiles, int surfaceCount) => new Looks(
            profiles.Select(one => new Choice(one.Name, one.Condition, LookOf(one.Skins, surfaceCount))).ToArray(),
            profiles.Select(one => one.Name).ToArray());

        /// <summary>A single one, whatever is asked for.</summary>
        public static Looks Of(IReadOnlyList<Skin> skins) =>
            new Looks(new[] { new Choice(string.Empty, null, new ModelLook(skins)) }, Array.Empty<string>());

        /// <summary>
        /// The look of a name. Without a name, or null, the first one whose condition holds; and when there is none of
        /// that kind, the first of all.
        /// </summary>
        /// <returns>Null when there is no look at all.</returns>
        public ModelLook Find(string name, Func<string, bool> holds)
        {
            foreach (Choice choice in choices)
            {
                bool isIt = string.IsNullOrEmpty(name)
                    ? choice.Condition != null && holds != null && holds(choice.Condition)
                    : string.CompareOrdinal(choice.Name, 0, name, 0, NAME) == 0;
                if (isIt)
                {
                    return choice.Look;
                }
            }

            return choices.Length > 0 ? choices[0].Look : null;
        }

        // A surface without a skin of its own has the first one.
        private static ModelLook LookOf(IReadOnlyList<Skin> skins, int surfaceCount) => new ModelLook(
            Enumerable.Range(0, surfaceCount).Select(index => skins[index < skins.Count ? index : 0]).ToArray());

        private sealed class Choice
        {
            public Choice(string name, string condition, ModelLook look)
            {
                Name = name;
                Condition = condition;
                Look = look;
            }

            public string Name { get; }

            public string Condition { get; }

            public ModelLook Look { get; }
        }
    }
}

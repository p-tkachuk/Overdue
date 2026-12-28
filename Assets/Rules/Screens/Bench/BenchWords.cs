using System.Collections.Generic;
using Overdue.Files;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// The texts of the bench, many of which name a bug. It keeps each as it was asked for last, as the help is asked
    /// for in every frame.
    /// </summary>
    internal sealed class BenchWords
    {
        private readonly IGameTexts texts;
        private readonly IBugs bugs;

        private readonly Dictionary<string, (string One, string Other, string Text)> last =
            new Dictionary<string, (string One, string Other, string Text)>();

        public BenchWords(IGameTexts texts, IBugs bugs)
        {
            this.texts = texts;
            this.bugs = bugs;
        }

        /// <summary>A text without a value.</summary>
        public string Of(string name) => Of(name, null, null);

        /// <summary>A text that names a bug.</summary>
        public string Of(string name, BoxedBug bug) => Of(name, KindOf(bug).Name, null);

        /// <summary>Why a bug cannot be put on a node.</summary>
        public string Refusal(Seating why, BoxedBug bug) => why == Seating.Opposed
            ? Of("CantPlaceOpposite", KindOf(bug).Name, OppositeOf(bug))
            : Of("CantPlaceNode", bug);

        private BugKind KindOf(BoxedBug bug) => bugs.Kinds[bug.Bug.Kind];

        private string OppositeOf(BoxedBug bug) =>
            KindOf(bug).Opposite is int opposite ? bugs.Kinds[opposite].Name : string.Empty;

        private string Of(string name, string one, string other)
        {
            if (!last.TryGetValue(name, out var found) || found.One != one || found.Other != other)
            {
                string text = other != null ? texts.Text(name, one, other)
                    : one != null ? texts.Text(name, one) : texts.Text(name);
                found = (one, other, text);
                last[name] = found;
            }

            return found.Text;
        }
    }
}

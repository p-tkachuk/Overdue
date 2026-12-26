using System;
using System.Collections.Generic;

namespace Overdue.Stories
{
    /// <summary>
    /// The numbers and texts of the dialogs, in which the story remembers what has happened, and their arrays. Written
    /// by the part Dialogs and by Saves. Others ask <see cref="Dialogs.IDialogsRun"/>, which also knows the names that
    /// stand for the clock, the party and the like, and what a name with brackets means: here a name is only a name.
    /// Names count without case and keep the spelling with which they were made. New, there is nothing in it.
    /// </summary>
    public sealed class Variables
    {
        /// <summary>How many numbers each of the arrays A to D has.</summary>
        public const int LONG_ARRAY = 10_000;

        /// <summary>How many each of the arrays E to Z has.</summary>
        public const int SHORT_ARRAY = 256;

        /// <summary>What the names begin with that are forgotten as the level is left.</summary>
        public const char LEVELS_OWN = '@';

        private const char FIRST_ARRAY = 'A', LAST_LONG_ARRAY = 'D', LAST_ARRAY = 'Z';

        private readonly LinkedList<KeyValuePair<string, double>> numbers =
            new LinkedList<KeyValuePair<string, double>>();

        private readonly Dictionary<string, LinkedListNode<KeyValuePair<string, double>>> numberOf =
            new Dictionary<string, LinkedListNode<KeyValuePair<string, double>>>(StringComparer.OrdinalIgnoreCase);

        private readonly List<KeyValuePair<string, string>> texts = new List<KeyValuePair<string, string>>();

        private readonly Dictionary<string, int> textOf = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private readonly float[][] arrays = new float[LAST_ARRAY - FIRST_ARRAY + 1][];

        public Variables()
        {
            for (int index = 0; index < arrays.Length; index++)
            {
                arrays[index] = new float[index <= LAST_LONG_ARRAY - FIRST_ARRAY ? LONG_ARRAY : SHORT_ARRAY];
            }
        }

        /// <summary>
        /// The numbers that are kept, in the order in which they were made. One that is set again keeps its place; one
        /// that was gone comes last. A save writes them by this order.
        /// </summary>
        public IReadOnlyCollection<KeyValuePair<string, double>> Numbers => numbers;

        /// <summary>
        /// The texts that are kept, in the order of a save. A new one comes last, one that is set again keeps its
        /// place, and when one goes the last one takes its place.
        /// </summary>
        public IReadOnlyList<KeyValuePair<string, string>> Texts => texts;

        /// <summary>A number; 0 for one that is not kept.</summary>
        public double Number(string name) => numberOf.TryGetValue(name, out var found) ? found.Value.Value : 0.0;

        /// <summary>
        /// Keeps a number. One that becomes 0 goes, unless its name begins with <see cref="LEVELS_OWN"/>: nobody can
        /// tell a number that is not there from one that is 0, but a save has only those that are there.
        /// </summary>
        public void Set(string name, double number)
        {
            if (numberOf.TryGetValue(name, out var found))
            {
                if (number == 0.0 && !IsLevels(name))
                {
                    numbers.Remove(found);
                    numberOf.Remove(name);
                    return;
                }

                found.Value = new KeyValuePair<string, double>(found.Value.Key, number);
            }
            else if (number != 0.0 || IsLevels(name))
            {
                numberOf[name] = numbers.AddLast(new KeyValuePair<string, double>(name, number));
            }
        }

        /// <summary>A text; null for one that is not kept.</summary>
        public string Text(string name) => textOf.TryGetValue(name, out int place) ? texts[place].Value : null;

        /// <summary>Keeps a text; null lets it go.</summary>
        public void Set(string name, string text)
        {
            if (textOf.TryGetValue(name, out int place))
            {
                if (text == null)
                {
                    RemoveText(place);
                }
                else
                {
                    texts[place] = new KeyValuePair<string, string>(texts[place].Key, text);
                }
            }
            else if (text != null)
            {
                textOf[name] = texts.Count;
                texts.Add(new KeyValuePair<string, string>(name, text));
            }
        }

        /// <summary>
        /// The numbers of an array, to read and to write. They stay from level to level, and a save has them all.
        /// </summary>
        /// <param name="letter">A to Z, large or small.</param>
        /// <returns>Null for another letter.</returns>
        public float[] Array(char letter)
        {
            int index = (letter >= 'a' && letter <= 'z' ? letter - 'a' + FIRST_ARRAY : letter) - FIRST_ARRAY;
            return index >= 0 && index < arrays.Length ? arrays[index] : null;
        }

        /// <summary>Lets go all numbers and texts whose names begin with <see cref="LEVELS_OWN"/>.</summary>
        public void ForgetLevel()
        {
            for (var node = numbers.First; node != null;)
            {
                var next = node.Next;
                if (IsLevels(node.Value.Key))
                {
                    numberOf.Remove(node.Value.Key);
                    numbers.Remove(node);
                }

                node = next;
            }

            // From the last to the first, as the last one goes into each gap.
            for (int place = texts.Count - 1; place >= 0; place--)
            {
                if (IsLevels(texts[place].Key))
                {
                    RemoveText(place);
                }
            }
        }

        private static bool IsLevels(string name) => name.Length > 0 && name[0] == LEVELS_OWN;

        private void RemoveText(int place)
        {
            textOf.Remove(texts[place].Key);
            int last = texts.Count - 1;
            if (place < last)
            {
                texts[place] = texts[last];
                textOf[texts[place].Key] = place;
            }

            texts.RemoveAt(last);
        }
    }
}

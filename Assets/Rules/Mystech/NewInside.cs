using System;
using System.Linq;
using Overdue.Basics;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>What is inside a new device, as its record says.</summary>
    internal sealed class NewInside
    {
        private const string OPEN = "open";
        private const char APART = ',';

        // The keys of the slots, row by row, and of the nodes.
        private static readonly string[] SLOTS = Enumerable.Range(0, Inside.SLOTS)
            .Select(slot => $"Function{slot / Device.COLUMNS + 1}{(char)('a' + slot % Device.COLUMNS)}").ToArray();

        private static readonly string[] COLOURS = Enumerable.Range(0, Bug.NODES)
            .Select(node => ((Nodes)(1 << node)).ToString()).ToArray();

        private static readonly string[] NODES = COLOURS.Select(colour => "HexNode" + colour).ToArray();

        private readonly BugFacts facts;

        public NewInside(BugFacts facts)
        {
            this.facts = facts;
        }

        public Inside Of(GameRecord record)
        {
            var inside = new Inside();
            for (int slot = 0; slot < SLOTS.Length; slot++)
            {
                if (record.Has(SLOTS[slot]))
                {
                    inside.SetOpen(slot, true);
                    inside[Bug.NODES + slot] = record.Is(SLOTS[slot], OPEN) ? null : InSlot(record.Text(SLOTS[slot]));
                }
            }

            for (int node = 0; node < NODES.Length; node++)
            {
                if (record.Has(NODES[node]))
                {
                    inside[node] = OnNode(record.Text(NODES[node]));
                }
            }

            return inside;
        }

        // Such as "MossBug,green,white": the kind and all nodes.
        private Bug? InSlot(string text)
        {
            string[] words = WordsOf(text);
            return BugOf(words[0], words.Skip(1).Aggregate(Nodes.White, (nodes, word) => nodes | NodeOf(word)));
        }

        // Such as "MossBug,3": the kind, and how many nodes it has.
        private Bug? OnNode(string text)
        {
            string[] words = WordsOf(text);
            double count = words.Length > 1 ? LeadingNumber.Of(words[1]) : 1;
            return BugOf(words[0], (Nodes)((1 << (int)Math.Max(1, Math.Min(count, Bug.NODES))) - 1));
        }

        private Bug? BugOf(string kind, Nodes nodes) =>
            facts.KindOf(kind) is int number ? new Bug(number, nodes) : (Bug?)null;

        private static string[] WordsOf(string text) => text.Split(APART).Select(word => word.Trim()).ToArray();

        private static Nodes NodeOf(string word)
        {
            int node = Array.FindIndex(
                COLOURS, colour => string.Equals(colour, word, StringComparison.OrdinalIgnoreCase));
            return node < 0 ? Nodes.None : (Nodes)(1 << node);
        }
    }
}

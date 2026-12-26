using System;
using System.Collections.Generic;
using Overdue.Files;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>
    /// What follows from a bug's kind and nodes. The tables are read when something is asked for the first time.
    /// </summary>
    internal sealed class BugFacts
    {
        private readonly Lazy<BugTables> tables;

        // By the nodes that a bug covers, as all kinds have the same lines. Null for what nobody has asked for yet.
        private readonly IReadOnlyList<BugLine>[] lines = new IReadOnlyList<BugLine>[(int)Nodes.All + 1];

        public BugFacts(IGameTexts texts)
        {
            tables = new Lazy<BugTables>(() => BugTables.Read(texts));
        }

        /// <summary>Whether the installed copy has the tables. Without them there is no MysTech.</summary>
        public bool Exist => tables.Value != null;

        public IReadOnlyList<BugKind> Kinds => tables.Value?.Kinds ?? Array.Empty<BugKind>();

        public static bool IsKind(int kind) => kind >= 0 && kind < Bug.KINDS;

        public int? KindOf(string name)
        {
            for (int kind = 0; kind < Kinds.Count; kind++)
            {
                if (string.Equals(Kinds[kind].Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return kind;
                }
            }

            return null;
        }

        public float Multiplier(Bug bug, int node) => tables.Value?.Multiplier(bug.Kind, node) ?? 0f;

        /// <summary>What a bug puts out that sits on a node.</summary>
        public int Output(Bug bug, int node)
        {
            if (!Exist)
            {
                return 0;
            }

            // Rounded to a float at each step, whatever the machine works with: it decides what is cut off.
            float ofNodes = (float)(bug.Size * Multiplier(bug, node));
            return (int)(float)(ofNodes * Kinds[bug.Kind].Output);
        }

        public IReadOnlyList<BugLine> Lines(Bug bug)
        {
            if (!Exist)
            {
                return Array.Empty<BugLine>();
            }

            int covered = (int)(bug.Kind == Bug.WILD ? Nodes.All : bug.Nodes & Nodes.All);
            return lines[covered] ??= LinesBetween(covered);
        }

        // Each line has to reach a node that none before it has reached.
        private IReadOnlyList<BugLine> LinesBetween(int covered)
        {
            var between = new List<BugLine>();
            int reached = 0;
            foreach (BugLine line in tables.Value.Lines)
            {
                int ends = (1 << line.From) | (1 << line.To);
                if ((ends & ~covered) == 0 && (ends & ~reached) != 0)
                {
                    between.Add(line);
                    reached |= ends;
                }
            }

            return between.AsReadOnly();
        }
    }
}

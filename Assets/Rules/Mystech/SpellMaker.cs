using System.Collections.Generic;
using Overdue.Files;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>Makes a spell of a row of a device.</summary>
    internal sealed class SpellMaker
    {
        private readonly SpellGrades grades;
        private readonly IGameTexts texts;
        private readonly IBugs bugs;

        public SpellMaker(SpellGrades grades, IGameTexts texts, IBugs bugs)
        {
            this.grades = grades;
            this.texts = texts;
            this.bugs = bugs;
        }

        /// <param name="row">One that has a bug in a slot.</param>
        /// <param name="times">How many times it is used at once.</param>
        public Spell Make(DeviceRow row, int times)
        {
            int kind = KindOf(row);
            int strength = row.OutputOf(kind) * times;
            int grade = grades.Of(strength);
            string name = texts.Text($"FunctionName{kind}.{grade - 1}");
            return new Spell(kind, strength, row.Cost * times, grade, name, KindsOnNodes(row));
        }

        private int KindOf(DeviceRow row)
        {
            int first = row.Bugs[0].Kind;
            foreach (Bug bug in row.Bugs)
            {
                if (bug.Kind != first && IsBefore(row, bug.Kind, first))
                {
                    first = bug.Kind;
                }
            }

            return first;
        }

        // Whether a row is rather of one kind than of another.
        private bool IsBefore(DeviceRow row, int kind, int other)
        {
            int more = row.OutputOf(kind).CompareTo(row.OutputOf(other));
            if (more == 0)
            {
                more = FedBy(row, kind).CompareTo(FedBy(row, other));
            }

            return more > 0 || (more == 0 && kind < other);
        }

        // What the bugs of a kind give to a row from the nodes.
        private int FedBy(DeviceRow row, int kind)
        {
            int output = 0;
            foreach ((Bug bug, int node) in row.Feeders())
            {
                output += bug.Kind == kind ? bugs.Output(bug, node) : 0;
            }

            return output;
        }

        private int[] KindsOnNodes(DeviceRow row)
        {
            var kinds = new SortedSet<int>();
            foreach ((Bug bug, int node) in row.Feeders())
            {
                if (!kinds.Contains(bug.Kind) && bugs.Output(bug, node) > 0)
                {
                    kinds.Add(bug.Kind);
                }
            }

            var sorted = new int[kinds.Count];
            kinds.CopyTo(sorted);
            return sorted;
        }
    }
}

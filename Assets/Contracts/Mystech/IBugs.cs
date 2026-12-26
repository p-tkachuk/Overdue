using System.Collections.Generic;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>
    /// The rules of bugs: what they are and put out, and how the party comes to them. The facts are in the records,
    /// <see cref="BugBox"/> and <see cref="Party"/>. Kept by the part MysTech; asked by Skills, which catches them, by
    /// Screens for the bench, by Saves and by the debug menu. All calls come on one thread, but for
    /// <see cref="Read"/>, which may be asked from any thread, also for several boxes at once.
    /// </summary>
    public interface IBugs
    {
        /// <summary>
        /// The kinds by their numbers. None when the installed copy does not have the tables: then there is no MysTech,
        /// and what the methods of this part are asked for does not happen.
        /// </summary>
        IReadOnlyList<BugKind> Kinds { get; }

        /// <summary>The number of the kind of a name, which counts without case; null for none.</summary>
        int? KindOf(string name);

        /// <summary>What a node does to what a bug puts out there: 1.5 for half as much again.</summary>
        float Multiplier(Bug bug, int node);

        /// <summary>The output of a bug that sits on a node.</summary>
        int Output(Bug bug, int node);

        /// <summary>The lines that the screens draw between the nodes of a bug.</summary>
        IReadOnlyList<BugLine> Lines(Bug bug);

        /// <summary>Catches a new bug for the box.</summary>
        /// <param name="count">How many nodes it is to have.</param>
        /// <param name="spread">How far chance may lead away from that; 0 for not at all.</param>
        /// <returns>False when nothing was caught.</returns>
        bool Catch(Story story, int kind, int count, float spread);

        /// <summary>Gives the party a petal.</summary>
        void AddPetal(Story story);

        /// <summary>Feeds a bug a petal, for one node more. When it is refused nothing changes.</summary>
        Feeding Feed(Story story, BoxedBug bug);

        /// <summary>
        /// Lets a bug go for good, out of the device that it sits in. The bench does not offer it for a wild one.
        /// </summary>
        void Release(Story story, BoxedBug bug);

        /// <summary>Puts a certain bug in the box. For the debug menu.</summary>
        /// <returns>Null, and nothing done, when the box has it already or has no room for the kind.</returns>
        BoxedBug Add(Story story, Bug bug);

        /// <summary>Changes the nodes of a bug, in the box and on its seat. For the debug menu.</summary>
        /// <returns>False, and nothing done, when the box has another bug of the kind with these nodes.</returns>
        bool Change(Story story, BoxedBug bug, Nodes nodes);

        /// <summary>Fills a box with what a save has of it.</summary>
        /// <exception cref="System.IO.InvalidDataException">It is no such block. The box stays as it was.</exception>
        void Read(byte[] block, BugBox box);

        /// <summary>A box as a save has it.</summary>
        byte[] Write(BugBox box);
    }

    /// <summary>One kind of bugs.</summary>
    public sealed class BugKind
    {
        public BugKind(string name, string code, int? opposite, int output)
        {
            Name = name;
            Code = code;
            Opposite = opposite;
            Output = output;
        }

        public string Name { get; }

        /// <summary>The word that the screens show for its effect.</summary>
        public string Code { get; }

        /// <summary>The kind that it does not bear on another node of its device; null for none.</summary>
        public int? Opposite { get; }

        /// <summary>What it puts out for each of its nodes, before the node that it sits on changes that.</summary>
        public int Output { get; }
    }

    /// <summary>A line between two nodes.</summary>
    public readonly struct BugLine
    {
        public BugLine(int number, int from, int to)
        {
            Number = number;
            From = from;
            To = to;
        }

        /// <summary>From 0 to 11. The pictures of the lines go by it.</summary>
        public int Number { get; }

        public int From { get; }

        public int To { get; }
    }

    public enum Feeding
    {
        Fed,

        /// <summary>It counts with all nodes already, as a wild one always does.</summary>
        Full,

        NoPetal,

        /// <summary>With any node more it would be like another bug of the box.</summary>
        LikeAnother,
    }
}

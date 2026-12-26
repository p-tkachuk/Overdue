using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The characters of the tests: Anna, Bo and Cleo have a class, and Dora has none.</summary>
    internal sealed class FewRecords : IGameRecords
    {
        public IReadOnlyCollection<GameRecord> All { get; } = new[]
        {
            Record("Anna", ("classname", "member")), Record("Bo", ("classname", "Runner")), Record("Cleo", ("classname", "character")),
            Record("Dora", ("desc", "a baker")),
        };

        public GameRecord Find(string name) => All.FirstOrDefault(one => string.Equals(one.Name, name, StringComparison.OrdinalIgnoreCase));

        private static GameRecord Record(string name, params (string Key, string Value)[] values) => new GameRecord(
            name, RecordKind.Npc, values.ToDictionary(one => one.Key, one => one.Value, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Bugs whose block has a form of its own here: four letters, and the number of petals in a byte. Which bugs there are
    /// is in no block.
    /// </summary>
    internal sealed class PetalsAlone : IBugs
    {
        private const string MARK = "BUGS";

        public static byte[] BlockOf(byte petals) => Encoding.ASCII.GetBytes(MARK).Append(petals).ToArray();

        public void Read(byte[] block, BugBox box)
        {
            if (block.Length != MARK.Length + 1 || !block.Take(MARK.Length).SequenceEqual(Encoding.ASCII.GetBytes(MARK)))
            {
                throw new InvalidDataException("These are no bugs.");
            }

            box.Petals = block[MARK.Length];
        }

        public byte[] Write(BugBox box) => BlockOf((byte)box.Petals);

        public IReadOnlyList<BugKind> Kinds => throw new NotSupportedException();

        public int? KindOf(string name) => throw new NotSupportedException();

        public float Multiplier(Bug bug, int node) => throw new NotSupportedException();

        public int Output(Bug bug, int node) => throw new NotSupportedException();

        public IReadOnlyList<BugLine> Lines(Bug bug) => throw new NotSupportedException();

        public bool Catch(Story story, int kind, int count, float spread) => throw new NotSupportedException();

        public void AddPetal(Story story) => throw new NotSupportedException();

        public Feeding Feed(Story story, BoxedBug bug) => throw new NotSupportedException();

        public void Release(Story story, BoxedBug bug) => throw new NotSupportedException();

        public BoxedBug Add(Story story, Bug bug) => throw new NotSupportedException();

        public bool Change(Story story, BoxedBug bug, Nodes nodes) => throw new NotSupportedException();
    }

    /// <summary>
    /// Every "Lantern" is a device. One without an inside gets one of twos, with the number 77, and then there is a petal
    /// more in the box, so that it shows whether the box was written after it.
    /// </summary>
    internal sealed class Lanterns : IDevices
    {
        public static readonly byte[] INSIDE = Enumerable.Repeat((byte)2, 268).ToArray();

        public void AddInsides(Story story)
        {
            foreach (Thing thing in story.Party.Things.Concat(story.Party.Everybody.SelectMany(one => one.Worn)))
            {
                if (thing.Name == "Lantern" && thing.Find(OwnValue.INSIDE) == null)
                {
                    thing.Set(new OwnValue(OwnValue.INSIDE, 77, (byte[])INSIDE.Clone()));
                    story.Bugs.Petals++;
                }
            }
        }

        public Device Look(Thing thing) => throw new NotSupportedException();

        public bool IsFixed(Thing thing) => throw new NotSupportedException();

        public IReadOnlyList<Thing> ForBench(Party party) => throw new NotSupportedException();

        public Thing HolderOf(Party party, BoxedBug bug) => throw new NotSupportedException();

        public Seating CanPut(Thing device, Seat seat, BoxedBug bug) => throw new NotSupportedException();

        public Seating Put(Story story, Thing device, Seat seat, BoxedBug bug) => throw new NotSupportedException();

        public void TakeOut(Story story, Thing device, Seat seat) => throw new NotSupportedException();

        public bool Free(Story story, BoxedBug bug) => throw new NotSupportedException();

        public void Empty(Story story, Thing device) => throw new NotSupportedException();

        public void SetOpen(Story story, Thing device, int row, int column, bool isOpen) => throw new NotSupportedException();
    }
}

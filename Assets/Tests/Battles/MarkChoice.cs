using System;
using System.Collections.Generic;
using Overdue.Battles;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>A choice that is as a test says. Nothing is aimed at unless one does.</summary>
    internal sealed class MarkChoice : IPlayersChoice
    {
        public List<Fighter> People { get; } = new List<Fighter>();

        public List<Fighter> Places { get; } = new List<Fighter>();

        public Fighter Who { get; set; }

        public IReadOnlyList<Fighter> Party => People;

        Fighter IPlayersChoice.Asked => Who;

        public bool IsAiming { get; set; }

        public IReadOnlyList<Fighter> Icons => Places;

        public Aimed Aimed { get; set; }

        public int AimedIcon { get; set; } = -1;

        public int AimedFace { get; set; } = -1;

        public bool IsWholeSide { get; set; }

        public bool IsKind { get; set; }

        public string Help => throw new NotSupportedException();

        public ChoiceCost Cost => throw new NotSupportedException();

        public IReadOnlyList<float> ShownBouge => throw new NotSupportedException();

        public void AtIcon(int place, Aimed aimed = Aimed.Open)
        {
            AimedIcon = place;
            AimedFace = -1;
            Aimed = aimed;
        }

        public void AtFace(int place, Aimed aimed = Aimed.Open)
        {
            AimedIcon = -1;
            AimedFace = place;
            Aimed = aimed;
        }

        public void Begin(Battle battle, ICourse course, Party party) => throw new NotSupportedException();

        public bool Press(string key) => throw new NotSupportedException();

        public void Frame(bool isPointers) => throw new NotSupportedException();

        public void Paint(List<Cutout> to) => throw new NotSupportedException();
    }
}

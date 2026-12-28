using System;
using System.Collections.Generic;
using Overdue.Battles;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>A choice that is as a test says, and writes down what is handed on to it.</summary>
    internal sealed class MadeChoice : IPlayersChoice
    {
        private readonly Action<List<Cutout>> paint;

        public MadeChoice(Action<List<Cutout>> paint) => this.paint = paint;

        public List<string> Asked { get; } = new List<string>();

        /// <summary>Is done in <see cref="Frame"/>, as the real one changes then and only then.</summary>
        public Action InFrame { get; set; } = () => { };

        public List<Fighter> People { get; } = new List<Fighter>();

        public List<Fighter> Places { get; } = new List<Fighter>();

        public List<float> Bouge { get; } = new List<float>();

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

        public string Help { get; set; } = string.Empty;

        public ChoiceCost Cost { get; set; }

        public IReadOnlyList<float> ShownBouge => Bouge;

        public void Begin(Battle battle, ICourse course, Party party) =>
            Asked.Add($"begin {battle.Name} {(course == null ? "without" : "with")} a course, {party.Members.Count}");

        public bool Press(string key)
        {
            Asked.Add("press " + key);
            return key == "1";
        }

        public void Frame(bool isPointers)
        {
            Asked.Add("frame " + isPointers);
            InFrame();
        }

        public void Paint(List<Cutout> to) => paint(to);
    }
}

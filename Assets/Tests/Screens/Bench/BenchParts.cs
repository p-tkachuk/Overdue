using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Files;
using Overdue.Flow;
using Overdue.Levels;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Pictures;
using Overdue.Screens;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The frame of the menus, as far as the bench may ask it.</summary>
    internal sealed class BenchDesk : IMenuDesk
    {
        public BenchDesk(BenchBoard board)
        {
            Board = board;
        }

        public Story Story { get; set; } = new Story();

        public BenchBoard Board { get; }

        /// <summary>What is said in place of the help, with its seconds: "Text 2"; null for nothing.</summary>
        public string Notice { get; private set; }

        IControlBoard IMenuDesk.Board => Board;

        public SaveHindrance WhyNotSave => throw new NotSupportedException();

        public void Say(string text, float seconds) => Notice = seconds > 0f ? $"{text} {seconds}" : null;

        public void Ask(Question question) => throw new NotSupportedException();

        public void Catch(Action<string> caught) => throw new NotSupportedException();

        public void Close(Action then) => throw new NotSupportedException();
    }

    /// <summary>Each text is its name, with the values behind it: "BugGrew", "PickedUp(Ant)".</summary>
    internal sealed class BenchTexts : IGameTexts
    {
        public IReadOnlyList<string> Differing => Array.Empty<string>();

        public string Text(string name, params object[] values) =>
            values == null || values.Length == 0 ? name : $"{name}({string.Join(", ", values)})";

        public bool HasText(string name) => true;

        public byte[] Table(string name) => throw new NotSupportedException();
    }

    /// <summary>Keeps the names of the sounds: "okay", "failure", "select_yes", "plant_eat".</summary>
    internal sealed class BenchMachine : IMachine
    {
        private readonly List<string> heard = new List<string>();

        /// <summary>What was heard since this was asked last.</summary>
        public string Heard()
        {
            string all = string.Join(" ", heard);
            heard.Clear();
            return all;
        }

        public void Play(SoundCue cue)
        {
            bool isRight = cue.Place == null && cue.Source == null && !cue.IsLooped && cue.Volume == 1f
                && cue.Kind == SoundKind.Interface && cue.Name.StartsWith("ui/gen/") && cue.Name.EndsWith(".wav");
            string name = cue.Name.Replace("ui/gen/", string.Empty).Replace("ui_gen_", string.Empty);
            heard.Add((isRight ? string.Empty : "wrong ") + name.Replace(".wav", string.Empty));
        }

        public void MovePointer(Vector2 place) => throw new NotSupportedException();

        public void Photograph(int width, int height, Action<Picture> taken) => throw new NotSupportedException();

        public void Quit() => throw new NotSupportedException();

        public void Hush(Entity source) => throw new NotSupportedException();
    }

    /// <summary>Knows what things are called: as they were named, or "the" and the name of their record.</summary>
    internal sealed class BenchThings : IThings
    {
        public string ShownName(Thing thing) => thing.Find(OwnValue.GIVEN_NAME)?.Text ?? "the " + thing.Name;

        public bool Give(Party party, string name, int count = 1) => throw new NotSupportedException();

        public int Take(Party party, string name, int count = 1) => throw new NotSupportedException();

        public void Sort(Party party) => throw new NotSupportedException();

        public IReadOnlyList<Effect> Effects(string text) => throw new NotSupportedException();

        public IReadOnlyList<Effect> EffectsOf(Member member) => throw new NotSupportedException();

        public Slot? SlotOf(GameRecord thing) => throw new NotSupportedException();

        public bool CanWear(Member member, GameRecord thing) => throw new NotSupportedException();

        public bool PutOn(Party party, Member member, Thing carried) => throw new NotSupportedException();

        public void TakeOff(Party party, Member member, Thing worn) => throw new NotSupportedException();

        public Member With(Member member, Thing off, Thing on) => throw new NotSupportedException();

        public void WearBest(Party party, Member member, Func<Thing, float?> worthOfDevice) =>
            throw new NotSupportedException();

        public Liking Likes(Member member, GameRecord thing) => throw new NotSupportedException();

        public Usability CanUse(Member member, GameRecord thing) => throw new NotSupportedException();

        public bool Use(Party party, Member member, string name, out string entry) => throw new NotSupportedException();

        public bool Affect(Member member, IEnumerable<Effect> effects) => throw new NotSupportedException();

        public void AddNrg(Member member, float amount) => throw new NotSupportedException();

        public void SetShields(Member member, int shields) => throw new NotSupportedException();
    }

    /// <summary>Paints nothing, and hands the tests what the page gives it.</summary>
    internal sealed class BenchNotes : IBenchPainter
    {
        /// <summary>"under", "over", in the order in which it was asked.</summary>
        public List<string> Asked { get; } = new List<string>();

        public IBench Bench { get; private set; }

        /// <summary>The list that it was to paint into last.</summary>
        public List<Cutout> To { get; private set; }

        public void PaintUnder(List<Cutout> to, IBench bench) => Note("under", to, bench);

        public void PaintOver(List<Cutout> to, IBench bench) => Note("over", to, bench);

        private void Note(string what, List<Cutout> to, IBench bench)
        {
            Asked.Add(what);
            (To, Bench) = (to, bench);
        }
    }
}

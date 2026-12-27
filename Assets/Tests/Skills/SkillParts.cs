using System.Collections.Generic;
using System.Numerics;
using System;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Pictures;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Walks;

namespace Overdue.Tests
{
    /// <summary>Notes where somebody is sent. He arrives when the test says so.</summary>
    internal sealed class SkillWalks : IWalksRun
    {
        private readonly List<string> said;

        public SkillWalks(List<string> said) => this.said = said;

        public Errand Sent { get; private set; }

        public Entity Who { get; private set; }

        public void Arrive() => Who.Walk.Errand = null;

        public void Send(Entity who, Errand errand, bool isAtOnce = true)
        {
            said.Add(isAtOnce && !errand.IsRunning && !errand.IsStraight ? "send" : "send in another way");
            who.Walk ??= new WalkState();
            who.Walk.Errand = errand;
            Sent = errand;
            Who = who;
        }

        public void Tick(Entity who) => throw new NotSupportedException();

        public void Push(Entity met, Entity by) => throw new NotSupportedException();

        public bool SendAlong(Entity who, string corner) => throw new NotSupportedException();

        public void Stand(Entity who, float seconds, float? yaw = null) => throw new NotSupportedException();

        public void Follow(Entity who, Entity whom, float distance) => throw new NotSupportedException();

        public void Stop(Entity who) => who.Walk.Errand = null;

        public bool Turn(Entity who, float yaw) => throw new NotSupportedException();
    }

    /// <summary>Draws what a test has set, one after the other, and notes what the party is given.</summary>
    internal sealed class SkillDrops : IDrops
    {
        private readonly List<string> said;

        public SkillDrops(List<string> said) => this.said = said;

        public Queue<Drop> Next { get; } = new Queue<Drop>();

        /// <summary>For what it was asked last.</summary>
        public (string Name, double Difficulty) Asked { get; private set; }

        public Drop Draw(GameRecord record, double difficulty)
        {
            Asked = (record.Name, difficulty);
            return Next.Count > 0 ? Next.Dequeue() : new Drop(0);
        }

        public void Give(Party party, Drop drop)
        {
            if (drop.Money != 0)
            {
                said.Add($"give {drop.Money} of money");
            }

            foreach (DroppedThings things in drop.Things)
            {
                said.Add($"give {things.Count} {things.Name}");
            }
        }
    }

    /// <summary>Knows two kinds, Red Mite and Blue Mite, and notes what is caught.</summary>
    internal sealed class SkillBugs : IBugs
    {
        private static readonly string[] NAMES = { "Red Mite", "Blue Mite" };

        private readonly List<string> said;

        public SkillBugs(List<string> said) => this.said = said;

        public bool AreCaught { get; set; } = true;

        public IReadOnlyList<BugKind> Kinds => throw new NotSupportedException();

        public int? KindOf(string name)
        {
            int kind = Array.FindIndex(NAMES, one => one.Equals(name, StringComparison.OrdinalIgnoreCase));
            return kind < 0 ? (int?)null : kind;
        }

        public bool Catch(Story story, int kind, int count, float spread)
        {
            said.Add(FormattableString.Invariant($"catch {NAMES[kind]} with {count}, spread {spread}"));
            return AreCaught;
        }

        public void AddPetal(Story story) => said.Add("petal");

        public float Multiplier(Bug bug, int node) => throw new NotSupportedException();

        public int Output(Bug bug, int node) => throw new NotSupportedException();

        public IReadOnlyList<BugLine> Lines(Bug bug) => throw new NotSupportedException();

        public Feeding Feed(Story story, BoxedBug bug) => throw new NotSupportedException();

        public void Release(Story story, BoxedBug bug) => throw new NotSupportedException();

        public BoxedBug Add(Story story, Bug bug) => throw new NotSupportedException();

        public bool Change(Story story, BoxedBug bug, Nodes nodes) => throw new NotSupportedException();

        public void Read(byte[] block, BugBox box) => throw new NotSupportedException();

        public byte[] Write(BugBox box) => throw new NotSupportedException();
    }

    /// <summary>Has the font "_message", whose letters are 7 wide and 14 high, and notes what is written.</summary>
    internal sealed class SkillPainter : IPainter, IFont
    {
        public List<string> Written { get; } = new List<string>();

        public bool HasFont { get; set; } = true;

        public int Height => 14;

        public IFont Font(string name) => HasFont && name == "_message" ? this : null;

        public int Width(string text) => text.Length * 7;

        public int Line(List<Cutout> to, string text, int x, int y, Vector4 color)
        {
            Written.Add($"{text} at {x} {y}" + (color == Vector4.One ? "" : " in another colour"));
            return Width(text);
        }

        public int Cut(List<Cutout> to, string text, int x, int y, int width, Vector4 color) =>
            throw new NotSupportedException();

        public void Middle(List<Cutout> to, string text, int x, int y, int width, int height, Vector4 color) =>
            throw new NotSupportedException();

        public int Flow(List<Cutout> to, string text, in TextRoom room, Vector4 color, int shown = int.MaxValue) =>
            throw new NotSupportedException();

        public bool Picture(List<Cutout> to, string name, Vector2 from, Vector2? size, Vector4 color) =>
            throw new NotSupportedException();

        public bool Part(
            List<Cutout> to, string name, Vector2 from, Vector2 partFrom, Vector2 size, Vector4? color = null) =>
            throw new NotSupportedException();

        public bool Frame(List<Cutout> to, string name, Vector2 from, Vector2 size) =>
            throw new NotSupportedException();

        public void GoTo(string name, int frame) => throw new NotSupportedException();

        public void Advance(float seconds) => throw new NotSupportedException();
    }

    /// <summary>Notes what the machine is asked for.</summary>
    internal sealed class SkillMachine : IMachine
    {
        private readonly List<string> said;

        public SkillMachine(List<string> said) => this.said = said;

        public void Play(SoundCue cue) => said.Add(
            cue.Source == null && cue.Place == null && cue.Volume == 1f && !cue.IsLooped
                ? "sound " + cue.Name : "sound from somewhere " + cue.Name);

        public void MovePointer(Vector2 place) =>
            said.Add(FormattableString.Invariant($"pointer to {place.X} {place.Y}"));

        public void Hush(Entity source) => throw new NotSupportedException();

        public void Quit() => throw new NotSupportedException();

        public void Photograph(int width, int height, Action<Picture> taken) => throw new NotSupportedException();
    }

    /// <summary>Buttons that a test holds.</summary>
    internal sealed class SkillKeys : IKeys
    {
        public Dictionary<string, ButtonState> Buttons { get; } =
            new Dictionary<string, ButtonState>(StringComparer.OrdinalIgnoreCase);

        public int InUse => 0;

        public IReadOnlyList<string> Choosable => throw new NotSupportedException();

        public ButtonState Button(string name) => Buttons.GetValueOrDefault(name);

        public void Press(string key) => throw new NotSupportedException();

        public void Release(string key) => throw new NotSupportedException();

        public string Line(int set, int key) => throw new NotSupportedException();

        public void Bind(string key, string line) => throw new NotSupportedException();

        public void Bind(int key, string line) => throw new NotSupportedException();

        public bool Push() => throw new NotSupportedException();

        public void Remove(int set) => throw new NotSupportedException();

        public void Restore() => throw new NotSupportedException();

        public IReadOnlyList<string> KeysOf(string line) => throw new NotSupportedException();

        public IReadOnlyList<string> FirstKeysOf(string line) => throw new NotSupportedException();

        public void Choose(string line, IReadOnlyList<string> keys) => throw new NotSupportedException();
    }

    /// <summary>What the player points at is nobody's business here, but for what he chooses for.</summary>
    internal sealed class SkillAhead : ILeaderAheadRun
    {
        public bool IsForSkill { get; set; }

        public Entity PointedAt => null;

        public void Frame(bool isTurning) => throw new NotSupportedException();
    }

    /// <summary>A map that has a name and nothing else.</summary>
    internal sealed class SkillMap : IMap
    {
        public string Name => "harbour";

        public IReadOnlyList<IReadOnlyDictionary<string, string>> Things => throw new NotSupportedException();

        public string ThingsText => throw new NotSupportedException();

        public IReadOnlyList<Body> Bodies => throw new NotSupportedException();

        public IReadOnlyList<Face> Faces => throw new NotSupportedException();

        public IReadOnlyList<FogBody> Fogs => throw new NotSupportedException();

        public ILightmaps Light() => throw new NotSupportedException();

        public ISight Sight() => throw new NotSupportedException();

        public Vector3 LightAt(Vector3 place, Lights lights) => throw new NotSupportedException();
    }
}

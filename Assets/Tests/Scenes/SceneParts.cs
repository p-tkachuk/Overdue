using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Overdue.Animations;
using Overdue.Asking;
using Overdue.Collision;
using Overdue.Files;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Movers;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>The files of scripts, by their paths in any case.</summary>
    internal sealed class SceneFiles : IGameFiles
    {
        public Dictionary<string, byte[]> All { get; } =
            new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

        public string Folder => throw new NotSupportedException();

        public bool TryRead(string path, out byte[] file) => All.TryGetValue(path.Replace('\\', '/'), out file);

        public bool TryFind(string path, out string place) => throw new NotSupportedException();

        public IReadOnlyList<string> List(string folder, string ending) => throw new NotSupportedException();

        public IReadOnlyList<string> Folders(string folder) => throw new NotSupportedException();
    }

    /// <summary>A table of commands, which notes what it is asked to run.</summary>
    internal sealed class SceneTable : ICommands
    {
        private readonly List<string> said;
        private readonly Dictionary<string, Action<ICall>> known =
            new Dictionary<string, Action<ICall>>(StringComparer.OrdinalIgnoreCase);

        public SceneTable(List<string> said) => this.said = said;

        public void Add(string name, Action<ICall> command) => known.Add(name, command);

        public bool Has(string name) => known.ContainsKey(name);

        public bool Run(ICall call)
        {
            said.Add("now " + string.Join(
                "|", Enumerable.Range(0, call.Count).Select(call.Text).Prepend(call.Name)));
            if (!known.TryGetValue(call.Name, out Action<ICall> command))
            {
                return false;
            }

            command(call);
            return true;
        }

        /// <summary>A line with blanks between its words.</summary>
        public void Say(string line) => known[line.Split(' ')[0]](new SceneCall(line.Split(' ')));
    }

    /// <summary>
    /// A line as a dialog has it. A word that begins with "@" is a text variable of that name, and "number" a variable
    /// that has <see cref="NUMBER"/>.
    /// </summary>
    internal sealed class SceneCall : ICall
    {
        public const int NUMBER = 2;

        private readonly string[] words;

        public SceneCall(string[] words) => this.words = words;

        public static Dictionary<string, string> Variables { get; } =
            new Dictionary<string, string> { ["@one$"] = "first", ["@two$"] = "second" };

        public string Name => words[0];

        public int Count => words.Length - 1;

        public string Rest => string.Join(" ", words.Skip(1));

        public string Text(int index) => Variables.TryGetValue(Word(index), out string text) ? text : Word(index);

        public double Number(int index) =>
            Word(index) == "number" ? NUMBER
                : double.TryParse(Word(index), NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                ? number : 0.0;

        public string Word(int index) => index < Count ? words[index + 1] : "";

        public void Answer(int index, double value) => throw new NotSupportedException();

        public void Answer(int index, string text) => throw new NotSupportedException();
    }

    /// <summary>Notes what is asked for, and runs what a test has set for an entry.</summary>
    internal sealed class SceneRequests : IRequests
    {
        private readonly List<string> said;

        public SceneRequests(List<string> said) => this.said = said;

        public Dictionary<string, Action> Entries { get; } = new Dictionary<string, Action>();

        public void RunLine(string line) => said.Add("line " + line);

        public void RunEntry(string entry)
        {
            said.Add("entry " + entry);
            if (Entries.TryGetValue(entry, out Action run))
            {
                run();
            }
        }

        public void Go(string mapName, string start) => throw new NotSupportedException();

        public void Fight(string battle) => throw new NotSupportedException();

        public void Talk(Entity with, string entry) => throw new NotSupportedException();

        public void PickUp(Entity thing) => throw new NotSupportedException();

        public void Say(string message) => throw new NotSupportedException();

        public void Throw(Vector3 speed) => throw new NotSupportedException();
    }

    /// <summary>Makes all but the class "nobody", and names sequences by numbers: 7 and "b" are "seven_b".</summary>
    internal sealed class SceneMakers : ILevels, IAnimations
    {
        public Level Enter(IMap map, Arrival arrival) => throw new NotSupportedException();

        public Entity Make(
            Level level, IReadOnlyDictionary<string, string> words, Vector3 place, Vector3 angles, ISpace ground = null)
        {
            string name = words["classname"];
            if (name == "nobody")
            {
                return null;
            }

            Entity made = level.Add(words, new EntityKind(name, Nature.Character, $"models/{name}.mda"));
            made.PutAt(place, angles);
            made.Lowest = SceneStage.LOWEST;
            made.Highest = SceneStage.HIGHEST;
            made.Stops = Stops.Box;
            made.Look.Model = made.Kind.Model;
            return made;
        }

        public IAnimationsRun Enter(Level level) => throw new NotSupportedException();

        public string NameOf(int number, char letter) =>
            number == 5 ? "five_" + letter : number == 7 ? "seven_" + letter : null;

        public int NumberOf(string sequence) => throw new NotSupportedException();
    }

    /// <summary>The player's own view of the leader, which says where it looks from when it is told to.</summary>
    internal sealed class SceneView : ILeaderViewRun
    {
        private readonly List<string> said;
        private readonly Views views;

        public SceneView(List<string> said, Views views)
        {
            this.said = said;
            this.views = views;
        }

        public float Yaw { get; set; }

        public bool IsFromHisEyes { get; set; }

        /// <summary>Where <see cref="Zip"/> takes it.</summary>
        public Eye Behind { get; set; } = SceneStage.BEHIND;

        public IReadOnlyList<Entity> Near => Array.Empty<Entity>();

        public Entity Unseen => null;

        public void Frame(bool isLed) => throw new NotSupportedException();

        public void Center() => said.Add("center");

        public void Zip()
        {
            said.Add("zip");
            views[Holder.Walking] = Behind;
        }
    }

    /// <summary>The angle of view that all share, which is there at once.</summary>
    internal sealed class SceneLens : ILens
    {
        public float Angle { get; private set; } = SceneStage.FIELD;

        public void Set(float angle, float seconds = 0f, bool isSmooth = false) => Angle = angle;
    }

    /// <summary>Notes the names that are used.</summary>
    internal sealed class SceneMovers : IMoversRun
    {
        private readonly List<string> said;

        public SceneMovers(List<string> said) => this.said = said;

        public void Tick(Entity entity) => throw new NotSupportedException();

        public void Use(Entity used, Entity user) => throw new NotSupportedException();

        public void UseNamed(string name) => said.Add("use " + name);

        public void Touch(Entity met, Entity mover) => throw new NotSupportedException();
    }
}

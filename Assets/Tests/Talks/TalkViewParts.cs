using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Overdue.Asking;
using Overdue.Files;
using Overdue.Leading;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>A table of commands, of the dialogs or of the console.</summary>
    internal sealed class TalkViewTable : ICommands
    {
        private readonly Dictionary<string, Action<ICall>> all =
            new Dictionary<string, Action<ICall>>(StringComparer.OrdinalIgnoreCase);

        public IEnumerable<string> Names => all.Keys.OrderBy(name => name, StringComparer.Ordinal);

        public void Add(string name, Action<ICall> command) => all.Add(name, command);

        public bool Has(string name) => all.ContainsKey(name);

        public bool Run(ICall call)
        {
            bool isThere = all.TryGetValue(call.Name, out Action<ICall> command);
            command?.Invoke(call);
            return isThere;
        }
    }

    /// <summary>A line whose words are parted by blanks. A word that begins with @ is the name of a number.</summary>
    internal sealed class TalkViewCall : ICall
    {
        private readonly string[] words;
        private readonly IReadOnlyDictionary<string, double> numbers;

        public TalkViewCall(string line, IReadOnlyDictionary<string, double> numbers)
        {
            words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            this.numbers = numbers;
            Rest = line.Substring(Name.Length).Trim();
        }

        public string Name => words[0];

        public int Count => words.Length - 1;

        public string Rest { get; }

        public string Text(int index) => Word(index);

        public double Number(int index)
        {
            string word = Word(index);
            return numbers.TryGetValue(word, out double number)
                || double.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out number) ? number : 0;
        }

        public string Word(int index) => index < Count ? words[index + 1] : string.Empty;

        public void Answer(int index, double value) => throw new NotSupportedException("Nothing is to be answered.");

        public void Answer(int index, string text) => throw new NotSupportedException("Nothing is to be answered.");
    }

    /// <summary>
    /// The walking view, which only says which way the player looks, and notes how it was told to take over.
    /// </summary>
    internal sealed class TalkViewWalking : ILeaderViewRun
    {
        public float Yaw { get; set; }

        public bool IsFromHisEyes { get; set; }

        /// <summary>How often it was told to be at its place at once.</summary>
        public int Zips { get; private set; }

        /// <summary>How often it was asked for a frame in between.</summary>
        public int Frames { get; private set; }

        /// <summary>What it does when it is asked for one of the two; null for nothing.</summary>
        public Action GoesOn { get; set; }

        public IReadOnlyList<Entity> Near => throw NotAsked();

        public Entity Unseen => throw NotAsked();

        public void Frame(bool isLed)
        {
            Frames++;
            GoesOn?.Invoke();
        }

        public void Center() => throw NotAsked();

        public void Zip()
        {
            Zips++;
            GoesOn?.Invoke();
        }

        private static Exception NotAsked() => new NotSupportedException("That is for Play.");
    }

    /// <summary>Whom the player has chosen.</summary>
    internal sealed class TalkViewChoice : ILeaderAheadRun
    {
        public bool IsForSkill { get; set; }

        public Entity PointedAt { get; set; }

        public void Frame(bool isTurning) => throw new NotSupportedException("That is for Play.");
    }

    /// <summary>The angle of view, which is there at once. It notes what it was asked.</summary>
    internal sealed class TalkViewLens : ILens
    {
        public float Angle { get; private set; } = 90f;

        /// <summary>The angle, the seconds and whether it goes slowly at its ends, for each time.</summary>
        public List<string> Asked { get; } = new List<string>();

        public void Set(float angle, float seconds, bool isSmooth)
        {
            Angle = angle;
            Asked.Add(FormattableString.Invariant($"{angle} in {seconds}{(isSmooth ? " smooth" : string.Empty)}"));
        }
    }

    /// <summary>Only the file that has the kinds of views.</summary>
    internal sealed class TalkViewFile : IGameFiles
    {
        private const string PATH = "gameflow/caminfo.txt";

        /// <summary>Null for no file.</summary>
        public string Kinds { get; set; }

        public string Folder => throw new NotSupportedException();

        public bool TryRead(string path, out byte[] file)
        {
            bool isThere = Kinds != null && path.Equals(PATH, StringComparison.OrdinalIgnoreCase);
            file = isThere ? Encoding.ASCII.GetBytes(Kinds) : null;
            return isThere;
        }

        public bool TryFind(string path, out string place) => throw new NotSupportedException();

        public IReadOnlyList<string> List(string folder, string ending) => throw new NotSupportedException();

        public IReadOnlyList<string> Folders(string folder) => throw new NotSupportedException();
    }
}

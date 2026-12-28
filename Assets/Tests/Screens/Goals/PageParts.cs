using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Files;
using Overdue.Flow;
using Overdue.Levels;
using Overdue.Menus;
using Overdue.Orders;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Pictures;
using Overdue.Shops;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The frame of the menus, as far as the two pages may ask it.</summary>
    internal sealed class PageDesk : IMenuDesk
    {
        public Story Story { get; set; } = new Story();

        public PageBoard Board { get; } = new PageBoard();

        IControlBoard IMenuDesk.Board => Board;

        public SaveHindrance WhyNotSave => throw new NotSupportedException();

        public void Say(string text, float seconds) => throw new NotSupportedException();

        public void Ask(Question question) => throw new NotSupportedException();

        public void Catch(Action<string> caught) => throw new NotSupportedException();

        public void Close(Action then) => throw new NotSupportedException();
    }

    /// <summary>Each text is its name, with the values behind it: "Quests", "QuestsFor(Sunder)".</summary>
    internal sealed class PageTexts : IGameTexts
    {
        /// <summary>What every text is instead; null for its name.</summary>
        public string Always { get; set; }

        public IReadOnlyList<string> Differing => Array.Empty<string>();

        public string Text(string name, params object[] values) =>
            Always ?? (values == null || values.Length == 0 ? name : $"{name}({string.Join(", ", values)})");

        public bool HasText(string name) => true;

        public byte[] Table(string name) => throw new NotSupportedException();
    }

    /// <summary>The game's files, as bytes by their paths.</summary>
    internal sealed class PageFiles : IGameFiles
    {
        public Dictionary<string, byte[]> All { get; } =
            new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

        public string Folder => throw new NotSupportedException();

        public bool TryRead(string path, out byte[] file) => All.TryGetValue(path, out file);

        public bool TryFind(string path, out string place) => throw new NotSupportedException();

        public IReadOnlyList<string> List(string folder, string ending) => throw new NotSupportedException();

        public IReadOnlyList<string> Folders(string folder) => throw new NotSupportedException();
    }

    /// <summary>
    /// The rules of quests and their records in one. It has goals that a test has put there, of an area or of none in
    /// particular, whatever the story's quests are, and a record for each quest that a test names.
    /// </summary>
    internal sealed class PageQuests : IQuests, IGameRecords
    {
        private readonly Dictionary<string, GameRecord> records =
            new Dictionary<string, GameRecord>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Goals with their areas; null for none in particular.</summary>
        public List<(string Area, Goal Goal)> Listed { get; } = new List<(string, Goal)>();

        public IReadOnlyCollection<GameRecord> All => records.Values;

        /// <summary>The record of a quest.</summary>
        /// <param name="area">Null for a record that says none.</param>
        public void Record(string name, string area)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (area != null)
            {
                values.Add("area", area);
            }

            records[name] = new GameRecord(name, RecordKind.Quest, values);
        }

        public GameRecord Find(string name) =>
            name != null && records.TryGetValue(name, out GameRecord found) ? found : null;

        public IReadOnlyList<Goal> Goals(Quests quests, string area = null) =>
            Listed.Where(one => one.Area == null || area == null || one.Area == area).Select(one => one.Goal).ToArray();

        public void Give(Quests quests, string name) => throw new NotSupportedException();

        public void Complete(Story story, string name) => throw new NotSupportedException();

        public void Cancel(Quests quests, string name) => throw new NotSupportedException();

        public bool SetWorth(LevelWorth worth, string name) => throw new NotSupportedException();
    }

    /// <summary>Has news when a test says so.</summary>
    internal sealed class PageOrders : IStoryOrders
    {
        public bool HasNews { get; set; }

        public IShopVisit Shop => throw new NotSupportedException();

        public bool TakeNews()
        {
            bool has = HasNews;
            HasNews = false;
            return has;
        }

        public void Begin(Story story) => throw new NotSupportedException();

        public void LeaveShop() => throw new NotSupportedException();
    }

    /// <summary>Keeps the names of the sounds, without what all of the interface's begin with.</summary>
    internal sealed class PageMachine : IMachine
    {
        private readonly List<string> heard = new List<string>();

        /// <summary>What was heard since this was asked last: "move okay".</summary>
        public string Heard()
        {
            string all = string.Join(" ", heard);
            heard.Clear();
            return all;
        }

        public void Play(SoundCue cue)
        {
            bool isRight = cue.Place == null && cue.Source == null && !cue.IsLooped && cue.Volume == 1f
                && cue.Kind == SoundKind.Interface;
            string name = cue.Name.Replace("ui/gen/ui_gen_", string.Empty).Replace(".wav", string.Empty);
            heard.Add((isRight ? string.Empty : "wrong ") + (name == "movesel3" ? "move" : name));
        }

        public void MovePointer(Vector2 place) => throw new NotSupportedException();

        public void Photograph(int width, int height, Action<Picture> taken) => throw new NotSupportedException();

        public void Quit() => throw new NotSupportedException();

        public void Hush(Entity source) => throw new NotSupportedException();
    }
}

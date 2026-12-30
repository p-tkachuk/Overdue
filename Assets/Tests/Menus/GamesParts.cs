using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Overdue.Files;
using Overdue.Flow;
using Overdue.Levels;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Pictures;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The frame of the menus as a page sees it. What is asked of it is in the stage's list.</summary>
    internal sealed class GamesDesk : IMenuDesk
    {
        private readonly List<string> asked;

        public GamesDesk(GamesBoard board, List<string> asked)
        {
            Board = board;
            this.asked = asked;
        }

        public Story Story { get; } = new Story();

        public SaveHindrance WhyNotSave { get; set; }

        public IControlBoard Board { get; }

        public bool IsUserFixed { get; set; }

        public bool HasSaved { get; set; }

        /// <summary>What is asked just now; null for nothing.</summary>
        public Question Question { get; private set; }

        /// <summary>What comes when nothing of the menu is there any more.</summary>
        public Action Then { get; private set; }

        public void Say(string text, float seconds) =>
            asked.Add(string.Format(CultureInfo.InvariantCulture, "say {0} for {1}", text, seconds));

        public void Ask(Question question)
        {
            Question = question;
            asked.Add($"ask {question.Title}");
        }

        /// <summary>The player chooses an answer, by its number from the left, from 0.</summary>
        public void Answer(int number)
        {
            Question question = Question;
            Question = null;
            question.Answers[number].Chosen?.Invoke();
        }

        public void Catch(Action<string> caught) => throw new NotSupportedException();

        public void Close(Action then)
        {
            Then = then;
            asked.Add("close");
        }
    }

    /// <summary>Each text is its name, with the values behind it: "GameSaved", "SaveYourGameToSlot(3)".</summary>
    internal sealed class GamesTexts : IGameTexts
    {
        public IReadOnlyList<string> Differing => Array.Empty<string>();

        public string Text(string name, params object[] values) =>
            values == null || values.Length == 0 ? name : $"{name}({string.Join(", ", values)})";

        public bool HasText(string name) => true;

        public byte[] Table(string name) => throw new NotSupportedException();
    }

    /// <summary>The users "bo", "Eve" and "zoe", of whom Eve plays; and numbers.</summary>
    internal sealed class GamesSettings : ISettings
    {
        private readonly List<string> asked;
        private readonly Dictionary<string, float> numbers = new Dictionary<string, float>();
        private readonly List<string> users = new List<string> { "bo", "Eve", "zoe" };

        public GamesSettings(List<string> asked)
        {
            this.asked = asked;
        }

        public int Changes => 0;

        public string User { get; set; } = "Eve";

        /// <summary>How often it was asked who the users are.</summary>
        public int UserReads { get; private set; }

        public IReadOnlyList<string> Users()
        {
            UserReads++;
            return users.ToArray();
        }

        public bool IsUserName(string name) => name.Length > 0 && !name.Contains("*");

        public void Load(string user)
        {
            asked.Add($"load user {user}");
            User = user;
            if (!users.Contains(user))
            {
                users.Add(user);
                users.Sort(StringComparer.OrdinalIgnoreCase);
            }
        }

        public float Number(string name) => numbers.TryGetValue(name, out float number) ? number : 0f;

        public void Set(string name, float value) => numbers[name] = value;

        public void Set(string name, string value) => throw new NotSupportedException();

        public void Add(string name, string start) => throw new NotSupportedException();

        public string Text(string name) => throw new NotSupportedException();

        public float Start(string setting) => throw new NotSupportedException();

        public bool TryRange(string setting, out float lowest, out float highest) => throw new NotSupportedException();

        public void Apply(SettingsFor use) => throw new NotSupportedException();

        public void Save() => throw new NotSupportedException();
    }

    /// <summary>New games, loads and saves, which only are noted, and the saved games that a test puts in.</summary>
    internal sealed class GamesFlow : IFlow, ISavedGames
    {
        private readonly List<string> asked;
        private readonly Queue<Action> toWrite = new Queue<Action>();

        public GamesFlow(List<string> asked)
        {
            this.asked = asked;
        }

        public List<SavedGame> Games { get; } = new List<SavedGame>();

        /// <summary>The widths of the pictures that belong to saved games, by their slots.</summary>
        public Dictionary<int, int> Shots { get; } = new Dictionary<int, int>();

        public bool CanWrite { get; set; } = true;

        /// <summary>Whether a save is written as soon as it is asked for. Else a test does it, by <see cref="Write"/>.</summary>
        public bool WritesAtOnce { get; set; } = true;

        /// <summary>How often the saved games were asked for.</summary>
        public int Reads { get; private set; }

        /// <summary>
        /// Puts one into the slot that was played for so many milliseconds, and written at 4:05:06 and some minutes on
        /// 3 February 2001.
        /// </summary>
        public void Add(int slot, string comment, long played = 0L, int minutes = 0)
        {
            DateTime written = new DateTime(2001, 2, 3, 4, 5, 6).AddMinutes(minutes);
            Games.Add(new SavedGame($"name{slot}", slot, comment, played, written, $"file{slot}"));
        }

        /// <summary>One that the game has made by itself.</summary>
        public void AddAlone(string file, string comment, long played = 0L) =>
            Games.Add(new SavedGame(file, null, comment, played, new DateTime(2001, 2, 3, 4, 5, 6), file + ".sav"));

        public IReadOnlyList<SavedGame> All()
        {
            Reads++;
            return Games.ToArray();
        }

        public Picture PictureOf(SavedGame game) => game.Slot is int slot && Shots.TryGetValue(slot, out int width)
            ? new Picture(width, 1, new byte[width * 4], false)
            : null;

        public bool BeginNewGame(Difficulty difficulty)
        {
            asked.Add($"new game {difficulty}");
            return true;
        }

        public bool Load(string save, string entry = null)
        {
            asked.Add($"load {save}{entry}");
            return true;
        }

        public ISaveOnItsWay Save(int slot, byte[] picture = null)
        {
            asked.Add($"save {slot} with {(picture == null ? "nothing" : string.Join(" ", picture))}");
            var save = new GamesSave();
            toWrite.Enqueue(() =>
            {
                if (CanWrite)
                {
                    Games.RemoveAll(game => game.Slot == slot);
                    Games.Insert(0, new SavedGame(
                        $"name{slot}", slot, "Here\nNow", 60_000L, new DateTime(2002, 1, 1), $"file{slot}"));
                }

                save.IsWritten = CanWrite;
                save.IsOver = true;
            });
            if (WritesAtOnce)
            {
                Write();
            }

            return save;
        }

        /// <summary>The save is written that was asked for first, or cannot be.</summary>
        public void Write() => toWrite.Dequeue()();

        public SaveHindrance WhyNotSave() => throw new NotSupportedException();

        public void Start() => throw new NotSupportedException();

        public void Go(string mapName, string start) => throw new NotSupportedException();

        public IReadOnlyList<SeenScene> SeenScenes() => throw new NotSupportedException();

        public bool Watch(SeenScene scene) => throw new NotSupportedException();

        public Journey Take() => throw new NotSupportedException();

        public void Announce(string mapName) => throw new NotSupportedException();

        public void Enter(Story story, Level level) => throw new NotSupportedException();

        public void Frame() => throw new NotSupportedException();

        public void Leave() => throw new NotSupportedException();

        public void AwaitFiles() => throw new NotSupportedException();

        public void Note(int number, string title, string script) => throw new NotSupportedException();
    }

    internal sealed class GamesSave : ISaveOnItsWay
    {
        public bool IsOver { get; set; }

        public bool IsWritten { get; set; }
    }

    /// <summary>Notes sounds and the end, and keeps what wants a photograph until a test gives it.</summary>
    internal sealed class GamesMachine : IMachine
    {
        private readonly List<string> asked;

        public GamesMachine(List<string> asked)
        {
            this.asked = asked;
        }

        public Action<Picture> Taken { get; private set; }

        public void Play(SoundCue cue)
        {
            bool isEverywhere = cue.Place == null && cue.Source == null;
            bool isRight = cue.Kind == SoundKind.Interface && isEverywhere && cue.Volume == 1f;
            string name = cue.Name.ToLowerInvariant().Replace("ui/gen/ui_gen_", string.Empty);
            asked.Add($"{(isRight ? "sound" : "wrong sound")} {name}");
        }

        public void MovePointer(Vector2 place) =>
            asked.Add(string.Format(CultureInfo.InvariantCulture, "pointer {0},{1}", place.X, place.Y));

        public void Photograph(int width, int height, Action<Picture> taken)
        {
            asked.Add($"photograph {width} {height}");
            Taken = taken;
        }

        public void Quit() => asked.Add("quit");

        public void Hush(Entity source) => throw new NotSupportedException();
    }

    /// <summary>A picture's file is its width and its height.</summary>
    internal sealed class GamesPictures : IPictures
    {
        public Picture Missing => throw new NotSupportedException();

        public Picture Read(string name) => throw new NotSupportedException();

        public Picture Decode(string path, byte[] file) => throw new NotSupportedException();

        public byte[] Write(Picture picture) => new[] { (byte)picture.Width, (byte)picture.Height };
    }
}

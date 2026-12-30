using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Overdue.Flow;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// The part with all it needs made up, and what Play does with it: it takes a journey, leaves the level and enters
    /// the next. The maps are "black", "hall" and "yard". Writes below the temp folder, and deletes that at the end.
    /// </summary>
    internal sealed class FlowStage : IDisposable
    {
        public const string USER = "somebody";

        private readonly string folder = Path.Combine(Path.GetTempPath(), "overdue-flow-" + Guid.NewGuid());

        /// <param name="mapName">The level the player is in; null for none.</param>
        public FlowStage(string mapName = "yard")
        {
            Console = new FlowConsole(Commands);
            // The numbers 12, 300, 13 and 14.
            Texts.All["MapCaptions"] = new byte[]
            {
                12, 0, 9, 9, 9, 9, 9, 9, 44, 1, 9, 9, 9, 9, 9, 9, 13, 0, 9, 9, 9, 9, 9, 9, 14, 0, 9, 9,
            };
            Texts.Texts["MapCaptionOf0"] = "yard";
            Texts.Texts["MapCaptionOf1"] = "Hall";
            Texts.Texts["MapCaptionOf2"] = "yard";
            Texts.Texts["MapCaptionOf3"] = "mill";
            Flow = FlowUnderTest.Create(
                Files, Texts, new FlowMaps("Black", "Hall", "Yard"), Saves, new FlowPictures(),
                new FlowSettings(Settings, () => User), Keys, Console, Commands, Asked, Asked, Holds, Clock, () => Now,
                folder, Dialogs, Choices, Log.Add);
            User = USER;
            if (mapName != null)
            {
                Enter(mapName);
            }
        }

        public IFlow Flow { get; }

        /// <summary>Those of the game.</summary>
        public MadeUpFiles Files { get; } = new MadeUpFiles();

        public MadeUpTables Texts { get; } = new MadeUpTables();

        public FlowSaves Saves { get; } = new FlowSaves();

        public FlowKeys Keys { get; } = new FlowKeys();

        public FlowDialogs Dialogs { get; } = new FlowDialogs();

        public Choices Choices { get; } = new Choices();

        public FlowCommands Commands { get; } = new FlowCommands();

        public FlowConsole Console { get; }

        public FlowRequests Asked { get; } = new FlowRequests();

        public Dictionary<string, string> Settings { get; } = new Dictionary<string, string>();

        /// <summary>Who plays; nobody yet when the part is made, as in the program.</summary>
        public string User { get; set; }

        public Holds Holds { get; } = new Holds();

        public Clock Clock { get; } = new Clock();

        /// <summary>The clock on the wall, in UTC. It begins at the second 1000000000 of the year 1970.</summary>
        public DateTime Now { get; set; } =
            new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(1000000000);

        public List<string> Log { get; } = new List<string>();

        public Story Story { get; private set; } = new Story();

        public Variables Numbers => Story.Variables;

        /// <summary>Puts a save among the files of the game.</summary>
        /// <param name="path">Behind the folder of the saves, without the ending.</param>
        public void Install(string path, string mapName = "hall") =>
            Files.All[$"save/{path}.sav"] = FlowSaves.FileOf(mapName, "comment of " + path);

        /// <summary>The whole path of a file of the program.</summary>
        public string Place(string path) => Path.Combine(folder, path);

        public void Write(string path, byte[] file)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Place(path)));
            File.WriteAllBytes(Place(path), file);
        }

        public byte[] Read(string path)
        {
            AwaitFiles();
            return File.ReadAllBytes(Place(path));
        }

        /// <summary>Another program has a file of ours open, and nobody else can use it until it lets go.</summary>
        public IDisposable Occupy(string path)
        {
            AwaitFiles();
            return new FileStream(Place(path), FileMode.Open, FileAccess.Read, FileShare.None);
        }

        /// <summary>The files that the program has written, by their paths, sorted.</summary>
        public string[] Written()
        {
            AwaitFiles();
            return !Directory.Exists(folder)
                ? new string[0]
                : Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
                    .Select(path => path.Substring(folder.Length + 1).Replace('\\', '/'))
                    .OrderBy(path => path, StringComparer.Ordinal).ToArray();
        }

        /// <summary>Saves into a slot, and waits for the files.</summary>
        /// <returns>Whether the slot has it now.</returns>
        public bool Save(int slot, byte[] picture = null)
        {
            ISaveOnItsWay save = Flow.Save(slot, picture);
            AwaitFiles();
            Assert.That(save.IsOver);
            return save.IsWritten;
        }

        private void AwaitFiles() => Flow.AwaitFiles();

        /// <summary>A line comes, and the console runs once.</summary>
        public void Line(string line)
        {
            Console.Add(line);
            Console.Run();
        }

        /// <summary>The player is in a level, with the story as it is.</summary>
        public void Enter(string mapName) => Flow.Enter(Story, new Level(new EmptyMap(mapName)));

        /// <summary>Goes where the part says, which has to be somewhere.</summary>
        public Journey Travel()
        {
            Journey journey = Flow.Take();
            Assert.That(journey, Is.Not.Null, "There is no journey.");
            Flow.Leave();
            Holds.Clear();
            if (journey.Save != null)
            {
                Story = journey.Save.Story();
            }

            if (journey.IsNew)
            {
                Flow.Announce(journey.MapName);
            }

            Console.Run();
            Enter(journey.MapName);
            return journey;
        }

        /// <summary>Lets frames go by, each of a tenth of a second.</summary>
        public void Pass(double seconds, bool isStill = false)
        {
            for (int frame = 0; frame < Math.Round(seconds / Clock.TICK); frame++)
            {
                Clock.Advance(Clock.TICK, isStill, false);
                Flow.Frame();
            }
        }

        public void Dispose()
        {
            AwaitFiles();
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using NUnit.Framework;
using Overdue.Chance;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Sounds;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// A level that is heard, for the tests: it lets the time pass as the program does, and tells what is heard. All
    /// the player's volumes are 1, and the ear is at the level's middle, unless a test changes that.
    /// </summary>
    internal sealed class SoundStage
    {
        /// <summary>What a loudness may be beside what it should be.</summary>
        public const float NEARLY = 0.005f;

        /// <summary>The frames a second that <see cref="Pass"/> has.</summary>
        public const int RATE = 50;

        private const float SHORT = 0.0001f;

        private ISounds sounds;
        private bool isEntered;

        public SoundStage(int seed = 1)
        {
            Dice = new Dice(seed);
            Level = NewLevel();
            foreach (string kind in new[] { "master", "ambient", "interface", "dialog", "music" })
            {
                Settings.Set($"msound_{kind}volume", "1");
            }
        }

        public Dice Dice { get; }

        public Clock Clock { get; } = new Clock();

        public Heard Heard { get; } = new Heard();

        public SoundStore Store { get; } = new SoundStore();

        public SoundDisk Disk { get; } = new SoundDisk();

        public SoundSettings Settings { get; } = new SoundSettings();

        /// <summary>The player's.</summary>
        public Choices Choices { get; } = new Choices();

        public SoundWalk Walk { get; } = new SoundWalk();

        public Level Level { get; private set; }

        public SoundSpace Space => (SoundSpace)Level.Space;

        /// <summary>What the level is divided into. The passage is open at first.</summary>
        public TwoAreas Areas { get; private set; }

        /// <summary>Where one listens.</summary>
        public Vector3 Ear { get; set; }

        /// <summary>The part, whether it has a level or not.</summary>
        public ISounds Part =>
            sounds ??= SoundsUnderTest.Create(Store, Disk, Settings, Clock, Dice, Heard, Choices);

        /// <summary>The part, which has the level.</summary>
        public ISounds Sounds
        {
            get
            {
                if (!isEntered)
                {
                    isEntered = true;
                    Part.Enter(Level, Walk);
                }

                return Part;
            }
        }

        /// <summary>The names of what is heard now, in the order of the alphabet.</summary>
        public string Names => string.Join(" ", Heard.Sounds.Select(one => one.Sound.Name).OrderBy(name => name));

        /// <summary>The only sound there is.</summary>
        public HeardSound Only
        {
            get
            {
                Assert.That(Heard.Sounds.Count, Is.EqualTo(1), $"sounds in \"{Names}\"");
                return Heard.Sounds[0];
            }
        }

        public HeardSound Of(string name) => Heard.Sounds.Single(one => one.Sound.Name == name);

        public int CountOf(string name) => Heard.Sounds.Count(one => one.Sound.Name == name);

        /// <summary>Something in the level, at a place, with a box of no size.</summary>
        /// <param name="words">Its keys and values in turn.</param>
        public Entity Add(string name, Vector3 place, params string[] words) => Add(name, null, place, words);

        public Entity Add(string name, EntityKind kind, Vector3 place, params string[] words)
        {
            var all = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["classname"] = name };
            for (int index = 0; index < words.Length; index += 2)
            {
                all[words[index]] = words[index + 1];
            }

            Entity entity = Level.Add(all, kind);
            entity.PutAt(place, Vector3.Zero);
            return entity;
        }

        /// <summary>A thing that hums.</summary>
        public Entity AddHum(string sound, Vector3 place, params string[] words)
        {
            Entity entity = Add("target_speaker", place, words);
            entity.Hum = sound;
            return entity;
        }

        public Entity AddLeader(string name = "character_clerk")
        {
            var kind = new EntityKind(name, Nature.Member);
            Entity leader = Add(name, kind, Vector3.Zero);
            leader.Lowest = new Vector3(-16f, -16f, 0f);
            leader.Highest = new Vector3(16f, 16f, 64f);
            Level.Leader = leader;
            return leader;
        }

        /// <summary>The next level, still empty. It is entered when it is first needed.</summary>
        public void BeginLevel()
        {
            Level = NewLevel();
            isEntered = false;
        }

        /// <summary>One frame.</summary>
        /// <param name="hasLevel">False for one while the next level is still being made.</param>
        public void Frame(float seconds = 0f, Halt halt = Halt.Nothing, bool hasLevel = true)
        {
            ISounds part = hasLevel ? Sounds : Part;
            Clock.Advance(seconds, halt != Halt.Nothing, false);
            if (Clock.IsTick)
            {
                Level.Ticks++;
            }

            part.Frame(new Eye(Ear, Vector3.Zero, 90f), halt);
        }

        /// <summary>
        /// One frame in which the level goes on by a tick. Only in such a one it is found out anew who is shut off.
        /// </summary>
        public void Tick() => Frame(Clock.TICK);

        /// <summary>Lets time pass.</summary>
        /// <param name="look">Asked after each frame.</param>
        public void Pass(float seconds, Action look = null, Halt halt = Halt.Nothing)
        {
            for (double left = seconds; left > SHORT; left -= 1.0 / RATE)
            {
                Frame(1f / RATE, halt);
                look?.Invoke();
            }
        }

        /// <summary>
        /// How loud something is that stays where it is, once walls and all have settled; 0 for what is not played.
        /// </summary>
        public float LoudnessOf(SoundCue cue)
        {
            int number = Sounds.Play(cue);
            Pass(0.3f);
            float loudness = Heard.Sounds.Count == 0 ? 0f : Only.Loudness;
            Sounds.End(number);
            Frame();
            return loudness;
        }

        public static void AssertNear(Vector3? actual, Vector3 expected)
        {
            Assert.That(actual, Is.Not.Null, "a place");
            Assert.That(Vector3.Distance(actual.Value, expected), Is.LessThan(0.01f), $"{actual} is not {expected}");
        }

        /// <summary>Says how the floors sound: "#wood", "bricks/plank" and so on.</summary>
        public void WriteFloors(params string[] words) =>
            Disk.Files["textures/textureinfo.dat"] = Encoding.ASCII.GetBytes(string.Join("\r\n", words));

        private Level NewLevel()
        {
            var level = new Level(new EmptyMap("two") { DividedInto = Areas = new TwoAreas() });
            level.OpenPassages.Add(TwoAreas.PASSAGE);
            level.Space = new SoundSpace(level);
            level.Add(new Dictionary<string, string> { ["classname"] = "worldspawn" });
            return level;
        }
    }
}

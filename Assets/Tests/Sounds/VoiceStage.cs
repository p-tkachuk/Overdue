using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Sounds;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>All of this piece in a level, for the tests, with the desk for the sounds.</summary>
    internal sealed class VoiceStage
    {
        /// <summary>The seconds of a frame that <see cref="Pass"/> has.</summary>
        public const float SHORT = 0.01f;

        private IMusic music;
        private IMusic battle;
        private IFaces faces;
        private IVoices voices;
        private Action commands;

        public VoiceStage()
        {
            Desk = new SoundDesk(Clock);
            Settings.Set("subtitles", "0");
        }

        public Clock Clock { get; } = new Clock();

        public SoundDesk Desk { get; }

        public SoundDisk Disk { get; } = new SoundDisk();

        public SoundSettings Settings { get; } = new SoundSettings();

        public Heard Heard { get; } = new Heard();

        public CommandTable Dialogs { get; } = new CommandTable();

        public CommandTable Console { get; } = new CommandTable();

        /// <summary>The level that is played; null for none.</summary>
        public Level Level { get; set; } = NewLevel();

        /// <summary>The place for the music of the levels.</summary>
        public IMusic Music => music ??= VoiceUnderTest.CreateMusic(Desk, Clock);

        /// <summary>That for a battle's.</summary>
        public IMusic Battle => battle ??= VoiceUnderTest.CreateMusic(Desk, Clock, 0f, 1.5f);

        public IFaces Faces => faces ??= VoiceUnderTest.CreateFaces(Clock);

        public IVoices Voices => voices ??= VoiceUnderTest.CreateVoices(Disk, Desk, Faces, Settings, Clock);

        public static Level NewLevel()
        {
            var level = new Level(null);
            level.Add(new Dictionary<string, string> { ["classname"] = "worldspawn" });
            return level;
        }

        /// <summary>Somebody in the level.</summary>
        /// <param name="words">Keys and values in turn.</param>
        public Entity Add(params string[] words)
        {
            var all = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < words.Length; index += 2)
            {
                all[words[index]] = words[index + 1];
            }

            return Level.Add(all);
        }

        public void Write(string path, params string[] lines) =>
            Disk.Files[path] = Encoding.ASCII.GetBytes(string.Join("\r\n", lines));

        /// <summary>
        /// Writes a voice "talk/<paramref name="name"/>.scn" with one mouth, which does what the lines of lips say.
        /// </summary>
        /// <returns>Its name.</returns>
        public string WriteVoice(string name, params string[] lips)
        {
            Write($"sound/talk/{name}.scn", $"soundfile=talk/{name}.mp3", $"actor1=lips/{name}");
            Write($"sound/lips/{name}.lip", lips.Prepend("Frame#,Mouth").ToArray());
            return $"talk/{name}.scn";
        }

        /// <summary>A line of a dialog.</summary>
        public CommandLine Say(params string[] words) => Run(Dialogs, words);

        /// <summary>A line of the console.</summary>
        public CommandLine Send(params string[] words) => Run(Console, words);

        /// <summary>One frame, as the program has them.</summary>
        public void Frame(float seconds = SHORT, Halt halt = Halt.Nothing)
        {
            Clock.Advance(seconds, halt != Halt.Nothing, false);
            Music.Frame(halt);
            battle?.Frame(halt);
            Voices.Frame(halt);
            Faces.Frame(halt);
            commands?.Invoke();
            Desk.Frame(default, halt);
        }

        /// <summary>Lets time pass.</summary>
        /// <param name="look">Asked after each frame.</param>
        public void Pass(float seconds, Action look = null, Halt halt = Halt.Nothing)
        {
            int frames = (int)Math.Round(seconds / SHORT);
            for (int frame = 0; frame < frames; frame++)
            {
                Frame(SHORT, halt);
                look?.Invoke();
            }
        }

        /// <summary>Puts somebody somewhere, without a way there.</summary>
        public static void Put(Entity entity, float x) => entity.PutAt(new Vector3(x, 0f, 0f), Vector3.Zero);

        private CommandLine Run(CommandTable table, string[] words)
        {
            commands ??= VoiceUnderTest.AddCommands(Desk, Music, Heard, Clock, () => Level, Dialogs, Console);
            var line = new CommandLine(words);
            table.Run(line);
            return line;
        }
    }
}

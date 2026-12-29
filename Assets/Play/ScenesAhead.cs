using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdue.Cutscenes;
using Overdue.Dialogs;
using Overdue.Levels;
using Overdue.Sounds;

namespace Overdue.Play
{
    /// <summary>
    /// Knows whom dialogs can bring into a level, by themselves and with the scenes that they call, and has the models of
    /// these read, and the sounds and music that both name. The voices and sparks of a scene are asked for as it begins.
    /// </summary>
    internal sealed class ScenesAhead
    {
        // By these the dialogs ask for a script, whose name comes next.
        private static readonly IReadOnlyCollection<string> CALLS =
            new[] { "playscene", "loopscene", "playambient", "loopambient" };

        // Those among them whose scenes begin with the level.
        private static readonly IReadOnlyCollection<string> CALLS_AT_FIRST = new[] { "playambient", "loopambient" };

        // And by these for somebody, whose class is the second argument.
        private static readonly IReadOnlyCollection<string> MAKERS = new[] { "AI_SpawnEntity", "SpawnEntity2" };

        // And by these for a sound or for music, which come first.
        private static readonly IReadOnlyCollection<string> PLAYERS =
            new[] { "playsound", "loopsound", "cachesound", "playlevelmusic" };

        private const int SCRIPT = 0, CLASS = 1, SOUND = 0;
        private const string FOLDER = "scripts/", ENDING = ".s";

        // The commands of a script by which somebody comes in, by his class, and by which one gets another model.
        private const string COMES_IN = "newent", CHANGES = "swapmdl";

        // And those that make a sound, whose name comes first.
        private static readonly IReadOnlyCollection<string> SOUNDERS =
            new[] { "soundonce", "soundloop", "soundcenter", "soundcenterloop" };

        // Longer than any script.
        private const float WHOLE = 100000f;

        private readonly Parts parts;
        private readonly IDialogs dialogs;
        private readonly ICutscenes cutscenes;
        private readonly ModelsAhead models;
        private readonly ISounds sounds;

        // The models of the scenes that begin with the level on its way.
        private IReadOnlyList<string> first = Array.Empty<string>();

        public ScenesAhead(Parts parts, IDialogs dialogs, ICutscenes cutscenes, ModelsAhead models, ISounds sounds)
        {
            this.parts = parts;
            this.dialogs = dialogs;
            this.cutscenes = cutscenes;
            this.models = models;
            this.sounds = sounds;
        }

        /// <summary>
        /// Asks for what the scenes need that begin with a level. May be asked from any thread, while the level is on its
        /// way. Whatever is wrong with them, the level comes all the same.
        /// </summary>
        /// <param name="files">Those of the dialogs that will be open in the level.</param>
        public void AskForFirst(IReadOnlyCollection<string> files)
        {
            first = Array.Empty<string>();
            try
            {
                Ask(Called(files, CALLS_AT_FIRST, SCRIPT).SelectMany(CommandsOf).ToArray());
            }
            catch (Exception problem)
            {
                parts.Log($"Nothing is read ahead for the first scenes of this level: {problem.Message}");
            }
        }

        /// <summary>The second step for them, when all that was asked for has been read.</summary>
        public void AskForPicturesOfFirst()
        {
            foreach (string model in first)
            {
                models.AskForPictures(model);
            }
        }

        /// <summary>The steps for <see cref="ReadingOn"/>. May be asked from any thread.</summary>
        /// <param name="files">Those of the dialogs that are open in the level.</param>
        public IEnumerable<Action> Find(IReadOnlyCollection<string> files)
        {
            ICutsceneCommand[] commands = Called(files, CALLS, SCRIPT).SelectMany(CommandsOf).ToArray();
            return Called(files, MAKERS, CLASS).Select(models.ModelOf).Concat(commands.Select(ModelOf))
                .Where(ModelsAhead.IsOfFile).Distinct().SelectMany(models.Steps)
                .Concat(commands.Where(IsSound).Select(NameOf).Concat(Called(files, PLAYERS, SOUND))
                    .Distinct(StringComparer.OrdinalIgnoreCase).Select(name => (Action)(() => sounds.Ahead(name))));
        }

        private void Ask(IReadOnlyCollection<ICutsceneCommand> commands)
        {
            first = commands.Select(ModelOf).Where(ModelsAhead.IsOfFile).Distinct().ToArray();
            foreach (string model in first)
            {
                models.Ask(model);
            }

            foreach (string sound in commands.Where(IsSound).Select(NameOf))
            {
                sounds.Ahead(sound);
            }
        }

        private IEnumerable<string> Called(
            IEnumerable<string> files, IReadOnlyCollection<string> commands, int argument) => files
            .SelectMany(file => dialogs.CalledWith(file, commands, argument)).Distinct(StringComparer.OrdinalIgnoreCase);

        private IEnumerable<ICutsceneCommand> CommandsOf(string script)
        {
            // A playing that nobody sees, all in one step.
            IPlayback playback = Read(script)?.Play();
            playback?.StartBesideTheGame();
            playback?.Step(WHOLE);
            return playback?.TakeCommands(null) ?? Array.Empty<ICutsceneCommand>();
        }

        // Null for a command that brings in none.
        private string ModelOf(ICutsceneCommand command) => command.Name == COMES_IN ? models.ModelOf(command.Text(0))
            : command.Name == CHANGES ? command.Text(0) : null;

        private static bool IsSound(ICutsceneCommand command) =>
            SOUNDERS.Contains(command.Name) && !string.IsNullOrEmpty(NameOf(command));

        private static string NameOf(ICutsceneCommand command) => command.Text(SOUND);

        // Null for one that is not there or broken. Who plays it says so.
        private ICutscene Read(string script)
        {
            string ending = script.EndsWith(ENDING, StringComparison.OrdinalIgnoreCase) ? string.Empty : ENDING;
            try
            {
                return parts.Files.TryRead(FOLDER + script + ending, out byte[] file) ? cutscenes.Read(file) : null;
            }
            catch (InvalidDataException)
            {
                return null;
            }
        }
    }
}

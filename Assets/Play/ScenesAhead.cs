using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdue.Cutscenes;
using Overdue.Dialogs;
using Overdue.Levels;

namespace Overdue.Play
{
    /// <summary>
    /// Knows whom dialogs can bring into a level, by themselves and with the scenes that they call, and has the models of
    /// these read. The sounds and sparks of a scene are asked for as it begins.
    /// </summary>
    internal sealed class ScenesAhead
    {
        // By these the dialogs ask for a script, whose name comes next.
        private static readonly IReadOnlyCollection<string> CALLS =
            new[] { "playscene", "loopscene", "playambient", "loopambient" };

        // And by these for somebody, whose class is the second argument.
        private static readonly IReadOnlyCollection<string> MAKERS = new[] { "AI_SpawnEntity", "SpawnEntity2" };

        private const int SCRIPT = 0, CLASS = 1;
        private const string FOLDER = "scripts/", ENDING = ".s";

        // The commands of a script by which somebody comes in, by his class, and by which one gets another model.
        private const string COMES_IN = "newent", CHANGES = "swapmdl";

        // Longer than any script.
        private const float WHOLE = 100000f;

        private readonly Parts parts;
        private readonly IDialogs dialogs;
        private readonly ICutscenes cutscenes;
        private readonly ModelsAhead models;

        public ScenesAhead(Parts parts, IDialogs dialogs, ICutscenes cutscenes, ModelsAhead models)
        {
            this.parts = parts;
            this.dialogs = dialogs;
            this.cutscenes = cutscenes;
            this.models = models;
        }

        /// <summary>The steps for <see cref="ReadingOn"/>. May be asked from any thread.</summary>
        /// <param name="files">Those of the dialogs that are open in the level.</param>
        public IEnumerable<Action> Find(IReadOnlyCollection<string> files) =>
            Called(files, MAKERS, CLASS).Select(models.ModelOf).Concat(Called(files, CALLS, SCRIPT).SelectMany(ModelsOf))
                .Where(ModelsAhead.IsOfFile).Distinct().SelectMany(models.Steps);

        private IEnumerable<string> Called(
            IEnumerable<string> files, IReadOnlyCollection<string> commands, int argument) => files
            .SelectMany(file => dialogs.CalledWith(file, commands, argument)).Distinct(StringComparer.OrdinalIgnoreCase);

        private IEnumerable<string> ModelsOf(string script)
        {
            // A playing that nobody sees, all in one step.
            IPlayback playback = Read(script)?.Play();
            playback?.StartBesideTheGame();
            playback?.Step(WHOLE);
            return (playback?.TakeCommands(null) ?? Array.Empty<ICutsceneCommand>())
                .Select(command => command.Name == COMES_IN ? models.ModelOf(command.Text(0))
                    : command.Name == CHANGES ? command.Text(0) : null);
        }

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

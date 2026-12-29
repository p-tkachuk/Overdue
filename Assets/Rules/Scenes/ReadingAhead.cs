using System;
using System.Collections.Generic;
using Overdue.Cutscenes;

namespace Overdue.Scenes
{
    /// <summary>
    /// Has all read that a script will ask for, as it begins. What is only read when it is needed holds up the frame.
    /// </summary>
    internal sealed class ReadingAhead
    {
        // Longer than any script.
        private const float WHOLE = 100000f;

        // Where the file of a plume stands.
        private const int FILE_OF_PLUME = 4;

        private readonly ICutscenes cutscenes;
        private readonly BeamPaints paints;

        // What is read for a command, by its name, which is in lower case.
        private readonly Dictionary<string, Action<ICutsceneCommand>> readers;

        public ReadingAhead(ICutscenes cutscenes, EffectParts parts, BeamPaints paints)
        {
            this.cutscenes = cutscenes;
            this.paints = paints;
            Action<ICutsceneCommand> sound = command => parts.Sounds.Ahead(command.Text(0));
            readers = new Dictionary<string, Action<ICutsceneCommand>>
            {
                ["soundonce"] = sound,
                ["soundloop"] = sound,
                ["soundcenter"] = sound,
                ["soundcenterloop"] = sound,
                ["playdialogue"] = command => parts.Voices.Ahead(command.Text(0)),
                ["np"] = command => parts.Particles.Ahead(command.Text(FILE_OF_PLUME)),
                ["npsimple"] = command => parts.Particles.Ahead(command.Text(0)),
                ["beam"] = AheadForBeam,
            };
        }

        /// <returns>All commands that the script has.</returns>
        public IReadOnlyList<ICutsceneCommand> Read(ICutscene script)
        {
            // A second playing that nobody sees, all in one step.
            IPlayback playback = script.Play();
            playback.StartBesideTheGame();
            playback.Step(WHOLE);
            IReadOnlyList<ICutsceneCommand> commands = playback.TakeCommands(null);
            foreach (ICutsceneCommand command in commands)
            {
                if (readers.TryGetValue(command.Name, out Action<ICutsceneCommand> read))
                {
                    read(command);
                }
            }

            return commands;
        }

        private void AheadForBeam(ICutsceneCommand command)
        {
            if (cutscenes.Beam(command.Arguments) is IBeam beam)
            {
                paints.Ahead(beam.Picture);
            }
        }
    }
}

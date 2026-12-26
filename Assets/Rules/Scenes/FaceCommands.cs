using System.Collections.Generic;
using Overdue.Cutscenes;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Sounds;

namespace Overdue.Scenes
{
    /// <summary>The commands of scripts for what somebody says and for what his face does.</summary>
    internal sealed class FaceCommands
    {
        // Where the arguments stand.
        private const int OTHER = 2;
        private const int RATE = 1;
        private const int WAY = 2;
        private const int SHARE = 3;

        // Instead of a rate: the channel is shut, and at once.
        private const string OFF = "off";

        private readonly IVoices voices;
        private readonly IFaces faces;
        private readonly Finder finder;

        public FaceCommands(IVoices voices, IFaces faces, Finder finder)
        {
            this.voices = voices;
            this.faces = faces;
            this.finder = finder;
        }

        public void AddTo(CommandBook book)
        {
            book.AddForSomebody("playdialogue", Speak);
            book.AddForSomebody("morphmod", (run, grip, command) => Move(grip.Entity, command, 1f, true));
            book.AddForSomebody("morphmodex", (run, grip, command) =>
                Move(grip.Entity, command, command.Has(SHARE) ? command.Real(SHARE) : 1f, false));
        }

        private void Speak(ScriptRun run, Grip grip, ICutsceneCommand command)
        {
            if (run.IsSkipped)
            {
                return;
            }

            var who = new List<Entity> { grip.Entity };
            if (command.Has(OTHER))
            {
                string name = command.Text(OTHER);
                who.Add(finder.ByEntry(name) ?? finder.ByClass(name));
            }

            int number = voices.Speak(command.Text(0), who);
            run.Once?.AddVoice(number);
        }

        private void Move(Entity whose, ICutsceneCommand command, float share, bool isAlone)
        {
            int channel = command.Whole(0);
            if (channel < 0 || channel >= FaceChannel.COUNT)
            {
                return;
            }

            if (Finder.IsSame(command.Text(RATE), OFF))
            {
                faces.Clear(whose, channel);
                return;
            }

            float rate = command.Real(RATE);
            if (command.Whole(WAY) % 2 == 0)
            {
                faces.Open(whose, channel, rate, share);
            }
            else
            {
                faces.Shut(whose, channel, rate, share);
            }

            if (isAlone)
            {
                faces.ShutOthers(whose, channel, rate);
            }
        }
    }
}

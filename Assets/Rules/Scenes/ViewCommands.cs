using System.Numerics;
using Overdue.Cutscenes;
using Overdue.Holding;
using Overdue.Showing;

namespace Overdue.Scenes
{
    /// <summary>
    /// The commands of scripts for what comes over the whole view, and for somebody who shakes alone.
    /// </summary>
    internal sealed class ViewCommands
    {
        // Where the numbers of a quake stand. What is before them means nothing.
        private const int TURN = 1;
        private const int ALONG = 4;

        private readonly Veil veil;
        private readonly ViewQuake quake;
        private readonly Trembles trembles;
        private readonly Views views;

        public ViewCommands(Veil veil, ViewQuake quake, Trembles trembles, Views views)
        {
            this.veil = veil;
            this.quake = quake;
            this.trembles = trembles;
            this.views = views;
        }

        public void AddTo(CommandBook book)
        {
            book.Add("flash", (run, command) =>
                veil.GoTo(ColorCodes.AlphaLowest(command.Text(0)), run.IsSkipped ? 0f : command.Real(1)));
            book.Add("flashstyle", (run, command) => veil.IsAdded = command.Whole(0) != 0);
            book.Add("equake", Shake);
            book.AddForSomebody("entquake", (run, grip, command) => trembles.Set(grip.Entity, command.Three(0)));
        }

        private void Shake(ScriptRun run, ICutsceneCommand command)
        {
            Vector3 turn = command.Three(TURN);
            Vector3 along = command.Three(ALONG);

            // In a scene that is skipped nothing begins to shake, but what shakes still comes to rest.
            if (!run.IsSkipped || (turn == Vector3.Zero && along == Vector3.Zero))
            {
                quake.Start(turn, along, CameraAngles(run));
            }
        }

        private Vector3 CameraAngles(ScriptRun run) => run.Order.IsAmbient ? views[Holder.Walking].Angles
            : run.Playback.AnglesOf(run.Playback.Camera);
    }
}

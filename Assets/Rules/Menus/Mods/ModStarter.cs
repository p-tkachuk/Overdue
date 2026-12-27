using System;
using Overdue.Files;
using Overdue.Flow;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>
    /// Leads from the menu to what the player starts on the page. That ends the game that he plays, so he is asked
    /// first when something of it would be lost.
    /// </summary>
    internal sealed class ModStarter
    {
        private const string OKAY = "ui/gen/ui_gen_okay.wav", MOVE = "ui/gen/ui_gen_movesel3.wav";

        private readonly IGameTexts texts;
        private readonly IMachine machine;
        private IMenuDesk desk;

        public ModStarter(IGameTexts texts, IMachine machine)
        {
            this.texts = texts;
            this.machine = machine;
        }

        /// <summary>The menu opens.</summary>
        public void Open(IMenuDesk desk) => this.desk = desk;

        /// <summary>A row was chosen, which is only heard.</summary>
        public void Choose() => Play(MOVE);

        /// <param name="begin">Asked when nothing of the menu is there any more.</param>
        public void StartGame(Action begin) => Start(
            begin, "PlayArcadeGame", "PlayArcadeGameWarning", "PlayArcadeGameQuestion", "PlayArcadeGameYesHelp");

        /// <param name="begin">Asked when nothing of the menu is there any more.</param>
        public void StartScene(Action begin) => Start(
            begin, "ViewCinematic", "AbortGameWarning", "ViewCinematicQuestion", "ViewCinematicYesHelp");

        private void Start(Action begin, string title, string text, string help, string yesHelp)
        {
            Play(OKAY);
            if (desk.WhyNotSave == SaveHindrance.NoGame || desk.HasSaved)
            {
                desk.Close(begin);
                return;
            }

            desk.Ask(new Question(
                texts.Text(title), texts.Text(text), texts.Text(help),
                new Answer(texts.Text("Yes"), texts.Text(yesHelp), () => desk.Close(begin)),
                new Answer(texts.Text("No"), texts.Text("KeepPlayingTheCurrentGame"), null)));
        }

        private void Play(string sound) => machine.Play(SoundCue.Everywhere(sound, kind: SoundKind.Interface));
    }
}

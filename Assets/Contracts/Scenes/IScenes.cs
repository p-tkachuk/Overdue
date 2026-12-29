using System;
using System.Collections.Generic;
using Overdue.Cutscenes;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Movers;
using Overdue.Showing;

namespace Overdue.Scenes
{
    /// <summary>
    /// The scenes of the game: scripts that move who is in the level, and the view, and have commands carried out.
    /// Kept by the part Scenes, one for the program; asked by Play, by whoever lets a scene be skipped, by battles, and
    /// by a tool that lists the scripts. Dialogs and the console ask for scenes by commands, which this part adds to
    /// their tables. All is asked from the thread that the level runs on.
    /// </summary>
    public interface IScenes
    {
        /// <summary>
        /// Told of each script that is played as a scene, with the name of its file as it was asked for, when it is
        /// sure to begin, and before anything of it is done: what a save says in that moment is from before the scene.
        /// Not told of one that takes over from another. Null when nobody wants to know.
        /// </summary>
        Action<ICutscene, string> Beginning { get; set; }

        /// <summary>
        /// Told when a scene that is over begins to take the view back bit by bit, just before the place is read to
        /// which it goes: that of the view that would be shown without scenes. So whoever has that view can put it where
        /// it is to be. Null when nobody wants to know.
        /// </summary>
        Action GlidingBack { get; set; }

        /// <summary>
        /// Whether <see cref="Skip"/> would do anything now. The player's wish, and whether he may
        /// (<see cref="Settings.Choices.CanSkipScenes"/>), are for others to look after.
        /// </summary>
        bool CanSkip { get; }

        /// <summary>
        /// The battle that goes on, for the commands of its scripts. Set by it as it begins, and null again when it is
        /// over.
        /// </summary>
        ISceneFight Fight { get; set; }

        /// <summary>
        /// Another story begins, or that of a save goes on: the black bars that a dialog has left are gone. Asked while
        /// there is no level.
        /// </summary>
        void BeginStory();

        /// <summary>
        /// Takes up a level, one just made or one of a save, whose <see cref="Level.AmbientScenes"/> then begin again.
        /// </summary>
        /// <param name="movers">For the things that a script uses by their name.</param>
        /// <param name="view">The view to which one glides back after a scene.</param>
        void Enter(Level level, IMoversRun movers, ILeaderViewRun view);

        /// <summary>The level is left: all that plays is gone, and nothing is run or given back.</summary>
        void Leave();

        /// <summary>Begins to play a script.</summary>
        /// <returns>Null when it is not played; <see cref="SceneOrder.Then"/> has run already in that case.</returns>
        IScene Play(SceneOrder order);

        /// <summary>
        /// Ends all scenes here and now, without <see cref="SceneOrder.Then"/>. Scripts that play beside the game go on
        /// (<see cref="SceneOrder.IsAmbient"/>).
        /// </summary>
        void StopAll();

        /// <summary>
        /// One tick, after <see cref="Level.Ticks"/> has gone up and after all else that goes by ticks has moved.
        /// </summary>
        void Tick();

        /// <summary>
        /// One frame, of the clock's length: writes into <see cref="Showing.Views"/>, for
        /// <see cref="Holding.Holder.Scene"/>, where a scene looks from. After the tick of this frame and after the
        /// leader's own view, and before anybody chooses whose view is shown.
        /// </summary>
        void Frame();

        /// <summary>
        /// One frame, of the clock's length, of what scenes and dialogs let one see for a moment: writes
        /// <see cref="Shown.Veil"/>, <see cref="Shown.IsVeilAdded"/>, <see cref="Shown.BarHeight"/> and
        /// <see cref="Shown.WaterSwell"/>, has <see cref="Shown.Eye"/> shake, adds beams to
        /// <see cref="Shown.Patches"/>, and writes into the <see cref="Look"/> of entities. Asked after <see cref="Frame"/>, when all have moved and show what they show
        /// (<see cref="Look.Moment"/>), the view of this frame is in <see cref="Shown.Eye"/>, and the patches of the
        /// frame before are gone; and before the part Particles.
        /// </summary>
        void Show(Shown shown);

        /// <summary>Plays the scenes that <see cref="CanSkip"/> means to their end at once.</summary>
        void Skip();
    }

    /// <summary>The line with which dialogs have scripts follow each other.</summary>
    public static class SceneNames
    {
        private static readonly char[] ENDS = { ' ', ',', '\t' };

        /// <summary>The scripts that a line names, in their order.</summary>
        /// <param name="text">Names with blanks, commas or other signs between them, such as "one &amp; two".</param>
        public static IEnumerable<string> In(string text)
        {
            int at = 0;
            while (at < text.Length)
            {
                if (!IsLetter(text[at]))
                {
                    at++;
                    continue;
                }

                int end = text.IndexOfAny(ENDS, at);
                end = end < 0 ? text.Length : end;
                yield return text.Substring(at, end - at);
                at = end;
            }
        }

        private static bool IsLetter(char sign) => (sign >= 'a' && sign <= 'z') || (sign >= 'A' && sign <= 'Z');
    }

    /// <summary>One playing of a script, for who has asked for it.</summary>
    public interface IScene
    {
        /// <summary>
        /// False once it has ended, was stopped, or has handed over to the next script, and when the level was left.
        /// </summary>
        bool IsPlaying { get; }

        /// <summary>Ends it here and now, without <see cref="SceneOrder.Then"/>.</summary>
        void Stop();
    }

    /// <summary>How a script is to be played.</summary>
    public sealed class SceneOrder
    {
        public SceneOrder(string script)
        {
            Script = script;
        }

        /// <summary>The name of the script, as the game's data writes it.</summary>
        public string Script { get; }

        /// <summary>
        /// Whether it plays beside the game, without the view and without holding the player. Otherwise it is a scene.
        /// </summary>
        public bool IsAmbient { get; set; }

        /// <summary>Whether it goes round and round until it is stopped.</summary>
        public bool Loops { get; set; }

        /// <summary>Whether a scene that is over takes the view back to the player's bit by bit.</summary>
        public bool GlidesBack { get; set; }

        /// <summary>Is run at every end of it, also of each round, and at once if it cannot be played.</summary>
        public Action Then { get; set; }

        /// <summary>
        /// The two between whom it is played: some of its places may be written as seen from them, for which only both
        /// together count. Null for a script that is played where it was written.
        /// </summary>
        public Entity Source { get; set; }

        public Entity Target { get; set; }

        /// <summary>
        /// The class of one whom the script makes to stand where <see cref="Source"/> is meant: it gets the source
        /// instead. Null for a script in which whoever is made is meant.
        /// </summary>
        public string StandIn { get; set; }
    }
}

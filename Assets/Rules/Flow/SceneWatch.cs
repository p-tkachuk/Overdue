using Overdue.Holding;
using Overdue.Settings;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Flow
{
    /// <summary>A scene that the player watches once more, from the journey to it until it is over.</summary>
    internal sealed class SceneWatch
    {
        // Another scene can follow the last one so long after it, in seconds of the game's time.
        private const double LONGEST_PAUSE = 2.0;

        private const string PLAY = "ui_playscene ", CHAIN = "ui_chainscripts ";

        // Numbers of the story: the dialogs go by the first, and are to find none of the three afterwards.
        private const string WATCHING = "anox_viewing_a_cinematic";
        private const string WITH_SCREEN = "anox_interface_active";
        private const string IN_GAME = "gamestart";

        private readonly IConsole console;
        private readonly Holds holds;
        private readonly Clock clock;
        private readonly SceneChain chain;
        private readonly Choices choices;

        // Null while none is watched.
        private SeenScene scene;

        // Whether its level is still to come.
        private bool isBefore;

        // Whether any scene has begun, and how long there has been none since. Its script begins some frames after the
        // level is there.
        private bool hasBegun;
        private double pause;

        public SceneWatch(IConsole console, Holds holds, Clock clock, SceneChain chain, Choices choices)
        {
            this.console = console;
            this.holds = holds;
            this.clock = clock;
            this.chain = chain;
            this.choices = choices;
        }

        public bool IsOn => scene != null;

        /// <summary>
        /// The player sets out. A save ends what he watched so far. Scenes lead from map to map, so a way into one does
        /// not, unless he never came to the level of the scene.
        /// </summary>
        /// <param name="watched">The scene that he goes to watch; null for none.</param>
        public void Travel(Journey journey, SeenScene watched)
        {
            if (journey.Save != null || isBefore)
            {
                scene = watched;
                isBefore = watched != null;
                hasBegun = false;
            }
        }

        /// <summary>A level is there. The first one is that of the scene, which is asked for.</summary>
        public void Enter(Story story)
        {
            pause = 0.0;
            if (isBefore)
            {
                isBefore = false;
                story.Variables.Set(WATCHING, 1.0);
                if (choices.PlaysWholeCinematics && chain.From(story.Open.Files, scene.Script) is string all)
                {
                    console.Add(CHAIN + all);
                }

                console.Add(PLAY + scene.Script);
            }
        }

        /// <summary>One frame of a level.</summary>
        /// <param name="isOnHisWay">
        /// Whether the player is about to leave the level. Then it is not over: the way to the menu would come too
        /// late, and he would never get there. It goes on in the next level.
        /// </param>
        /// <returns>Whether it is over with this one.</returns>
        public bool Frame(Story story, bool isOnHisWay)
        {
            if (!IsOn)
            {
                return false;
            }

            if (holds.Of(Things.Leader) == Holder.Scene)
            {
                hasBegun = true;
                pause = 0.0;
                return false;
            }

            pause += clock.Seconds;
            if (!hasBegun || pause <= LONGEST_PAUSE || isOnHisWay)
            {
                return false;
            }

            scene = null;
            story.Variables.Set(WITH_SCREEN, 0.0);
            story.Variables.Set(IN_GAME, 0.0);
            story.Variables.Set(WATCHING, 0.0);
            return true;
        }
    }
}

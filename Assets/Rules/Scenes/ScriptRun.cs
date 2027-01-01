using Overdue.Cutscenes;
using Overdue.Showing;

namespace Overdue.Scenes
{
    /// <summary>One playing of a script.</summary>
    internal sealed class ScriptRun : IScene
    {
        private readonly LevelScenes scenes;

        // Null for a script beside the game.
        private readonly CameraWay camera;

        private WayBack wayBack;

        public ScriptRun(LevelScenes scenes, SceneOrder order, IPlayback playback)
        {
            this.scenes = scenes;
            Order = order;
            Playback = playback;
            camera = order.IsAmbient ? null : new CameraWay(playback, SpaceScenes.Has(order.Script));
            Once = order.IsAmbient || order.Loops ? null : new OnceHeard();
        }

        public SceneOrder Order { get; }

        /// <summary>The name of the script as it was asked for.</summary>
        public string Name => Order.Script;

        public IPlayback Playback { get; }

        public Cast Cast { get; } = new Cast();

        public bool IsPlaying { get; private set; } = true;

        /// <summary>The one that has taken over from this one; null for none.</summary>
        public ScriptRun Follower { get; private set; }

        /// <summary>Whether it is over but for the view, which is on its way back to the player's.</summary>
        public bool IsGliding => wayBack != null;

        /// <summary>Whether it is played to its end at once now. Its way back is not shown then.</summary>
        public bool IsSkipped { get; set; }

        /// <summary>
        /// What it has begun, and the scripts from which it has taken over, that a skip ends; null for one that cannot
        /// be skipped.
        /// </summary>
        public OnceHeard Once { get; private set; }

        /// <summary>Whether its view is there to be seen, if no scene began after it.</summary>
        public bool IsShown => !Order.IsAmbient && !(IsGliding && IsSkipped);

        public bool CanBeSkipped =>
            IsPlaying && !Order.IsAmbient && !Order.Loops && !IsGliding && !PlayedScripts.Has(Name);

        public bool IsBetweenTwo => Order.Source != null && Order.Target != null;

        /// <summary>
        /// One that takes over. When this one is skipped it is too, from its first command, if it can be.
        /// </summary>
        public ScriptRun Next(SceneOrder order, IPlayback playback)
        {
            var next = new ScriptRun(scenes, order, playback) { Once = Once };
            next.IsSkipped = IsSkipped && next.CanBeSkipped;
            return next;
        }

        public bool IsNamed(string name) => Finder.IsSame(Name, name);

        public void Stop() => scenes.Stop(this);

        /// <summary>It is over, was stopped, or its level was left.</summary>
        /// <param name="follower">Who has taken over; null for nobody.</param>
        public void End(ScriptRun follower = null)
        {
            IsPlaying = false;
            Follower = follower;
        }

        /// <summary>Starts it, does all that is due at its start, and puts everybody where it has him.</summary>
        /// <param name="from">What the view is until then.</param>
        public void Begin(Eye from)
        {
            if (Order.IsAmbient)
            {
                Playback.StartBesideTheGame();
            }
            else
            {
                Playback.Start(from.Place, from.Angles, from.FieldOfView);
            }

            if (TryRunCommands())
            {
                Playback.Step(0f);
                scenes.PutAll(this, true);
                camera?.Begin();
            }
        }

        /// <summary>Goes on after the one from which it has taken over, with its first tick.</summary>
        public void BeginAfter(ScriptRun before)
        {
            camera?.BeginFrom(before.camera.Before);
            if (TryRunCommands())
            {
                Tick();
            }
        }

        /// <summary>Goes on by a tick.</summary>
        /// <returns>Whether its end is due: false for one that has stopped itself.</returns>
        public bool Tick()
        {
            bool goesOn = Playback.Step(CutsceneLimits.TICK);
            if (!TryRunCommands())
            {
                return false;
            }

            scenes.PutAll(this, false);
            camera?.Tick();
            return !goesOn;
        }

        public void GoBack(WayBack way) => wayBack = way;

        /// <summary>One frame of its way back.</summary>
        /// <returns>Whether that is over.</returns>
        public bool StepBack(float seconds) => wayBack.Step(seconds);

        /// <summary>Where it is seen from, a share of the time from the last tick to the next one later.</summary>
        public Eye EyeAt(float share) => wayBack?.Eye ?? camera.At(share);

        // Whether it still plays afterwards.
        private bool TryRunCommands()
        {
            foreach (ICutsceneCommand command in Playback.TakeCommands(null))
            {
                scenes.Run(this, command);
                if (!IsPlaying)
                {
                    return false;
                }
            }

            return IsPlaying;
        }
    }
}

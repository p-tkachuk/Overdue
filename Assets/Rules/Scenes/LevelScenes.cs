using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Cutscenes;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Movers;
using Overdue.Showing;

namespace Overdue.Scenes
{
    /// <summary>The scripts of one level: how they begin, go on, and are skipped.</summary>
    internal sealed class LevelScenes
    {
        // A script that would never end is skipped no further than an hour and a half. Scripts that follow one another
        // in a circle have to stop too, though the time of each is short.
        private const float MOST_SECONDS = 5400f;
        private const int MOST_TICKS = (int)(MOST_SECONDS / CutsceneLimits.TICK);

        private readonly Surroundings around;
        private readonly Level level;
        private readonly Action<ICutscene, string> beginning;
        private readonly PlayingScripts playing;
        private readonly ViewBeside viewBeside;
        private readonly Casting casting;
        private readonly Placer placer;
        private readonly Endings endings;
        private readonly CommandBook commands;

        /// <param name="veil">What is over the view, in each level the same one.</param>
        /// <param name="letterbox">The black bars, in each level the same ones.</param>
        /// <param name="beginning">Told of each scene before it begins.</param>
        public LevelScenes(
            Surroundings around, Level level, IMoversRun movers, ILeaderViewRun leaderView, Veil veil,
            Letterbox letterbox, Action<ICutscene, string> beginning)
        {
            this.around = around;
            this.level = level;
            this.beginning = beginning;
            var hold = new SceneHold(around.Holds);
            playing = new PlayingScripts(level, hold);
            viewBeside = new ViewBeside(around.Views, hold, level, leaderView);
            Effects = new LevelEffects(around, level, veil, letterbox);
            casting = new Casting(level, playing, around, Effects);
            placer = new Placer(level, casting, around);
            endings = new Endings(around, level, leaderView, playing, viewBeside, casting, Chains, Effects);
            Finder = new Finder(level, playing);
            commands = new CommandBook(casting, around);
            new CastingCommands(level, casting, Finder, around).AddTo(commands);
            new ActorCommands(around).AddTo(commands);
            new WorldCommands(level, movers, around).AddTo(commands);
            new BattleCommands(casting).AddTo(commands);
            Effects.AddTo(commands, casting, Finder);
        }

        public Finder Finder { get; }

        public Chains Chains { get; } = new Chains();

        /// <summary>What is heard and seen for a moment.</summary>
        public LevelEffects Effects { get; }

        public bool CanSkip => playing.CanSkip;

        /// <summary>Takes up the level. What played beside the game when its record was made begins again.</summary>
        public void Begin()
        {
            Effects.Begin();
            string[] names = level.AmbientScenes.ToArray();
            level.AmbientScenes.Clear();
            foreach (string name in names.Reverse())
            {
                Play(new SceneOrder(name) { IsAmbient = true, Loops = true });
            }
        }

        /// <summary>Forgets all that plays. Nothing is written into the level any more.</summary>
        public void Leave()
        {
            foreach (ScriptRun run in playing.Now())
            {
                run.End();
            }

            playing.Clear();
            Effects.Music.Leave();
        }

        /// <returns>Null when it is not played.</returns>
        public IScene Play(SceneOrder order)
        {
            if (!playing.CanBegin(order.Script))
            {
                around.Log.Say($"The script {order.Script} plays already.");
            }
            else if (around.Files.TryRead(order.Script, out ICutscene script))
            {
                return Begin(order, script);
            }

            order.Then?.Invoke();
            return null;
        }

        public void Tick()
        {
            Effects.Settle();

            // What begins meanwhile, and who takes over, waits for the next one.
            foreach (ScriptRun run in playing.Now())
            {
                if (run.IsPlaying && !run.IsGliding)
                {
                    Tick(run);
                }
            }
        }

        public void Frame()
        {
            if (playing.HasGlides)
            {
                foreach (ScriptRun run in playing.Now())
                {
                    if (run.IsPlaying && run.IsGliding && run.StepBack(around.Clock.Seconds))
                    {
                        endings.Finish(run);
                    }
                }
            }

            if (playing.Shown is ScriptRun shown)
            {
                around.Views[Holder.Scene] = shown.EyeAt(around.Clock.Share);
            }

            viewBeside.EndFrame();
        }

        /// <summary>Plays the scenes that can be skipped to their end at once.</summary>
        public void Skip()
        {
            ScriptRun[] skipped = playing.Now().Where(run => run.CanBeSkipped).ToArray();
            if (skipped.Length > 0)
            {
                Effects.BeginSkip(skipped.Select(run => run.Once));
            }

            foreach (ScriptRun run in skipped)
            {
                Skip(run);
            }
        }

        /// <summary>Ends a script here and now. Nothing happens to one that does not play any more.</summary>
        public void Stop(ScriptRun run) => endings.Stop(run);

        public void StopAll(Predicate<ScriptRun> isMeant)
        {
            foreach (ScriptRun run in playing.Now())
            {
                if (isMeant(run))
                {
                    Stop(run);
                }
            }
        }

        /// <summary>In the scripts of a name an actor lets go of whom he has, unless that is the leader.</summary>
        public void Unlink(string name, int actor)
        {
            foreach (ScriptRun run in playing.Now())
            {
                if (run.IsNamed(name) && casting.GripOf(run.Cast[actor])?.Entity != level.Leader)
                {
                    casting.LetGo(run.Cast[actor]);
                }
            }
        }

        /// <summary>Carries out a command of a script.</summary>
        public void Run(ScriptRun run, ICutsceneCommand command) => commands.Run(run, command);

        /// <summary>
        /// Puts everybody where a script has him now. With a scene the angle of view goes to that of the script too.
        /// </summary>
        /// <param name="isBeginning">Whether the script only begins, and this is no tick.</param>
        public void PutAll(ScriptRun run, bool isBeginning)
        {
            placer.PutAll(run, isBeginning);
            if (!run.Order.IsAmbient)
            {
                around.Lens.Set(run.Playback.FieldOfView);
            }
        }

        private ScriptRun Begin(SceneOrder order, ICutscene script)
        {
            Effects.Settle();
            IReadOnlyList<ICutsceneCommand> all = Effects.ReadAhead(script);
            if (!order.IsAmbient)
            {
                beginning(script, order.Script);
                Effects.ShowParty();
            }

            if (order.Source != null && order.Target != null)
            {
                script = script.Between(BodyOf(order.Source), BodyOf(order.Target), order.Source == order.Target);
            }

            Eye from = viewBeside.Start;
            var run = new ScriptRun(this, order, script.Play());
            playing.Add(run);
            Effects.Music.Begin(run, all);
            run.Begin(new Eye(from.Place, from.Angles, around.Lens.Angle));
            return run;
        }

        private static Body BodyOf(Entity entity) =>
            new Body(entity.Place, entity.Lowest, entity.Highest, entity.Angles.Y);

        private void Tick(ScriptRun run)
        {
            if (run.Tick())
            {
                endings.End(run);
            }
        }

        private void Skip(ScriptRun run)
        {
            for (int tick = 0; tick < MOST_TICKS; tick++)
            {
                if (!run.CanBeSkipped || run.Playback.Time >= MOST_SECONDS)
                {
                    break;
                }

                run.IsSkipped = true;
                Tick(run);
                run = run.Follower ?? run;
            }

            // One that plays on is seen going back when it is over.
            run.IsSkipped = run.IsSkipped && run.IsGliding;
        }
    }
}

using System.Collections.Generic;
using Overdue.Cutscenes;
using Overdue.Leading;
using Overdue.Levels;

namespace Overdue.Scenes
{
    /// <summary>What becomes of the scripts of a level when they come to their end or are stopped.</summary>
    internal sealed class Endings
    {
        private const string RESTORES_VIEW = "cam_restore";

        private readonly Surroundings around;
        private readonly Level level;
        private readonly ILeaderViewRun leaderView;
        private readonly PlayingScripts playing;
        private readonly ViewBeside viewBeside;
        private readonly Casting casting;
        private readonly Chains chains;
        private readonly LevelEffects effects;

        public Endings(
            Surroundings around, Level level, ILeaderViewRun leaderView, PlayingScripts playing, ViewBeside viewBeside,
            Casting casting, Chains chains, LevelEffects effects)
        {
            this.around = around;
            this.level = level;
            this.leaderView = leaderView;
            this.playing = playing;
            this.viewBeside = viewBeside;
            this.casting = casting;
            this.chains = chains;
            this.effects = effects;
        }

        /// <summary>
        /// A script has come to its end. It begins again, hands over to another one, takes the view back or is over.
        /// </summary>
        public void End(ScriptRun run)
        {
            if (run.Order.Loops)
            {
                effects.EndSmoke(run.Cast, casting);
                run.Order.Then?.Invoke();
                if (run.IsPlaying)
                {
                    run.Playback.StartAgain();
                }
            }
            else if (chains.TryFind(run.Name, out string follower)
                && around.Files.TryRead(follower, out ICutscene script))
            {
                run.Order.Then?.Invoke();
                if (run.IsPlaying)
                {
                    HandOver(run, follower, script);
                }
            }
            else if (!run.Order.IsAmbient && run.Order.GlidesBack
                && level.Leader != null && !leaderView.IsFromHisEyes)
            {
                GoBack(run);
            }
            else
            {
                Finish(run);
            }
        }

        /// <summary>A script is over, and what is to follow runs.</summary>
        public void Finish(ScriptRun run)
        {
            Stop(run);
            run.Order.Then?.Invoke();
        }

        /// <summary>Ends a script here and now. Nothing happens to one that does not play any more.</summary>
        public void Stop(ScriptRun run)
        {
            if (!run.IsPlaying)
            {
                return;
            }

            casting.LetGoOfAll(run.Cast);
            run.End();
            playing.Remove(run);
            effects.ScriptEnded();
            effects.Music.End(run);
            if (!run.Order.IsAmbient)
            {
                viewBeside.SceneEnded();
            }
        }

        private void HandOver(ScriptRun run, string follower, ICutscene script)
        {
            var order = new SceneOrder(follower)
            {
                IsAmbient = run.Order.IsAmbient,
                GlidesBack = run.Order.GlidesBack,
                Then = run.Order.Then,
                Source = run.Order.Source,
                Target = run.Order.Target,
                StandIn = run.Order.StandIn,
            };
            IReadOnlyList<ICutsceneCommand> all = effects.ReadAhead(script);
            ScriptRun next = run.Next(order, script.Play());
            next.Playback.StartAfter(run.Playback);
            IReadOnlyList<Role> others = next.Cast.TakeOver(run.Cast, next.Playback.IsUsed);
            run.End(next);
            playing.Replace(run, next);
            foreach (Role role in others)
            {
                casting.LetGo(role);
            }

            effects.Music.HandOver(run, next, all);
            next.BeginAfter(run);
        }

        // The scene is over but for the view.
        private void GoBack(ScriptRun run)
        {
            casting.LetGoOfAll(run.Cast, level.Leader);
            if (around.Console.Has(RESTORES_VIEW))
            {
                around.Console.Run(new ConsoleCall(RESTORES_VIEW));
                if (!run.IsPlaying)
                {
                    return;
                }
            }

            around.GlidingBack?.Invoke();
            leaderView.Center();
            leaderView.Zip();
            run.GoBack(new WayBack(around.Cutscenes, run.Playback, viewBeside.Now));

            // Whatever has changed it just now, the angle stays that of the scene.
            around.Lens.Set(run.Playback.FieldOfView);
            playing.Update();
        }
    }
}

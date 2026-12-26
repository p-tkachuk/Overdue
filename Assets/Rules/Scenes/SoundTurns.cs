using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Sounds;

namespace Overdue.Scenes
{
    /// <summary>
    /// The sounds that scripts have people make on their channels, where one can wait for the end of the one before it.
    /// </summary>
    internal sealed class SoundTurns
    {
        // Those that wait, in the order in which they came, and the scene that will have begun them.
        private readonly List<(SoundCue Cue, OnceHeard Scene)> waiting = new List<(SoundCue, OnceHeard)>();

        // The loops that scripts have begun, by their numbers. Nothing waits for their end.
        private readonly HashSet<int> loops = new HashSet<int>();

        private readonly Level level;
        private readonly ISounds sounds;

        public SoundTurns(Level level, ISounds sounds)
        {
            this.level = level;
            this.sounds = sounds;
        }

        /// <summary>Begins a sound now, and forgets what waits for its channel.</summary>
        public void Begin(in SoundCue cue, ScriptRun run)
        {
            Forget(cue.Source, cue.Channel);
            Start(cue, run.Once, run.IsSkipped);
        }

        /// <summary>Begins a sound when its channel is free, after all that wait for it already.</summary>
        public void Await(in SoundCue cue, ScriptRun run)
        {
            if (!IsAwaited(cue.Source, cue.Channel) && IsFree(cue.Source, cue.Channel))
            {
                Start(cue, run.Once, run.IsSkipped);
            }
            else if (cue.IsLooped || !run.IsSkipped)
            {
                waiting.Add((cue, run.Once));
            }
        }

        /// <summary>Ends the sound on a channel, and forgets what waits for it.</summary>
        public void Clear(Entity source, int channel)
        {
            Forget(source, channel);
            End(source, channel);
        }

        /// <summary>Forgets what waits of a scene but its loops.</summary>
        public void Skip(OnceHeard scene) => waiting.RemoveAll(one => one.Scene == scene && !one.Cue.IsLooped);

        /// <summary>One frame in which the time goes on: those begin whose turn it is.</summary>
        public void Show()
        {
            for (int at = 0; at < waiting.Count;)
            {
                (SoundCue cue, OnceHeard scene) = waiting[at];
                bool isThere = level.Has(cue.Source);
                if (isThere && !IsFree(cue.Source, cue.Channel))
                {
                    at++;
                    continue;
                }

                waiting.RemoveAt(at);
                if (isThere)
                {
                    Start(cue, scene, false);
                }
            }
        }

        private bool IsAwaited(Entity source, int channel)
        {
            foreach ((SoundCue cue, OnceHeard _) in waiting)
            {
                if (cue.Source == source && cue.Channel == channel)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsFree(Entity source, int channel)
        {
            int number = sounds.Find(source, channel);
            return number == 0 || loops.Contains(number);
        }

        // One that is skipped is not heard, but what it would have ended on its channel ends.
        private void Start(in SoundCue cue, OnceHeard scene, bool isSkipped)
        {
            if (cue.IsLooped)
            {
                loops.RemoveWhere(loop => !sounds.IsHeard(loop));
                loops.Add(sounds.Play(cue));
            }
            else if (isSkipped)
            {
                End(cue.Source, cue.Channel);
            }
            else
            {
                int number = sounds.Play(cue);
                scene?.AddSound(number);
            }
        }

        private void End(Entity source, int channel)
        {
            int number = sounds.Find(source, channel);
            if (number != 0)
            {
                sounds.End(number);
            }
        }

        private void Forget(Entity source, int channel) =>
            waiting.RemoveAll(one => one.Cue.Source == source && one.Cue.Channel == channel);
    }
}

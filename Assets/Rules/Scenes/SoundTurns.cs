using System;
using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Sounds;

namespace Overdue.Scenes
{
    /// <summary>
    /// The sounds that scripts have people make on their channels, where one can wait for the end of the one before it.
    /// Only one waits on a channel: the game leaves out another that comes while one waits already.
    /// </summary>
    internal sealed class SoundTurns
    {
        // Those that wait, in the order in which they came, and the scene that will have begun them.
        private readonly List<(SoundCue Cue, OnceHeard Scene)> waiting = new List<(SoundCue, OnceHeard)>();

        // The loops that scripts have begun, by their numbers, and their names. One that something waits behind ends
        // when it next comes to its end.
        private readonly Dictionary<int, string> loops = new Dictionary<int, string>();
        private readonly List<int> ended = new List<int>();

        // The number of the last cry of each one.
        private readonly Dictionary<Entity, int> cries = new Dictionary<Entity, int>();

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

        /// <summary>
        /// Begins a sound when its channel is free. A loop there goes through to its end once more and makes way then,
        /// but goes on if it is the same that is asked for. While another waits for the channel already, this one is
        /// left out.
        /// </summary>
        public void Await(in SoundCue cue, ScriptRun run)
        {
            if (IsAwaited(cue.Source, cue.Channel))
            {
                return;
            }

            int number = sounds.Find(cue.Source, cue.Channel);
            bool goesOn = cue.IsLooped && loops.TryGetValue(number, out string name)
                && string.Equals(name, cue.Name, StringComparison.OrdinalIgnoreCase);
            if (goesOn || IsFree(cue.Source, cue.Channel))
            {
                Start(cue, run.Once, run.IsSkipped);
            }
            else
            {
                // One that is skipped is not heard, but the loop that it would have ended ends.
                if (loops.Remove(number))
                {
                    sounds.LetEnd(number);
                }

                if (cue.IsLooped || !run.IsSkipped)
                {
                    waiting.Add((cue, run.Once));
                }
            }
        }

        /// <summary>
        /// Has somebody cry out. A cry is beside his channels: it is heard at once, also of somebody who is shut off,
        /// and ends nothing there. Only one cry of his is heard at a time.
        /// </summary>
        public void Cry(in SoundCue cue, ScriptRun run)
        {
            if (cries.Remove(cue.Source, out int before))
            {
                sounds.End(before);
            }

            if (!run.IsSkipped)
            {
                int number = sounds.Play(cue);
                cries[cue.Source] = number;
                run.Once?.AddSound(number);
            }
        }

        /// <summary>
        /// Ends the sound on a channel, and forgets what waits for it. With it goes what nobody has heard yet on the
        /// other channels: the game keeps one sound of each to tell of, and this empties it.
        /// </summary>
        public void Clear(Entity source, int channel)
        {
            Forget(source, channel);
            sounds.Play(new SoundCue(string.Empty, source, 1f, channel: channel));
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

        // One that nobody has heard yet holds no channel: the next takes its place, so that of all that nobody could
        // hear only the last is heard when the passage opens.
        private bool IsFree(Entity source, int channel)
        {
            int number = sounds.Find(source, channel);
            return number == 0 || sounds.IsUnheard(number);
        }

        // One that is skipped is not heard, but what it would have ended on its channel ends.
        private void Start(in SoundCue cue, OnceHeard scene, bool isSkipped)
        {
            if (cue.IsLooped)
            {
                foreach (int loop in loops.Keys)
                {
                    if (!sounds.IsHeard(loop))
                    {
                        ended.Add(loop);
                    }
                }

                foreach (int loop in ended)
                {
                    loops.Remove(loop);
                }

                ended.Clear();
                loops[sounds.Play(cue)] = cue.Name;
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

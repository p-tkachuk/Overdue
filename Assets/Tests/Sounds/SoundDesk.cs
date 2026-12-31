using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Animations;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Sounds;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands for the first piece: it keeps what is asked for, and moves it on as the contract says. How loud a sound
    /// is here goes by what was asked for alone, without distances, walls and the player's volumes.
    /// </summary>
    internal sealed class SoundDesk : ISounds
    {
        private const float LONGEST = 0.1f;

        private readonly Clock clock;
        private bool isHalted;

        public SoundDesk(Clock clock)
        {
            this.clock = clock;
        }

        /// <summary>All that have begun and not ended.</summary>
        public List<DeskSound> Sounds { get; } = new List<DeskSound>();

        /// <summary>All that were ever asked for, in their order.</summary>
        public List<SoundCue> Asked { get; } = new List<SoundCue>();

        /// <summary>The names that somebody wanted to have ready.</summary>
        public List<string> Awaited { get; } = new List<string>();

        /// <summary>The names that no sound has.</summary>
        public HashSet<string> Missing { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>The names of those that nobody has read yet.</summary>
        public HashSet<string> Unread { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>How long a sound lasts that is not named here.</summary>
        public float Usual { get; set; } = 100f;

        public Dictionary<string, float> Lengths { get; } =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        /// <summary>How often <see cref="EndAll"/> was asked.</summary>
        public int EndedAll { get; private set; }

        public DeskSound Of(int number) => Sounds.Single(one => one.Number == number);

        public DeskSound Of(string name) => Sounds.Single(one => one.Cue.Name == name);

        public bool Has(string name) => Sounds.Any(one => one.Cue.Name == name);

        public void Ahead(Level level) => throw new NotSupportedException("Play asks for that.");

        public void Ahead(string name) => Awaited.Add(name);

        public bool IsRead(string name) => !Unread.Contains(name);

        public void Enter(Level level, IAnimationsRun animations) => throw new NotSupportedException("Play does that.");

        public void Leave() => throw new NotSupportedException("Play does that.");

        public int Play(in SoundCue cue)
        {
            if (string.IsNullOrEmpty(cue.Name) || Missing.Contains(cue.Name))
            {
                return 0;
            }

            Asked.Add(cue);
            Sounds.Add(new DeskSound(Asked.Count, cue, Lengths.TryGetValue(cue.Name, out float one) ? one : Usual));
            return Asked.Count;
        }

        public bool IsHeard(int number)
        {
            // Asked in each frame, so that it must leave nothing behind.
            foreach (DeskSound sound in Sounds)
            {
                if (sound.Number == number)
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsUnheard(int number) => false;

        public void LetEnd(int number) => throw new NotSupportedException("Nothing here is looped.");

        public int Find(Entity source, int channel) => throw new NotSupportedException("Nothing here has a channel.");

        public int Find(string name) => Numbers(one => one.Cue.Source == null && IsNamed(one, name)).FirstOrDefault();

        public void End(int number, float seconds = 0f)
        {
            foreach (DeskSound sound in Sounds.Where(one => one.Number == number).ToArray())
            {
                if (seconds <= 0f)
                {
                    Sounds.Remove(sound);
                }
                else
                {
                    sound.Volume.Go(sound.Volume.Now, 0f, seconds);
                    sound.IsEnding = true;
                }
            }
        }

        public void End(string name, float seconds = 0f)
        {
            foreach (int number in Numbers(one => IsNamed(one, name)))
            {
                End(number, seconds);
            }
        }

        public void End(Entity source)
        {
            foreach (int number in Numbers(one => one.Cue.Source == source))
            {
                End(number);
            }
        }

        public void EndAll()
        {
            EndedAll++;
            Sounds.RemoveAll(one => one.Cue.Kind != SoundKind.Music);
        }

        public void Fade(int number, float from, float to, float seconds)
        {
            if (Sounds.Find(one => one.Number == number) is DeskSound sound && !sound.IsEnding)
            {
                sound.Volume.Go(from, to, seconds);
            }
        }

        public void Bend(int number, float from, float to, float seconds)
        {
            if (Sounds.Find(one => one.Number == number) is DeskSound sound)
            {
                sound.Rate.Go(from, to, seconds);
            }
        }

        public void Move(int number, Vector3 place) => throw new NotSupportedException("Nobody here asks for it.");

        public void Dim(float share, float seconds) => throw new NotSupportedException("Nobody here asks for it.");

        public void Frame(in Eye ear, Halt halt, bool isEarThere = true)
        {
            bool isFirst = halt == Halt.Game && !isHalted;
            for (int index = Sounds.Count - 1; index >= 0; index--)
            {
                DeskSound sound = Sounds[index];

                // With Halt.Game that stands still which was heard in a frame before it.
                if (halt == Halt.Nothing || isFirst)
                {
                    sound.IsHalted = isFirst && !sound.IsNew && sound.Cue.Kind != SoundKind.Music;
                }

                if (halt == Halt.All || (halt == Halt.Game && sound.IsHalted))
                {
                    sound.IsNew = false;
                    continue;
                }

                // One that began since the last frame is at its beginning in this one.
                float seconds = sound.IsNew ? 0f : clock.RealSeconds;
                sound.IsNew = false;
                sound.Volume.Pass(Math.Min(seconds, LONGEST));
                sound.At += seconds * sound.Rate.Now;
                sound.Rate.Pass(Math.Min(seconds, LONGEST));
                bool isOver = !sound.Cue.IsLooped && sound.At >= sound.Seconds;
                if (isOver || (sound.IsEnding && sound.Volume.IsThere))
                {
                    Sounds.RemoveAt(index);
                }
            }

            isHalted = halt == Halt.Game || (isHalted && halt == Halt.All);
        }

        private static bool IsNamed(DeskSound sound, string name) =>
            string.Equals(sound.Cue.Name, name, StringComparison.OrdinalIgnoreCase);

        private int[] Numbers(Predicate<DeskSound> are) => Sounds.FindAll(are).ConvertAll(one => one.Number).ToArray();
    }

    /// <summary>A sound at the desk.</summary>
    internal sealed class DeskSound
    {
        public DeskSound(int number, in SoundCue cue, float seconds)
        {
            Number = number;
            Cue = cue;
            Seconds = seconds;
            Volume = new DeskSlope(cue.Volume ?? 1f);
        }

        public int Number { get; }

        public SoundCue Cue { get; }

        public float Seconds { get; }

        public DeskSlope Volume { get; }

        public DeskSlope Rate { get; } = new DeskSlope(1f);

        public float At { get; set; }

        public bool IsNew { get; set; } = true;

        public bool IsEnding { get; set; }

        public bool IsHalted { get; set; }
    }

    /// <summary>What goes evenly from one number to another, and stays there.</summary>
    internal sealed class DeskSlope
    {
        private float from;
        private float to;
        private float seconds;
        private float passed;

        public DeskSlope(float start) => Go(start, start, 0f);

        public bool IsThere => passed >= seconds;

        public float Now => IsThere ? to : from + (to - from) * (passed / seconds);

        public void Go(float first, float last, float time)
        {
            from = Math.Max(0f, first);
            to = Math.Max(0f, last);
            seconds = time;
            passed = 0f;
        }

        public void Pass(float time) => passed += time;
    }
}

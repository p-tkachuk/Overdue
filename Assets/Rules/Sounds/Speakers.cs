using System.Collections.Generic;
using Overdue.Chance;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Sounds
{
    /// <summary>The speakers of the level that are heard again and again, with pauses between.</summary>
    internal sealed class Speakers
    {
        private const double FIRST_PAUSE = 0.1;

        private readonly List<Speaker> speakers = new List<Speaker>();
        private readonly ActiveSounds sounds;
        private readonly Clock clock;
        private readonly Dice dice;

        // Whoever has a higher number is new in the level.
        private int lastNumber;

        public Speakers(ActiveSounds sounds, Clock clock, Dice dice)
        {
            this.sounds = sounds;
            this.clock = clock;
            this.dice = dice;
        }

        public void Enter(Level level)
        {
            lastNumber = -1;
            TakeNew(level);
            foreach (Speaker speaker in speakers)
            {
                Look(speaker);
            }
        }

        public void Leave() => speakers.Clear();

        /// <summary>One frame, in which those begin whose pause is over.</summary>
        public void Frame(Level level)
        {
            TakeNew(level);
            for (int index = speakers.Count - 1; index >= 0; index--)
            {
                Speaker speaker = speakers[index];
                if (level.Find(speaker.Entity.Number) != speaker.Entity)
                {
                    speakers.RemoveAt(index);
                    continue;
                }

                Look(speaker);
                if (speaker.IsOn && clock.Now >= speaker.Due)
                {
                    sounds.Begin(new SoundCue(speaker.Noise, speaker.Entity));
                    speaker.Due = clock.Now + speaker.Wait + speaker.Random * dice.Share();
                }
            }
        }

        // Notes whether it is on. One that was switched on waits a little before it begins.
        private void Look(Speaker speaker)
        {
            bool isOn = speaker.Entity.Mover?.IsOn ?? false;
            if (isOn && !speaker.IsOn)
            {
                speaker.Due = clock.Now + FIRST_PAUSE;
            }

            speaker.IsOn = isOn;
        }

        // What comes into the level gets a higher number than all before it, and stands at the end.
        private void TakeNew(Level level)
        {
            IReadOnlyList<Entity> entities = level.Entities;
            int first = entities.Count;
            while (first > 0 && entities[first - 1].Number > lastNumber)
            {
                first--;
            }

            for (int index = first; index < entities.Count; index++)
            {
                Entity entity = entities[index];
                lastNumber = entity.Number;
                if (Speaker.IsOne(entity))
                {
                    speakers.Add(new Speaker(entity));
                }
            }
        }

        private sealed class Speaker
        {
            public Speaker(Entity entity)
            {
                Entity = entity;
                Noise = SoundWords.Text(entity, SoundWords.NOISE);
                Random = System.Math.Max(SoundWords.Number(entity, SoundWords.RANDOM), 0);

                // One with a pause below 0 is heard only once each time that it is switched on.
                double wait = SoundWords.Number(entity, SoundWords.WAIT);
                Wait = wait < 0 ? double.PositiveInfinity : wait;
            }

            public Entity Entity { get; }

            public string Noise { get; }

            /// <summary>The seconds from one beginning to the next.</summary>
            public double Wait { get; }

            /// <summary>Up to so many seconds more, by chance.</summary>
            public double Random { get; }

            public bool IsOn { get; set; }

            /// <summary>When it begins the next time, in the game's time.</summary>
            public double Due { get; set; }

            public static bool IsOne(Entity entity) =>
                SoundWords.IsSpeaker(entity) && SoundWords.Text(entity, SoundWords.NOISE).Length > 0
                && SoundWords.Number(entity, SoundWords.WAIT) != 0;
        }
    }
}

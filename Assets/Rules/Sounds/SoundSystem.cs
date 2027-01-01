using System.Numerics;
using Overdue.Animations;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Sounds
{
    /// <summary>
    /// What is heard in each frame: what others ask for here, and what the level is heard with by itself, which it has
    /// from those who look after hums, speakers and steps.
    /// </summary>
    public sealed class SoundSystem : ISounds
    {
        private readonly Clock clock;
        private readonly Heard heard;
        private readonly Volumes volumes;
        private readonly ShutOff shutOff = new ShutOff();
        private readonly ActiveSounds sounds;
        private readonly IKept<Sound> store;
        private readonly SoundsAhead ahead;
        private readonly Hums hums;
        private readonly Speakers speakers;
        private readonly Steps steps;

        // Null while there is none, and so are the animations.
        private Level level;
        private IAnimationsRun animations;

        /// <param name="choices">The player's; null for those at the start.</param>
        public SoundSystem(
            IKept<Sound> sounds, IGameFiles files, ISettings settings, Clock clock, Dice dice, Heard heard,
            Choices choices = null)
        {
            this.clock = clock;
            this.heard = heard;
            store = sounds;
            volumes = new Volumes(settings);
            this.sounds = new ActiveSounds(sounds, volumes, shutOff);
            ahead = new SoundsAhead(sounds);
            hums = new Hums(this.sounds, choices ?? new Choices());
            speakers = new Speakers(this.sounds, clock, dice);
            steps = new Steps(this.sounds, volumes, new Floors(files), dice);
        }

        /// <inheritdoc/>
        public void Ahead(Level level) => ahead.Ask(level);

        /// <inheritdoc/>
        public void Ahead(string name) => ahead.Ask(name);

        /// <inheritdoc/>
        public bool IsRead(string name) => store.IsRead(name);

        /// <inheritdoc/>
        public void Enter(Level level, IAnimationsRun animations)
        {
            Leave();
            this.level = level;
            this.animations = animations;
            shutOff.Enter(level);
            speakers.Enter(level);
        }

        /// <inheritdoc/>
        public void Leave()
        {
            level = null;
            animations = null;
            shutOff.Leave();
            hums.Leave();
            speakers.Leave();
            steps.Leave();
            sounds.Leave();
        }

        /// <inheritdoc/>
        public void Frame(in Eye ear, Halt halt, bool isEarThere = true)
        {
            heard.Ear = ear;
            ahead.Tell(heard.Soon);
            volumes.Frame();
            sounds.Take(halt);
            if (level != null)
            {
                if (isEarThere)
                {
                    shutOff.Frame(ear.Place, level, clock.IsTick);
                }

                hums.Frame(level, halt == Halt.Nothing);
                if (halt == Halt.Nothing)
                {
                    speakers.Frame(level);
                    steps.Frame(level, animations);
                }
            }

            Vector3? place = isEarThere ? ear.Place : (Vector3?)null;
            sounds.Frame(place, level, clock.Share, clock.RealSeconds, halt, heard.Sounds);
        }

        /// <inheritdoc/>
        public int Play(in SoundCue cue) => sounds.Begin(cue)?.Number ?? 0;

        /// <inheritdoc/>
        public bool IsHeard(int number) => Find(number) != null;

        /// <inheritdoc/>
        public bool IsUnheard(int number) => Find(number)?.IsUnheard ?? false;

        /// <inheritdoc/>
        public int Find(Entity source, int channel) =>
            source == null || channel < 1
                ? 0
                : sounds.Find(sound => sound.Cue.Source == source && sound.Cue.Channel == channel)?.Number ?? 0;

        /// <inheritdoc/>
        public int Find(string name) => sounds.Find(sound => sound.IsNowhere && sound.IsCalled(name))?.Number ?? 0;

        /// <inheritdoc/>
        public void End(int number, float seconds = 0f) => Find(number)?.End(seconds);

        /// <inheritdoc/>
        public void LetEnd(int number) => Find(number)?.LetEnd();

        /// <inheritdoc/>
        public void End(string name, float seconds = 0f) => sounds.End(sound => sound.IsCalled(name), seconds);

        /// <inheritdoc/>
        public void End(Entity source) => sounds.End(sound => source != null && sound.Cue.Source == source);

        /// <inheritdoc/>
        public void EndAll() => sounds.End(sound => !sound.IsMusic);

        /// <inheritdoc/>
        public void Fade(int number, float from, float to, float seconds) => Find(number)?.Fade(from, to, seconds);

        /// <inheritdoc/>
        public void Bend(int number, float from, float to, float seconds) => Find(number)?.Bend(from, to, seconds);

        /// <inheritdoc/>
        public void Move(int number, Vector3 place) => Find(number)?.Move(place);

        /// <inheritdoc/>
        public void Dim(float share, float seconds) => sounds.Dim(share, seconds);

        private ActiveSound Find(int number) => sounds.Find(sound => sound.Number == number);
    }
}

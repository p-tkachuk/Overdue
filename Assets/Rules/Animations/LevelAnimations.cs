using Overdue.Levels;
using Overdue.Models;
using Overdue.Settings;
using Overdue.Timing;

namespace Overdue.Animations
{
    /// <summary>The animations of all who are in one level.</summary>
    internal sealed class LevelAnimations : IAnimationsRun
    {
        private readonly Clock clock;
        private readonly Repertoires repertoires;
        private readonly Cast cast;

        /// <summary>Everybody shows the first frame of what he plays.</summary>
        public LevelAnimations(Level level, Clock clock, Repertoires repertoires, Choices choices)
        {
            this.clock = clock;
            this.repertoires = repertoires;
            cast = new Cast(level, repertoires, choices);
            Play(0);
        }

        public void Frame() => Play(clock.Seconds);

        public float SecondsOf(Entity entity, string sequence)
        {
            Actor actor = cast.Find(entity);
            Repertoire repertoire = actor != null ? actor.Repertoire : repertoires.Of(entity.Look.Model);
            return repertoire?.Find(sequence) is Sequence found ? found.Count / Sequence.PACE : 0f;
        }

        public bool IsWalking(Entity entity, out float share)
        {
            Actor actor = cast.Find(entity);
            share = actor?.Steps ?? 0f;
            return actor != null && actor.IsWalking;
        }

        private void Play(double seconds)
        {
            cast.Follow(clock.Share);
            for (int index = 0; index < cast.Count; index++)
            {
                cast[index].Play(seconds);
            }
        }
    }
}

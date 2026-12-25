using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Timing;

namespace Overdue.Sounds
{
    /// <summary>The faces that somebody has asked to move, each with what its channels do.</summary>
    public sealed class FaceSystem : IFaces
    {
        private readonly Clock clock;
        private readonly Dictionary<Entity, MovingFace> byEntity = new Dictionary<Entity, MovingFace>();

        // The same, to go through without leaving anything behind.
        private readonly List<MovingFace> faces = new List<MovingFace>();

        public FaceSystem(Clock clock)
        {
            this.clock = clock;
        }

        /// <inheritdoc/>
        public void Open(Entity whose, int channel, float rate, float share = 1f) =>
            Of(whose, channel)?.Open(channel, rate, share);

        /// <inheritdoc/>
        public void Shut(Entity whose, int channel, float rate, float share = 1f) =>
            Of(whose, channel)?.Shut(channel, rate, share);

        /// <inheritdoc/>
        public void ShutOthers(Entity whose, int channel, float rate) =>
            Of(whose, channel)?.ShutOthers(channel, rate);

        /// <inheritdoc/>
        public void Clear(Entity whose, int channel) => Of(whose, channel)?.Clear(channel);

        /// <inheritdoc/>
        public void Frame(Halt halt)
        {
            if (halt != Halt.Nothing)
            {
                return;
            }

            foreach (MovingFace face in faces)
            {
                face.Pass(clock.RealSeconds);
            }
        }

        /// <inheritdoc/>
        public void Leave()
        {
            byEntity.Clear();
            faces.Clear();
        }

        // Null when there is nobody, or no such channel.
        private MovingFace Of(Entity whose, int channel)
        {
            if (whose == null || !MovingFace.Has(channel))
            {
                return null;
            }

            if (!byEntity.TryGetValue(whose, out MovingFace face))
            {
                face = new MovingFace(whose.Look.Face);
                byEntity.Add(whose, face);
                faces.Add(face);
            }

            return face;
        }
    }
}

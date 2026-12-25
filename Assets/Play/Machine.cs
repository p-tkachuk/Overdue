using System.Numerics;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Sounds;

namespace Overdue.Play
{
    /// <summary>
    /// Hands on what is asked for once: sounds to their part. Until App can do the rest, the pointer stays where it is.
    /// </summary>
    internal sealed class Machine : IMachine
    {
        private readonly ISounds sounds;

        public Machine(ISounds sounds)
        {
            this.sounds = sounds;
        }

        public void Play(SoundCue cue) => sounds.Play(cue);

        public void Hush(Entity source) => sounds.End(source);

        public void MovePointer(Vector2 place)
        {
        }

        public void Quit()
        {
        }
    }
}

using System.Numerics;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Sounds;

namespace Overdue.Play
{
    /// <summary>
    /// Hands on what is asked for once: sounds to their part, and to App where the pointer is to go. Until App can do it,
    /// nobody ends the program.
    /// </summary>
    internal sealed class Machine : IMachine
    {
        private readonly ISounds sounds;
        private readonly Pointer pointer;

        // Null while the pointer is to stay where it is.
        private Vector2? wanted;

        public Machine(ISounds sounds, Pointer pointer)
        {
            this.sounds = sounds;
            this.pointer = pointer;
        }

        public void Play(SoundCue cue) => sounds.Play(cue);

        public void Hush(Entity source) => sounds.End(source);

        /// <summary>It is there at once for whoever asks in this frame; App brings the mouse there behind it.</summary>
        public void MovePointer(Vector2 place)
        {
            pointer.Place = place;
            wanted = place;
        }

        /// <summary>Where App has to bring the mouse; null for nowhere. Each place is given once.</summary>
        public Vector2? TakePointerMove()
        {
            Vector2? place = wanted;
            wanted = null;
            return place;
        }

        public void Quit()
        {
        }
    }
}

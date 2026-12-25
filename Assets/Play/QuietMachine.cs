using System.Numerics;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Play
{
    /// <summary>Until Unity's side can do these things: no sound is heard, and the pointer stays where it is.</summary>
    internal sealed class QuietMachine : IMachine
    {
        public void Play(SoundCue cue)
        {
        }

        public void Hush(Entity source)
        {
        }

        public void MovePointer(Vector2 place)
        {
        }

        public void Quit()
        {
        }
    }
}

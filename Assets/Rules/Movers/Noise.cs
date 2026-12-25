using System;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Movers
{
    /// <summary>What is heard of a door or a train.</summary>
    internal sealed class Noise
    {
        private const string FORTH = "noise";
        private const string BACK = "noise2";
        private const char BETWEEN = ';';

        private readonly Entity source;
        private readonly IMachine machine;

        // For setting out, for being under way and for arriving; empty for silence.
        private readonly string begin;
        private readonly string hum;
        private readonly string end;

        // For setting out on the way back, on which nothing more is heard then; empty for the same as on the way out.
        private readonly string back;

        public Noise(Entity source, IMachine machine)
        {
            this.source = source;
            this.machine = machine;
            string[] names = Wording.TextOf(source, FORTH).Split(BETWEEN);
            begin = names[0];
            hum = names.Length > 1 ? names[1] : string.Empty;
            end = names.Length > 2 ? names[2] : string.Empty;
            back = Wording.TextOf(source, BACK);
        }

        /// <summary>It sets out, or goes on after it has halted.</summary>
        public void SetOut()
        {
            Play(begin);
            source.Hum = hum.Length > 0 ? hum : null;
        }

        /// <summary>A door sets out for its home.</summary>
        public void SetOutBack()
        {
            if (back.Length == 0)
            {
                SetOut();
                return;
            }

            Play(back);
            source.Hum = null;
        }

        public void Arrive()
        {
            source.Hum = null;
            Play(end);
        }

        /// <summary>A door comes home.</summary>
        public void ArriveBack()
        {
            source.Hum = null;
            if (back.Length == 0)
            {
                Play(end);
            }
        }

        /// <summary>It halts on its way.</summary>
        public void Halt() => source.Hum = null;

        private void Play(string name)
        {
            if (name.Length > 0)
            {
                machine.Play(new SoundCue(name, source));
            }
        }
    }
}

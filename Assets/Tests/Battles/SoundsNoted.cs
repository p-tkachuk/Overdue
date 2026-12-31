using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Overdue.Animations;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Sounds;

namespace Overdue.Tests
{
    /// <summary>Stands in for the sounds: what is to be heard is only noted.</summary>
    internal sealed class SoundsNoted : ISounds
    {
        private readonly List<string> diary;

        public SoundsNoted(List<string> diary) => this.diary = diary;

        public int Play(in SoundCue cue)
        {
            string volume = cue.Volume?.ToString(CultureInfo.InvariantCulture);
            diary.Add($"hear {cue.Name} from {cue.Source?.Number} at {volume}");
            return 1;
        }

        public void Ahead(Level level) => throw new NotSupportedException();

        public void Ahead(string name) => throw new NotSupportedException();

        public bool IsRead(string name) => throw new NotSupportedException();

        public void Enter(Level level, IAnimationsRun animations) => throw new NotSupportedException();

        public void Leave() => throw new NotSupportedException();

        public void Frame(in Eye ear, Halt halt, bool isEarThere = true) => throw new NotSupportedException();

        public bool IsHeard(int number) => throw new NotSupportedException();

        public bool IsUnheard(int number) => throw new NotSupportedException();

        public void LetEnd(int number) => throw new NotSupportedException();

        public int Find(Entity source, int channel) => throw new NotSupportedException();

        public int Find(string name) => throw new NotSupportedException();

        public void End(int number, float seconds = 0f) => throw new NotSupportedException();

        public void End(string name, float seconds = 0f) => throw new NotSupportedException();

        public void End(Entity source) => throw new NotSupportedException();

        public void EndAll() => throw new NotSupportedException();

        public void Fade(int number, float from, float to, float seconds) => throw new NotSupportedException();

        public void Bend(int number, float from, float to, float seconds) => throw new NotSupportedException();

        public void Move(int number, Vector3 place) => throw new NotSupportedException();

        public void Dim(float share, float seconds) => throw new NotSupportedException();
    }
}

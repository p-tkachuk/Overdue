using System;
using System.Collections.Generic;

namespace Overdue.Unity.Sounds
{
    /// <summary>
    /// All of Unity's sources. One that has played is used again, so there are never more than were heard at once.
    /// </summary>
    internal sealed class Sources : IDisposable
    {
        private readonly List<SoundSource> all = new List<SoundSource>();
        private readonly Stack<SoundSource> free = new Stack<SoundSource>();

        /// <summary>One that plays nothing. It has to come back.</summary>
        public SoundSource Take()
        {
            if (free.Count > 0)
            {
                return free.Pop();
            }

            var made = new SoundSource();
            all.Add(made);
            return made;
        }

        public void GiveBack(SoundSource source)
        {
            source.End();
            free.Push(source);
        }

        public void Dispose()
        {
            foreach (SoundSource source in all)
            {
                source.Dispose();
            }

            all.Clear();
            free.Clear();
        }
    }
}

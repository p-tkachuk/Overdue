using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// Numbers that the shader of the things reads, for all things together. Who needs some takes a piece of them and
    /// writes into it; what was written goes to the graphics card once a frame, for all at once.
    /// </summary>
    internal sealed class SharedNumbers<T> : IDisposable where T : struct
    {
        // Enough for a small level.
        private const int LEAST = 256;

        private readonly FreeRoom room = new FreeRoom();
        private T[] numbers = new T[LEAST];
        private GraphicsBuffer onCard;

        // What has been written since the last time that it was sent lies between these.
        private int writtenFrom = int.MaxValue;
        private int writtenEnd;

        /// <returns>The index of the first one.</returns>
        public int Take(int count)
        {
            int first = room.Take(count);
            if (room.Size > numbers.Length)
            {
                Array.Resize(ref numbers, Math.Max(room.Size, 2 * numbers.Length));
            }

            return first;
        }

        public void GiveBack(int first, int count) => room.GiveBack(first, count);

        /// <summary>To write into, until somebody takes more.</summary>
        public Span<T> Write(int first, int count)
        {
            writtenFrom = Math.Min(writtenFrom, first);
            writtenEnd = Math.Max(writtenEnd, first + count);
            return numbers.AsSpan(first, count);
        }

        public ReadOnlySpan<T> Read(int first, int count) => numbers.AsSpan(first, count);

        /// <summary>Sends what was written to the graphics card.</summary>
        /// <returns>Where they are there now. It becomes another one when there are more of them.</returns>
        public GraphicsBuffer Send()
        {
            if (onCard == null || onCard.count < numbers.Length)
            {
                onCard?.Dispose();
                onCard = new GraphicsBuffer(GraphicsBuffer.Target.Structured, numbers.Length, Marshal.SizeOf<T>());
                (writtenFrom, writtenEnd) = (0, numbers.Length);
            }

            if (writtenFrom < writtenEnd)
            {
                onCard.SetData(numbers, writtenFrom, writtenFrom, writtenEnd - writtenFrom);
                (writtenFrom, writtenEnd) = (int.MaxValue, 0);
            }

            return onCard;
        }

        public void Dispose()
        {
            onCard?.Dispose();
            onCard = null;
        }
    }
}

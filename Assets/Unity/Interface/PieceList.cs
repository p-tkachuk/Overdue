using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Overdue.Pictures;
using Overdue.Showing;
using UnityEngine;

namespace Overdue.Unity.Interface
{
    /// <summary>
    /// The cutouts of a frame on the graphics card, with their pictures. What is as it was in the frame before stays
    /// there.
    /// </summary>
    internal sealed class PieceList : IDisposable
    {
        private const int LEAST_ROOM = 256;

        private readonly KeptPictures pictures = new KeptPictures();
        private readonly List<PieceRun> runs = new List<PieceRun>();

        // Both have room for more than there are.
        private Cutout[] cutouts = Array.Empty<Cutout>();
        private Piece[] pieces = Array.Empty<Piece>();
        private int count;
        private long frame;

        /// <summary>Null as long as there was never any piece.</summary>
        public GraphicsBuffer Buffer { get; private set; }

        /// <summary>In the order in which they are drawn. Together they have all pieces.</summary>
        public IReadOnlyList<PieceRun> Runs => runs;

        /// <summary>Takes those of the next frame, in place of those of the last.</summary>
        public void Take(IReadOnlyList<Cutout> next)
        {
            int same = CountSame(next);
            CutOff(same);
            if (next.Count > pieces.Length)
            {
                MakeRoom(next.Count);
                Send(0, same);
            }

            for (int index = same; index < next.Count; index++)
            {
                Add(next[index]);
            }

            Send(same, count - same);
            frame++;
            for (int index = 0; index < runs.Count; index++)
            {
                runs[index].Picture?.See(frame);
            }

            pictures.LetGoOfOld(frame);
        }

        /// <summary>Brings a picture to the graphics card that is not seen yet.</summary>
        public void MakeReady(Picture picture) => pictures.Get(picture).See(frame);

        public void Dispose()
        {
            CutOff(0);
            pictures.Dispose();
            Buffer?.Dispose();
            Buffer = null;
        }

        // How many at the beginning are as they were.
        private int CountSame(IReadOnlyList<Cutout> next)
        {
            int most = Math.Min(count, next.Count);
            for (int index = 0; index < most; index++)
            {
                if (!SameCutout.Is(cutouts[index], next[index]))
                {
                    return index;
                }
            }

            return most;
        }

        // Forgets all pieces but so many at the beginning.
        private void CutOff(int left)
        {
            // Or they would keep their pictures in memory.
            Array.Clear(cutouts, left, count - left);
            count = left;
            while (runs.Count > 0 && runs[runs.Count - 1].End > left)
            {
                PieceRun last = runs[runs.Count - 1];
                runs.RemoveAt(runs.Count - 1);
                if (last.First < left)
                {
                    runs.Add(last.Until(left));
                }
            }
        }

        private void Add(in Cutout cutout)
        {
            cutouts[count] = cutout;
            pieces[count] = new Piece(cutout);
            object source = KeptPictures.SourceOf(cutout);
            int last = runs.Count - 1;
            if (last >= 0 && runs[last].Picture?.Source == source)
            {
                runs[last] = runs[last].Until(count + 1);
            }
            else
            {
                runs.Add(new PieceRun(count, 1, source == null ? null : pictures.Get(source)));
            }

            count++;
        }

        private void MakeRoom(int needed)
        {
            int room = Math.Max(Math.Max(needed, pieces.Length * 2), LEAST_ROOM);
            Array.Resize(ref cutouts, room);
            Array.Resize(ref pieces, room);
            Buffer?.Dispose();
            Buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, room, Marshal.SizeOf<Piece>());
        }

        private void Send(int first, int number)
        {
            if (number > 0)
            {
                Buffer.SetData(pieces, first, first, number);
            }
        }
    }
}

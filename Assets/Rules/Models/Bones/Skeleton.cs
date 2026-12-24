using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using Overdue.Basics;

namespace Overdue.Models
{
    /// <summary>The bones of a model, and how they stand in a frame, each with the one that it hangs on.</summary>
    internal sealed class Skeleton
    {
        // Stands for a bone that hangs on none.
        private const int NONE = -1;

        private readonly PoseTable poses;
        private readonly int[] hangsOn;

        private Skeleton(PoseTable poses, int[] hangsOn)
        {
            this.poses = poses;
            this.hangsOn = hangsOn;
            All = InOrder(Enumerable.Range(0, hangsOn.Length));
        }

        /// <summary>How many bones there are.</summary>
        public int Count => hangsOn.Length;

        /// <summary>The numbers of all bones, each behind the one that it hangs on.</summary>
        public int[] All { get; }

        /// <exception cref="System.IO.InvalidDataException">
        /// A bone hangs on one that is not there, or some hang on each other in a circle.
        /// </exception>
        public static Skeleton Read(byte[] file, BoneHeader header)
        {
            var hangsOn = new int[header.BoneCount];
            for (int bone = 0; bone < hangsOn.Length; bone++)
            {
                // Counted from 1, so that 0 is none.
                int written = BinaryPrimitives.ReadInt32LittleEndian(
                    file.AsSpan(header.Bones + bone * BoneHeader.BONE));
                FormatGuard.Require(
                    written >= 0 && written <= hangsOn.Length, $"A bone hangs on {written} of {hangsOn.Length}.");
                hangsOn[bone] = written == 0 ? NONE : written - 1;
            }

            return new Skeleton(new PoseTable(file, header), hangsOn);
        }

        /// <summary>
        /// The numbers of some bones and of all that they hang on, each once and behind the one that it hangs on.
        /// </summary>
        public int[] InOrder(IEnumerable<int> bones)
        {
            var order = new List<int>();
            var isThere = new bool[Count];
            var way = new Stack<int>();
            foreach (int bone in bones)
            {
                for (int at = bone; at != NONE && !isThere[at]; at = hangsOn[at])
                {
                    way.Push(at);
                    FormatGuard.Require(way.Count <= Count, "Some bones hang on each other in a circle.");
                }

                while (way.Count > 0)
                {
                    int next = way.Pop();
                    isThere[next] = true;
                    order.Add(next);
                }
            }

            return order.ToArray();
        }

        /// <summary>How bones stand in a frame: what takes a place from the space of each into the model's.</summary>
        /// <param name="bones">Those that are asked for, as <see cref="InOrder"/> gives them.</param>
        /// <param name="standing">Gets them by the numbers of the bones. It has room for all.</param>
        public void Stand(int frame, int[] bones, Span<Transfer> standing)
        {
            Transfer whole = poses.OfWhole(frame);
            foreach (int bone in bones)
            {
                int on = hangsOn[bone];
                standing[bone] = poses.OfBone(frame, bone).Then(on == NONE ? whole : standing[on]);
            }
        }

        /// <summary>The same for a single bone.</summary>
        public Transfer Stand(int frame, int bone)
        {
            Transfer standing = poses.OfBone(frame, bone);
            for (int on = hangsOn[bone]; on != NONE; on = hangsOn[on])
            {
                standing = standing.Then(poses.OfBone(frame, on));
            }

            return standing.Then(poses.OfWhole(frame));
        }
    }
}

using System;
using Overdue.Maps;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// The faces of one body that look the same, which Unity draws as one thing. A face that is seen through is in a
    /// group of its own, so that Unity sorts it.
    /// </summary>
    internal sealed class FaceGroup : IDisposable
    {
        private readonly Face[] faces;
        private readonly int[] indices;

        // Where the triangles of each face end among them.
        private readonly int[] ends;
        private readonly bool[] isInSight;
        private readonly Mesh mesh;
        private readonly MeshRenderer renderer;
        private readonly Bounds bounds;

        // By how much the bounds are higher and lower than the faces, for the waves.
        private float room;

        /// <param name="faces">At least one, each with triangles.</param>
        /// <param name="body">Where Unity has the body.</param>
        public FaceGroup(Face[] faces, SurfaceLook look, bool isWorld, LightAtlas light, Transform body)
        {
            this.faces = faces;
            Look = look;
            indices = FaceMesh.IndicesOf(faces);
            ends = new int[faces.Length];
            for (int index = 0, end = 0; index < ends.Length; index++)
            {
                end += faces[index].Triangles.Count;
                ends[index] = end;
            }

            isInSight = new bool[faces.Length];
            Array.Fill(isInSight, true);
            bounds = look.IsSeenThrough ? FaceMesh.BoundsAroundMiddle(faces[0]) : FaceMesh.BoundsOf(faces);
            mesh = FaceMesh.Make($"Faces from {faces[0].Number} on", faces, indices, light);
            renderer = UnityObjects.Draw(mesh, look.MaterialOf(isWorld), bounds, body);
            if (isWorld && !look.IsSeenThrough)
            {
                renderer.sortingOrder = DrawingOrder.BEFORE_PATCHES;
            }

            MakeRoom();
        }

        public SurfaceLook Look { get; }

        /// <summary>How many indices the corners of all its triangles take.</summary>
        public int Size => indices.Length;

        /// <summary>For the world: leaves out the faces that cannot be seen from where one has looked last.</summary>
        /// <param name="scratch">Room for as many numbers as <see cref="Size"/>.</param>
        public void LeaveOutUnseen(ISight sight, int[] scratch)
        {
            bool hasChanged = false;
            for (int index = 0; index < isInSight.Length; index++)
            {
                bool isSeen = sight.CanSee(faces[index]);
                hasChanged |= isSeen != isInSight[index];
                isInSight[index] = isSeen;
            }

            if (hasChanged)
            {
                int count = Collect(scratch);
                renderer.enabled = count > 0;
                if (count > 0)
                {
                    FaceMesh.Fill(mesh, scratch, count);
                }
            }
        }

        /// <summary>
        /// Does what a look that changes asks for: the bounds reach as far as its waves go now, and a picture that
        /// moves is told when it can be seen. Not to be asked for a body that is not drawn.
        /// </summary>
        public void FollowLook(LevelCamera camera)
        {
            MakeRoom();
            MovingPicture moving = Look.Moving;
            if (moving != null && renderer.enabled && !moving.IsSeen)
            {
                moving.IsSeen = camera.MaySee(renderer.bounds);
            }
        }

        public void Dispose() => CoreUtils.Destroy(mesh);

        private void MakeRoom()
        {
            if (room != Look.Lift)
            {
                room = Look.Lift;
                renderer.localBounds = new Bounds(bounds.center, bounds.size + new Vector3(0, 2 * room, 0));
            }
        }

        // Puts the triangles of all faces in sight one after the other, and says how many numbers that are.
        private int Collect(int[] target)
        {
            int count = 0;
            int start = 0;
            for (int index = 0; index < isInSight.Length; index++)
            {
                int end = ends[index];
                if (isInSight[index])
                {
                    // A few numbers for each face: Array.Copy would take longer.
                    for (int from = start; from < end; from++)
                    {
                        target[count++] = indices[from];
                    }
                }

                start = end;
            }

            return count;
        }
    }
}

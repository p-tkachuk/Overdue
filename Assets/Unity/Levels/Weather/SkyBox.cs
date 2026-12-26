using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Overdue.Maps;
using Overdue.Timing;
using Overdue.Unity.Space;
using UnityEngine;
using UnityEngine.Rendering;
using MapPlace = System.Numerics.Vector3;
using MapTurn = System.Numerics.Quaternion;

namespace Overdue.Unity.Levels
{
    /// <summary>The sky: the pieces of a painted box that goes with the eye.</summary>
    internal sealed class SkyBox : IDisposable
    {
        private const int CORNERS = 4;
        private const int INDICES = 6;

        // Pieces that there is room for at first.
        private const int ROOM = 64;

        private const double ROUND = 360;
        private const double RADIANS = Math.PI / 180;

        private static readonly int PICTURE = Shader.PropertyToID("_Picture");

        private static readonly VertexAttributeDescriptor[] LAYOUT =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
        };

        // It is around the eye, and always drawn.
        private static readonly Bounds EVERYWHERE = new Bounds(Vector3.zero, Vector3.one * (1 << 12));

        private readonly Shader shader;
        private readonly Func<PictureShelf> makeShelf;
        private readonly Mesh mesh;
        private readonly MeshRenderer renderer;
        private Vertex[] vertices = new Vertex[0];
        private IReadOnlyList<string> names;
        private PictureShelf shelf;
        private Material[] materials = new Material[0];

        // Which triangles each side has now.
        private SubMeshDescriptor[] parts = new SubMeshDescriptor[0];

        /// <param name="makeShelf">Gives an empty one for the pictures of a sky.</param>
        /// <param name="parent">Where Unity has the level.</param>
        public SkyBox(Shader shader, Func<PictureShelf> makeShelf, Transform parent)
        {
            this.shader = shader;
            this.makeShelf = makeShelf;
            mesh = UnityObjects.MakeMesh("Sky");
            mesh.MarkDynamic();
            renderer = UnityObjects.Draw(mesh, null, EVERYWHERE, parent);
            renderer.sortingOrder = DrawingOrder.BEFORE_PATCHES;
            MakeRoom(ROOM);
        }

        /// <summary>A corner as the shader takes it.</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct Vertex
        {
            public Vector3 Place;
            public Vector2 OnPicture;
        }

        /// <summary>Makes the pictures of a sky, one at each step, and lets go of those of another one.</summary>
        public IEnumerable Take(Sky sky)
        {
            LetGo();
            shelf = makeShelf();

            // Without pictures there is one side, and it stays black.
            materials = new Material[Math.Max(sky.Pictures.Count, 1)];
            for (int side = 0; side < materials.Length; side++)
            {
                materials[side] = UnityObjects.MakeMaterial(shader, $"Side {side} of the sky", DrawingOrder.SKY);
            }

            for (int side = 0; side < sky.Pictures.Count; side++)
            {
                LevelPicture picture = shelf.Get(sky.Pictures[side], PictureKind.OfSky);
                materials[side].SetTexture(PICTURE, picture.Texture);
                yield return null;
            }

            renderer.sharedMaterials = materials;
            parts = new SubMeshDescriptor[materials.Length];
            names = sky.Pictures;
        }

        /// <param name="eye">Where the sight has looked from.</param>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        public void Show(Weather weather, ISight sight, LevelCamera camera, MapPlace eye, float share)
        {
            Sky sky = weather.Sky;
            if (!HasPicturesOf(sky))
            {
                foreach (object _ in Take(sky))
                {
                    // All at once.
                }
            }

            IReadOnlyList<SkyPiece> pieces = sight.SkyWithin(camera.Sides, sky);
            MakeRoom(pieces.Count);
            MapTurn turn = TurnAt(sky, weather.SkySeconds + share * (double)Clock.TICK);
            int made = 0;
            for (int side = 0; side < materials.Length; side++)
            {
                int first = made;
                for (int index = 0; index < pieces.Count; index++)
                {
                    SkyPiece piece = pieces[index];
                    if (piece.Side == side || sky.Pictures.Count == 0)
                    {
                        Put(piece, turn, made++);
                    }
                }

                parts[side] = new SubMeshDescriptor(first * INDICES, (made - first) * INDICES);
            }

            // All sides at once. One after the other, a side would share triangles for a moment with one that still has
            // those of the last time, and Unity warns of that.
            mesh.SetSubMeshes(parts, 0, parts.Length, UnityObjects.AS_GIVEN);
            mesh.SetVertexBufferData(vertices, 0, 0, made * CORNERS, 0, UnityObjects.AS_GIVEN);
            renderer.transform.localPosition = MapSpace.ToUnityPosition(eye);
        }

        public void Dispose()
        {
            LetGo();
            CoreUtils.Destroy(mesh);
        }

        private static MapTurn TurnAt(Sky sky, double seconds)
        {
            if (sky.DegreesPerSecond == 0 || sky.Axis == MapPlace.Zero)
            {
                return MapTurn.Identity;
            }

            double degrees = sky.DegreesPerSecond * seconds % ROUND;
            return MapTurn.CreateFromAxisAngle(MapPlace.Normalize(sky.Axis), (float)(degrees * RADIANS));
        }

        private bool HasPicturesOf(Sky sky)
        {
            if (names == null || names.Count != sky.Pictures.Count)
            {
                return false;
            }

            for (int side = 0; side < names.Count; side++)
            {
                if (names[side] != sky.Pictures[side])
                {
                    return false;
                }
            }

            return true;
        }

        private void Put(in SkyPiece piece, MapTurn turn, int index)
        {
            int at = index * CORNERS;
            vertices[at] = Turned(piece.First, turn);
            vertices[at + 1] = Turned(piece.Second, turn);
            vertices[at + 2] = Turned(piece.Third, turn);
            vertices[at + 3] = Turned(piece.Fourth, turn);
        }

        private static Vertex Turned(in SkyCorner corner, MapTurn turn) => new Vertex
        {
            Place = MapSpace.ToUnityPosition(MapPlace.Transform(corner.Way, turn)),
            OnPicture = new Vector2(corner.OnPicture.X, corner.OnPicture.Y),
        };

        // For at least so many pieces. The triangles are always the same.
        private void MakeRoom(int pieces)
        {
            if (vertices.Length >= pieces * CORNERS && vertices.Length > 0)
            {
                return;
            }

            int room = Mathf.NextPowerOfTwo(Math.Max(pieces, ROOM));
            vertices = new Vertex[room * CORNERS];
            int[] indices = Enumerable.Range(0, room).SelectMany(piece => new[] { 0, 1, 2, 0, 2, 3 }
                .Select(corner => piece * CORNERS + corner)).ToArray();
            mesh.SetVertexBufferParams(vertices.Length, LAYOUT);

            // Unity looks at all vertices, also those that no triangle uses. When it finds numbers without sense among
            // them, it throws away the whole mesh.
            mesh.SetVertexBufferData(vertices, 0, 0, vertices.Length, 0, UnityObjects.AS_GIVEN);
            mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt32);
            mesh.SetIndexBufferData(indices, 0, 0, indices.Length, UnityObjects.AS_GIVEN);
        }

        private void LetGo()
        {
            names = null;
            shelf?.Dispose();
            shelf = null;
            foreach (Material material in materials)
            {
                CoreUtils.Destroy(material);
            }

            materials = new Material[0];
        }
    }
}

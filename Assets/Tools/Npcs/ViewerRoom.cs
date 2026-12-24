using System.Collections.Generic;
using Overdue.Unity.Space;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdue.Tools.Npcs
{
    /// <summary>
    /// The NPC viewer's empty room: a floor, four walls and a ceiling in a plain checkered grey, its squares
    /// 64 units wide, drawn with the material given. It is a room of the viewer's own, not one of the game.
    /// </summary>
    public static class ViewerRoom
    {
        private const float HALF_WIDTH_UNITS = 512f;
        private const float HEIGHT_UNITS = 384f;
        private const float SQUARE_UNITS = 64f;
        private const int TEXTURE_SIZE = 64;
        private const int LINE_PIXELS = 1;

        private static readonly int BASE_MAP_PROPERTY = Shader.PropertyToID("_BaseMap");
        private static readonly int CULL_PROPERTY = Shader.PropertyToID("_Cull");

        private static readonly Color FLOOR_LIGHT = new Color(0.62f, 0.62f, 0.64f);
        private static readonly Color WALL_LIGHT = new Color(0.42f, 0.43f, 0.46f);
        private static readonly Color CEILING_LIGHT = new Color(0.26f, 0.26f, 0.28f);

        /// <summary>Builds the room under the parent, its floor at the parent's origin.</summary>
        /// <param name="modelTemplate">A material whose shader has "_BaseMap" and "_Cull".</param>
        /// <param name="created">Receives the mesh, texture and material made, which the caller destroys.</param>
        public static GameObject Build(Transform parent, Material modelTemplate, ICollection<Object> created)
        {
            float half = MapSpace.ToUnityLength(HALF_WIDTH_UNITS);
            float height = MapSpace.ToUnityLength(HEIGHT_UNITS);
            float square = MapSpace.ToUnityLength(SQUARE_UNITS);

            var positions = new List<Vector3>();
            var coordinates = new List<Vector2>();
            var colors = new List<Color>();
            var triangles = new List<int>();

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 sizeAlong, Color light)
            {
                int first = positions.Count;
                positions.AddRange(new[] { a, b, c, d });
                coordinates.AddRange(new[]
                {
                    Vector2.zero, new Vector2(sizeAlong.x / square, 0f), sizeAlong / square,
                    new Vector2(0f, sizeAlong.y / square),
                });
                colors.AddRange(new[] { light, light, light, light });
                triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }

            var size = new Vector2(half * 2f, half * 2f);
            var wall = new Vector2(half * 2f, height);
            Quad(new Vector3(-half, 0f, -half), new Vector3(half, 0f, -half), new Vector3(half, 0f, half),
                new Vector3(-half, 0f, half), size, FLOOR_LIGHT);
            Quad(new Vector3(-half, height, -half), new Vector3(half, height, -half), new Vector3(half, height, half),
                new Vector3(-half, height, half), size, CEILING_LIGHT);
            Quad(new Vector3(-half, 0f, half), new Vector3(half, 0f, half), new Vector3(half, height, half),
                new Vector3(-half, height, half), wall, WALL_LIGHT);
            Quad(new Vector3(-half, 0f, -half), new Vector3(half, 0f, -half), new Vector3(half, height, -half),
                new Vector3(-half, height, -half), wall, WALL_LIGHT * 0.9f);
            Quad(new Vector3(half, 0f, -half), new Vector3(half, 0f, half), new Vector3(half, height, half),
                new Vector3(half, height, -half), wall, WALL_LIGHT * 0.95f);
            Quad(new Vector3(-half, 0f, -half), new Vector3(-half, 0f, half), new Vector3(-half, height, half),
                new Vector3(-half, height, -half), wall, WALL_LIGHT * 0.85f);

            var mesh = new Mesh { name = "Viewer room", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(positions);
            mesh.SetUVs(0, coordinates);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            created.Add(mesh);

            Texture2D checker = CreateChecker();
            created.Add(checker);
            var material = new Material(modelTemplate) { name = "Viewer room", hideFlags = HideFlags.DontSave };
            material.SetTexture(BASE_MAP_PROPERTY, checker);
            // Seen from inside and out alike.
            material.SetFloat(CULL_PROPERTY, (float)CullMode.Off);
            created.Add(material);

            var room = new GameObject("Viewer room") { hideFlags = HideFlags.DontSave };
            room.transform.SetParent(parent, false);
            room.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = room.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return room;
        }

        // Two greys in a square of four, with a thin darker line round each square.
        private static Texture2D CreateChecker()
        {
            var texture = new Texture2D(TEXTURE_SIZE, TEXTURE_SIZE, TextureFormat.RGBA32, true)
            {
                name = "Viewer room squares",
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
            };
            var pixels = new Color32[TEXTURE_SIZE * TEXTURE_SIZE];
            int halfSize = TEXTURE_SIZE / 2;
            for (int y = 0; y < TEXTURE_SIZE; y++)
            {
                for (int x = 0; x < TEXTURE_SIZE; x++)
                {
                    bool isLine = x % halfSize < LINE_PIXELS || y % halfSize < LINE_PIXELS;
                    bool isDark = (x < halfSize) != (y < halfSize);
                    byte value = isLine ? (byte)150 : isDark ? (byte)200 : (byte)225;
                    pixels[y * TEXTURE_SIZE + x] = new Color32(value, value, value, 255);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }
}

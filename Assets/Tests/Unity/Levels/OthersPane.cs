using System;
using Overdue.Unity.Space;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Overdue.Tests
{
    /// <summary>
    /// Something that another part draws into the level: a pane across the whole view, of one colour, as an ordinary
    /// renderer of Unity's.
    /// </summary>
    internal sealed class OthersPane : IDisposable
    {
        /// <summary>The queue of people and things, and that of glass and smoke: spec.md, 6.</summary>
        public const int SOLID = 2460;

        public const int SEEN_THROUGH = 3000;

        private readonly GameObject pane = GameObject.CreatePrimitive(PrimitiveType.Quad);
        private readonly Material material;

        /// <param name="distance">How far along +X, in map units.</param>
        public OthersPane(float distance, Color color, int queue = SEEN_THROUGH)
        {
            material = new Material(Shader.Find("Hidden/Overdue/Tests/Plain")) { color = color, renderQueue = queue };
            pane.GetComponent<MeshRenderer>().sharedMaterial = material;
            pane.transform.position = MapSpace.ToUnityPosition(new System.Numerics.Vector3(distance, 0, 0));
            pane.transform.rotation = Quaternion.LookRotation(
                MapSpace.ToUnityDirection(System.Numerics.Vector3.UnitX), Vector3.up);
            pane.transform.localScale = Vector3.one * MapSpace.ToUnityLength(distance * 3);
        }

        public void Dispose()
        {
            Object.DestroyImmediate(pane);
            Object.DestroyImmediate(material);
        }
    }
}

using UnityEngine;
using UnityEngine.Rendering;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// Makes objects of Unity's that belong to no scene and are never saved. Who asks for one has to destroy it.
    /// </summary>
    internal static class UnityObjects
    {
        public const HideFlags HIDDEN = HideFlags.HideAndDontSave;

        // The view has worked out the bounds by itself, and hands over indices that fit.
        public const MeshUpdateFlags AS_GIVEN = MeshUpdateFlags.DontRecalculateBounds
            | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;

        /// <summary>A place for others below it, or below nothing when the parent is null.</summary>
        public static GameObject MakePlace(string name, Transform parent)
        {
            var place = new GameObject(name) { hideFlags = HIDDEN };
            place.transform.SetParent(parent, false);
            return place;
        }

        public static Mesh MakeMesh(string name) => new Mesh { name = name, hideFlags = HIDDEN };

        public static Material MakeMaterial(Shader shader, string name, int queue) =>
            new Material(shader) { name = name, hideFlags = HIDDEN, renderQueue = queue };

        /// <summary>Has Unity draw a mesh wherever the parent stands, without any light of Unity's.</summary>
        /// <param name="bounds">What Unity leaves the mesh out by, and by whose middle it sorts.</param>
        public static MeshRenderer Draw(Mesh mesh, Material material, in Bounds bounds, Transform parent)
        {
            mesh.bounds = bounds;
            GameObject place = MakePlace(mesh.name, parent);
            place.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = place.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.localBounds = bounds;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            renderer.allowOcclusionWhenDynamic = false;
            return renderer;
        }
    }
}

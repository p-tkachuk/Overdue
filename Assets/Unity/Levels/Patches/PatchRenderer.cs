using UnityEngine;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// Has Unity draw one run of patches, another one in each frame. What it has of Unity's goes with its parent.
    /// </summary>
    internal sealed class PatchRenderer
    {
        // In meters. Unity is to leave it out nowhere, and sorts it by where it is put.
        private static readonly Bounds EVERYWHERE = new Bounds(Vector3.zero, Vector3.one * 100000f);

        private readonly MeshRenderer renderer;
        private readonly MeshFilter filter;
        private readonly Transform place;

        // As Unity has them; asking Unity would take longer.
        private Mesh mesh;
        private Material material;
        private Transform parent;
        private Vector3 at;
        private int order;
        private bool isShown = true;

        /// <param name="number">The index of its <see cref="PatchRunNumbers"/>.</param>
        public PatchRenderer(int number, Mesh mesh, Material material, Transform parent)
        {
            this.mesh = mesh;
            this.material = material;
            this.parent = parent;
            renderer = UnityObjects.Draw(mesh, material, EVERYWHERE, parent);
            renderer.SetShaderUserValue((uint)number);
            filter = renderer.GetComponent<MeshFilter>();
            place = renderer.transform;
        }

        /// <summary>Has it draw with these from now on.</summary>
        public void Show(Mesh nextMesh, Material nextMaterial)
        {
            if (nextMesh != mesh)
            {
                mesh = nextMesh;
                filter.sharedMesh = nextMesh;
            }

            if (nextMaterial != material)
            {
                material = nextMaterial;
                renderer.sharedMaterial = nextMaterial;
            }

            SetShown(true);
        }

        public void Hide() => SetShown(false);

        /// <summary>Gives it its turn.</summary>
        /// <param name="nextParent">Those with the same one are drawn together if it is a group of Unity's.</param>
        /// <param name="nextAt">Where it is for Unity, which sorts by it, from its parent.</param>
        /// <param name="nextOrder">The highest comes last.</param>
        public void Put(Transform nextParent, Vector3 nextAt, int nextOrder)
        {
            if (nextParent != parent)
            {
                parent = nextParent;
                place.SetParent(nextParent, false);
            }

            // Unity's own comparison takes places for the same that are not.
            if (!nextAt.Equals(at))
            {
                at = nextAt;
                place.localPosition = nextAt;
            }

            if (nextOrder != order)
            {
                order = nextOrder;
                renderer.sortingOrder = nextOrder;
            }
        }

        private void SetShown(bool isShownNow)
        {
            if (isShownNow != isShown)
            {
                isShown = isShownNow;
                renderer.enabled = isShownNow;
            }
        }
    }
}

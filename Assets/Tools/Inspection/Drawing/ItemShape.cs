using System.Collections.Generic;
using System.Numerics;
using Overdue.Unity.Space;

namespace Overdue.Tools.Inspection
{
    /// <summary>One item as the inspector draws and picks it, where it is now. All places are in the map.</summary>
    internal abstract class ItemShape
    {
        private readonly int modelsGiven;
        private bool isPickable;
        private bool isHighlighted;

        protected ItemShape(SceneItem item)
        {
            Item = item;
            modelsGiven = ModelsGivenTo(item);
        }

        public SceneItem Item { get; }

        /// <summary>Whether it was made of another model than its entity has now.</summary>
        public bool IsOutdated => modelsGiven != ModelsGivenTo(Item);

        /// <summary>What a ray can meet of it. Another one each time that it has moved.</summary>
        public PickTarget Target { get; private set; }

        /// <summary>The edges that mark it: of the box around it, or its own.</summary>
        public abstract IReadOnlyList<(Vector3 Start, Vector3 End)> Edges { get; }

        public Vector3 Middle => (Target.Mins + Target.Maxs) / 2f;

        public bool IsPickable
        {
            get => isPickable;
            set => Target.IsPickable = isPickable = value;
        }

        public bool IsHighlighted
        {
            get => isHighlighted;
            set => Target.IsHighlighted = isHighlighted = value;
        }

        /// <summary>Follows its entity.</summary>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        /// <returns>Whether it looks otherwise now, or stands elsewhere.</returns>
        public abstract bool Follow(float share);

        /// <summary>Its triangles, as Unity has them.</summary>
        public abstract void AddTriangles(TriangleList into);

        // A dialog or a scene can give somebody another one.
        private static int ModelsGivenTo(SceneItem item) =>
            item.Form == ItemForm.Model ? item.Entity.Look.ModelsGiven : 0;

        protected void Aim(PickTarget target)
        {
            target.IsPickable = isPickable;
            target.IsHighlighted = isHighlighted;
            Target = target;
        }

        /// <summary>Adds corners, three a triangle, with nothing for a rim to grow along.</summary>
        protected static void Add(IReadOnlyList<Vector3> corners, TriangleList into)
        {
            foreach (Vector3 corner in corners)
            {
                into.Add(MapSpace.ToUnityPosition(corner), UnityEngine.Vector3.zero);
            }
        }
    }
}

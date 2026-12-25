using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Models;
using UnityEngine;
using UnityEngine.Rendering;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>What all things with the same model share: its meshes, its boxes and the looks it has.</summary>
    internal sealed class ModelForm : IDisposable
    {
        // By the surface; null for one without triangles.
        private readonly Mesh[] meshes;

        // By the frame, also of one that the model does not have.
        private readonly Dictionary<int, Box> boxes = new Dictionary<int, Box>();
        private readonly PassShelf passes;
        private readonly Dictionary<ModelLook, LookForm> looks = new Dictionary<ModelLook, LookForm>();

        public ModelForm(IModel model, string name, PassShelf passes)
        {
            Model = model;
            this.passes = passes;
            meshes = model.Surfaces.Select((surface, index) =>
                surface.Triangles.Count > 0 ? ModelMesh.Make($"{name}, surface {index}", surface) : null).ToArray();
        }

        public IModel Model { get; }

        public IReadOnlyList<Mesh> Meshes => meshes;

        /// <param name="look">One of the model.</param>
        public LookForm Get(ModelLook look)
        {
            if (!looks.TryGetValue(look, out LookForm form))
            {
                form = new LookForm(this, look, passes);
                looks.Add(look, form);
            }

            return form;
        }

        /// <summary>A box around all that it can show at a moment, but for what its face does.</summary>
        public Box BoxAt(Moment moment)
        {
            Box box = BoxOf(moment.Frame);
            if (moment.Next == moment.Frame)
            {
                return box;
            }

            Box next = BoxOf(moment.Next);
            return new Box(MapVector.Min(box.Lowest, next.Lowest), MapVector.Max(box.Highest, next.Highest));
        }

        public void Dispose()
        {
            foreach (Mesh mesh in meshes)
            {
                CoreUtils.Destroy(mesh);
            }
        }

        private Box BoxOf(int frame)
        {
            if (!boxes.TryGetValue(frame, out Box box))
            {
                box = Model.BoxOf(frame);
                boxes.Add(frame, box);
            }

            return box;
        }
    }
}

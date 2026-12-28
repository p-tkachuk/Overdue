using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdue.Tools.Inspection
{
    /// <summary>Where the inspector's meshes are in the scene, with their materials. To be destroyed with its level.</summary>
    internal sealed class OverlayGroup
    {
        private const string NAME = "Inspection";

        private readonly GameObject owner;
        private readonly List<OverlayPart> parts = new List<OverlayPart>();

        public OverlayGroup(Shader fillShader, Shader lineShader)
        {
            owner = new GameObject(NAME) { hideFlags = HideFlags.DontSave };
            Materials = new InspectionMaterials(fillShader, lineShader);
        }

        public InspectionMaterials Materials { get; }

        public OverlayPart Add(string name, params Material[] drawnWith)
        {
            var part = new OverlayPart(owner.transform, name, drawnWith);
            parts.Add(part);
            return part;
        }

        public void Destroy()
        {
            parts.ForEach(part => part.Destroy());
            parts.Clear();
            Materials.Destroy();
            CoreUtils.Destroy(owner);
        }
    }

    /// <summary>What is gathered for some meshes, kept so that following what moves makes no new lists.</summary>
    internal sealed class Gathered
    {
        public TriangleList Solids { get; } = new TriangleList();

        public TriangleList Volumes { get; } = new TriangleList();

        public TriangleList Markers { get; } = new TriangleList();

        public List<(Vector3 Start, Vector3 End)> Edges { get; } = new List<(Vector3, Vector3)>();

        public void Clear()
        {
            Solids.Clear();
            Volumes.Clear();
            Markers.Clear();
            Edges.Clear();
        }

        public void AddEdges(IReadOnlyList<(System.Numerics.Vector3 Start, System.Numerics.Vector3 End)> edges)
        {
            foreach ((System.Numerics.Vector3 start, System.Numerics.Vector3 end) in edges)
            {
                Edges.Add((Unity.Space.MapSpace.ToUnityPosition(start), Unity.Space.MapSpace.ToUnityPosition(end)));
            }
        }
    }
}

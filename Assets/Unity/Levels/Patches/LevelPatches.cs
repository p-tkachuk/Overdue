using System;
using System.Collections.Generic;
using Overdue.Showing;
using Overdue.Unity.Space;
using UnityEngine;
using UnityEngine.Rendering;
using MapVector4 = System.Numerics.Vector4;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// All that floats in a level as smoke and sparks do. It is given anew for each frame, and what one frame has taken
    /// of Unity's is kept for the next ones.
    /// </summary>
    internal sealed class LevelPatches : IDisposable
    {
        private readonly PatchNumbers numbers = new PatchNumbers();
        private readonly PatchMeshes meshes = new PatchMeshes();
        private readonly PatchLooks looks;
        private readonly Transform place;

        // Those of the frame, and what draws each of them. Of the latter there are as many as were ever needed.
        private readonly List<PatchRun> runs = new List<PatchRun>();
        private readonly List<PatchRenderer> renderers = new List<PatchRenderer>();

        // One for every two renderers, as that is the most that can be needed at once.
        private readonly List<Transform> groups = new List<Transform>();
        private int usedGroups;
        private bool hadGroups;

        /// <param name="parent">Where Unity has the level.</param>
        public LevelPatches(Shader shader, Transform parent)
        {
            looks = new PatchLooks(shader);
            place = UnityObjects.MakePlace("Patches", parent).transform;
        }

        /// <summary>
        /// Those of the frame that are sorted with all that is seen through. After <see cref="Show"/> each of them has
        /// to be given its place with <see cref="Put"/>.
        /// </summary>
        public FarthestFirst<PatchRenderer> Sorted { get; } = new FarthestFirst<PatchRenderer>();

        /// <summary>Whether some are in groups of Unity's, or were in the last frame.</summary>
        public bool HasGroups => hadGroups || usedGroups > 0;

        /// <param name="patches">All of the frame. They are read now, and not kept.</param>
        public void Show(List<Patch> patches)
        {
            hadGroups = usedGroups > 0;
            usedGroups = 0;
            Sorted.Clear();
            int before = runs.Count;
            runs.Clear();
            if (patches.Count > 0)
            {
                meshes.MakeUpTo(patches.Count);
                WriteCorners(patches);
                FindRuns(patches);
                WriteRuns();
                numbers.Send();
            }

            int order = DrawingOrder.FIRST_PATCH;
            for (int index = 0; index < runs.Count; index++)
            {
                PatchRun run = runs[index];
                PatchRenderer renderer = ShowRun(index, run);
                if (run.At is { } at)
                {
                    Sorted.Add(renderer, index, at);
                }
                else
                {
                    renderer.Put(place, Vector3.zero, order);
                    order = Math.Min(order + 1, DrawingOrder.LAST_PATCH);
                }
            }

            for (int index = runs.Count; index < before; index++)
            {
                renderers[index].Hide();
            }
        }

        /// <summary>
        /// Has Unity sort some that follow each other in <see cref="Sorted"/> by one place, and draw one after the other
        /// there with nothing in between.
        /// </summary>
        /// <param name="first">The index of the first one.</param>
        /// <param name="end">That after the last one.</param>
        /// <param name="at">In Unity.</param>
        public void Put(int first, int end, Vector3 at)
        {
            if (end - first == 1)
            {
                Sorted[first].Put(place, at, 0);
                return;
            }

            Transform group = groups[usedGroups++];
            group.localPosition = at;
            for (int index = first; index < end; index++)
            {
                Sorted[index].Put(group, Vector3.zero, index - first);
            }
        }

        public void Dispose()
        {
            // While the game runs Unity destroys things only at the end of the frame.
            place.gameObject.SetActive(false);
            CoreUtils.Destroy(place.gameObject);
            looks.Dispose();
            meshes.Dispose();
            numbers.Dispose();
        }

        private static PatchCornerNumbers NumbersOf(in PatchCorner corner, in MapVector4 color) =>
            new PatchCornerNumbers
            {
                Place = MapSpace.ToUnityPosition(corner.Place),
                OnPicture = new Vector2(corner.Part.X, corner.Part.Y),
                Color = new Vector4(color.X, color.Y, color.Z, color.W * corner.Alpha),
            };

        private void WriteCorners(List<Patch> patches)
        {
            Span<PatchCornerNumbers> corners = numbers.WriteCorners(patches.Count);
            int next = 0;
            for (int index = 0; index < patches.Count; index++)
            {
                Patch patch = patches[index];
                corners[next++] = NumbersOf(patch.First, patch.Color);
                corners[next++] = NumbersOf(patch.Second, patch.Color);
                corners[next++] = NumbersOf(patch.Third, patch.Color);
                corners[next++] = NumbersOf(patch.Fourth, patch.Color);
            }
        }

        private void FindRuns(List<Patch> patches)
        {
            int first = 0;
            Patch before = patches[0];
            for (int index = 1; index < patches.Count; index++)
            {
                Patch patch = patches[index];
                if (patch.Paint != before.Paint || patch.At != before.At)
                {
                    runs.Add(new PatchRun(before.Paint, before.At, first, index - first));
                    first = index;
                    before = patch;
                }
            }

            runs.Add(new PatchRun(before.Paint, before.At, first, patches.Count - first));
        }

        private void WriteRuns()
        {
            Span<PatchRunNumbers> written = numbers.WriteRuns(runs.Count);
            for (int index = 0; index < runs.Count; index++)
            {
                written[index] = new PatchRunNumbers { First = runs[index].First, Count = runs[index].Count };
            }
        }

        private PatchRenderer ShowRun(int index, in PatchRun run)
        {
            Mesh mesh = meshes.For(run.Count);
            Material material = looks.Get(run.Paint).MaterialFor(run.At.HasValue);
            if (index == renderers.Count)
            {
                renderers.Add(new PatchRenderer(index, mesh, material, place));
                if (renderers.Count % 2 == 0)
                {
                    GameObject group = UnityObjects.MakePlace("Patches at one place", place);
                    group.AddComponent<SortingGroup>();
                    groups.Add(group.transform);
                }
            }

            renderers[index].Show(mesh, material);
            return renderers[index];
        }
    }
}

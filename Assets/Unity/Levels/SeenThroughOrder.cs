using Overdue.Unity.Space;
using UnityEngine;
using UnityEngine.Rendering;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// Has Unity draw the things that are seen through and the patches with the glass of the map, the farthest first.
    /// Of those that are equally far the things come first, and then the patches in the order of their list.
    /// </summary>
    internal static class SeenThroughOrder
    {
        // In meters: Unity tells two things apart that are so much nearer or farther, however far they are.
        private const float APART = 0.0002f;

        // In one group. Unity keeps so many in their order, but takes long to take in many at once.
        private const int MOST_IN_GROUP = 4000;

        /// <param name="things">Not sorted yet.</param>
        /// <param name="patches">Those of the frame.</param>
        /// <param name="eye">In the map.</param>
        public static void Arrange(FarthestFirst<DrawnModel> things, LevelPatches patches, MapVector eye)
        {
            FarthestFirst<PatchRenderer> runs = patches.Sorted;
            things.Sort(eye);
            runs.Sort(eye);
            var queue = new Queue(MapSpace.ToUnityPosition(eye));
            int thing = 0;
            int run = 0;
            while (thing < things.Count || run < runs.Count)
            {
                if (run == runs.Count || (thing < things.Count && things.AwayOf(thing) >= runs.AwayOf(run)))
                {
                    things[thing].SortBy(queue.Next(things.PlaceOf(thing)));
                    thing++;
                }
                else
                {
                    float nextThing = thing < things.Count ? things.AwayOf(thing) : float.NegativeInfinity;
                    int end = EndOfGroup(runs, run, nextThing, queue);
                    patches.Put(run, end, queue.Next(runs.PlaceOf(run)));
                    run = end;
                }
            }

            if (things.Count > 0 || patches.HasGroups)
            {
                // Or Unity would go by where they were in the last frame.
                SortingGroup.UpdateAllSortingGroups();
            }
        }

        // Those that Unity could not tell apart by how far they are, up to the next thing.
        private static int EndOfGroup(FarthestFirst<PatchRenderer> runs, int first, float nextThing, in Queue queue)
        {
            float nearest = queue.DistanceOf(runs.PlaceOf(first)) - APART;
            int end = first + 1;
            while (end < runs.Count && end - first < MOST_IN_GROUP && runs.AwayOf(end) > nextThing
                && queue.DistanceOf(runs.PlaceOf(end)) > nearest)
            {
                end++;
            }

            return end;
        }

        /// <summary>
        /// Finds places in Unity by which Unity has things come one after the other that are given the farthest first.
        /// </summary>
        private struct Queue
        {
            private readonly Vector3 eye;

            // How far the last one is that has its place.
            private float before;

            public Queue(Vector3 eye)
            {
                this.eye = eye;
                before = float.PositiveInfinity;
            }

            public readonly float DistanceOf(MapVector place) =>
                Vector3.Distance(MapSpace.ToUnityPosition(place), eye);

            /// <summary>Its own place, or one just before it when the last one is as far.</summary>
            public Vector3 Next(MapVector inMap)
            {
                Vector3 place = MapSpace.ToUnityPosition(inMap);
                float away = Vector3.Distance(place, eye);
                if (away > before - APART)
                {
                    float nearer = Mathf.Max(before - APART, 0);
                    place = eye + (place - eye) * (away > 0 ? nearer / away : 1);
                    away = nearer;
                }

                before = away;
                return place;
            }
        }
    }
}

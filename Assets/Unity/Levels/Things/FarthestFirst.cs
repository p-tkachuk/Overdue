using System;
using System.Collections.Generic;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// Sorts things by how far they are from the eye, the farthest first. Of those that are equally far the one with
    /// the higher number comes last.
    /// </summary>
    internal sealed class FarthestFirst<T>
    {
        private static readonly Comparison<Sorted> ORDER = Compare;

        private readonly List<Sorted> all = new List<Sorted>();

        public int Count => all.Count;

        /// <summary>After <see cref="Sort"/> they are in their order.</summary>
        public T this[int index] => all[index].Thing;

        public void Clear() => all.Clear();

        /// <param name="number">No two have the same.</param>
        /// <param name="at">Where it is in the map.</param>
        public void Add(T thing, int number, MapVector at) => all.Add(new Sorted(thing, number, at));

        public void Sort(MapVector eye)
        {
            for (int index = 0; index < all.Count; index++)
            {
                Sorted one = all[index];
                one.Away = MapVector.DistanceSquared(one.At, eye);
                all[index] = one;
            }

            all.Sort(ORDER);
        }

        /// <summary>Where it is in the map.</summary>
        public MapVector PlaceOf(int index) => all[index].At;

        /// <summary>
        /// After <see cref="Sort"/>: the higher, the farther it is, and the same for all that are equally far.
        /// </summary>
        public float AwayOf(int index) => all[index].Away;

        private static int Compare(Sorted one, Sorted other)
        {
            int byWay = other.Away.CompareTo(one.Away);
            return byWay != 0 ? byWay : one.Number.CompareTo(other.Number);
        }

        private struct Sorted
        {
            public Sorted(T thing, int number, MapVector at)
            {
                Thing = thing;
                Number = number;
                At = at;
                Away = 0;
            }

            public T Thing { get; }

            public int Number { get; }

            public MapVector At { get; }

            public float Away { get; set; }
        }
    }
}

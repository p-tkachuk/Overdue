using System;
using System.Collections.Generic;
using Overdue.Unity.Space;
using UnityEngine;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// Sorts things by how far they are from the eye, the farthest first. Of those that are equally far the one with
    /// the higher number comes last.
    /// </summary>
    internal sealed class FarthestFirst<T>
    {
        // In meters: Unity tells two things apart that are so much nearer or farther, however far they are.
        private const float APART = 0.0002f;

        private static readonly Comparison<Sorted> ORDER = Compare;

        private readonly List<Sorted> all = new List<Sorted>();

        public int Count => all.Count;

        /// <summary>After <see cref="Sort"/> they are in their order.</summary>
        public T this[int index] => all[index].Thing;

        public void Clear() => all.Clear();

        /// <param name="number">That of the entity.</param>
        /// <param name="at">Where it is in the map.</param>
        public void Add(T thing, int number, MapVector at) => all.Add(new Sorted(thing, number, at));

        public void Sort(MapVector eye)
        {
            Vector3 from = MapSpace.ToUnityPosition(eye);
            for (int index = 0; index < all.Count; index++)
            {
                Sorted one = all[index];
                one.Away = MapVector.DistanceSquared(one.At, eye);
                all[index] = one;
            }

            all.Sort(ORDER);
            float before = float.PositiveInfinity;
            for (int index = 0; index < all.Count; index++)
            {
                Sorted one = all[index];
                Vector3 place = MapSpace.ToUnityPosition(one.At);
                float away = Vector3.Distance(place, from);
                if (away > before - APART)
                {
                    float nearer = Mathf.Max(before - APART, 0);
                    place = from + (place - from) * (away > 0 ? nearer / away : 1);
                    away = nearer;
                }

                before = away;
                one.Place = place;
                all[index] = one;
            }
        }

        /// <summary>
        /// A place in Unity by which Unity puts it into the same order: its own, or one just before it when another
        /// thing is as far.
        /// </summary>
        public Vector3 PlaceOf(int index) => all[index].Place;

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
                Place = default;
            }

            public T Thing { get; }

            public int Number { get; }

            public MapVector At { get; }

            public float Away { get; set; }

            public Vector3 Place { get; set; }
        }
    }
}

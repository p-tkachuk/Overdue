using System;
using Overdue.Models;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// A model that stands somewhere in the level and is drawn there. It owns what is made for this one alone.
    /// </summary>
    internal sealed class DrawnModel : IDisposable
    {
        private readonly LookForm look;
        private readonly ThingShape shape;
        private readonly GameObject place;

        // Unity sorts all that is below it as one, by where it is.
        private readonly Transform sortedPlace;
        private readonly PassRenderers solid;
        private readonly PassRenderers sorted;
        private bool isShown;

        /// <param name="light">What falls on it; null for one that is always at full light.</param>
        /// <param name="parent">Where Unity has the level.</param>
        public DrawnModel(string name, LookForm look, LevelLight light, ThingNumbers numbers, Transform parent)
        {
            this.look = look;
            shape = new ThingShape(numbers, look, light);
            place = UnityObjects.MakePlace(name, parent);
            place.SetActive(false);
            solid = new PassRenderers(numbers.Drawings, place.transform);
            GameObject group = UnityObjects.MakePlace("Sorted", place.transform);
            group.AddComponent<SortingGroup>();
            sortedPlace = group.transform;
            sorted = new PassRenderers(numbers.Drawings, sortedPlace);
        }

        /// <summary>Around all of it in Unity as it stands, but for what its face does.</summary>
        public Bounds Bounds => shape.Bounds;

        /// <summary>Whether something of it is drawn now with what is sorted.</summary>
        public bool IsSorted => isShown && sorted.HasAny;

        /// <summary>Makes what takes long, so that it need not be made as it is seen first.</summary>
        public void Arrange(Blend blend, bool isGlowing)
        {
            Arrangement arrangement = look.For(blend, isGlowing);
            solid.Take(arrangement.Solid);
            sorted.Take(arrangement.Sorted);
        }

        public void Stand(in Stance stance, Moment moment) => shape.Stand(stance, moment);

        /// <summary>To be asked in each frame in which it is seen, after <see cref="Stand"/>.</summary>
        /// <param name="face">How far each channel of its face is open.</param>
        public void Show(float[] face, in Lighting lighting, in ThingLook now, in ThingFrame frame)
        {
            shape.Show(face, lighting);
            Arrange(now.Blend, now.Glow > 0);
            solid.Show(shape, now, frame);
            sorted.Show(shape, now, frame);
            SetShown(true);
        }

        /// <summary>To be asked in each frame in which it is not seen.</summary>
        public void Hide() => SetShown(false);

        /// <summary>Gives what is solid of it its turn among that of all things.</summary>
        /// <param name="order">Where it begins.</param>
        /// <returns>Where the next one begins.</returns>
        public int TakeOrders(int order)
        {
            solid.SetFirstOrder(order);
            return order + solid.Count;
        }

        /// <summary>Has Unity sort it by a place, which is one of Unity's.</summary>
        public void SortBy(Vector3 at)
        {
            if (sortedPlace.localPosition != at)
            {
                sortedPlace.localPosition = at;
            }
        }

        public void Dispose()
        {
            // While the game runs Unity destroys things only at the end of the frame.
            place.SetActive(false);
            solid.Dispose();
            sorted.Dispose();
            shape.Dispose();
            CoreUtils.Destroy(place);
        }

        private void SetShown(bool isShownNow)
        {
            if (isShownNow != isShown)
            {
                isShown = isShownNow;
                place.SetActive(isShown);
            }
        }
    }
}

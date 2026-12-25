using System;
using Overdue.Levels;
using Overdue.Models;
using UnityEngine;
using UnityEngine.Rendering;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// A thing of the level that is a square of one colour. It owns what is made for this thing alone.
    /// </summary>
    internal sealed class Square : IDisposable
    {
        private readonly Entity thing;
        private readonly SquareForm form;
        private readonly ThingNumbers numbers;
        private readonly int standing;
        private readonly GameObject place;
        private readonly PassRenderer renderer;

        /// <param name="parent">Where Unity has the level.</param>
        public Square(Entity thing, SquareForm form, ThingNumbers numbers, Transform parent)
        {
            this.thing = thing;
            this.form = form;
            this.numbers = numbers;
            standing = numbers.Standings.Take(1);
            place = UnityObjects.MakePlace($"Square {thing.Number}", parent);
            place.SetActive(false);
            renderer = new PassRenderer(form.Drawing, numbers.Drawings, place.transform);
        }

        public int Number => thing.Number;

        public bool IsShown { get; private set; }

        /// <summary>Where it is in the map for one who sorts it: its place, moved by its offset.</summary>
        public MapVector SortedAt { get; private set; }

        /// <summary>Shows it as it is now. Whether it can be seen where it is does not matter.</summary>
        public void Show(in ThingFrame frame)
        {
            bool isSeen = !thing.Look.IsHidden && thing != frame.Shown.Unseen;
            if (isSeen)
            {
                Look look = thing.Look;
                SortedAt = OnTheWay.PlaceOf(thing, frame.Share) + look.Offset;

                // Models roll the other way than the bodies of the map, and it stands as they do.
                MapVector angles = OnTheWay.AnglesOf(thing, frame.Share);
                angles.Z = -angles.Z;
                var stands = new Standing(look.Scale, MapAngles.ToTurn(angles), SortedAt);
                numbers.Standings.Write(standing, 1)[0] = new StandingNumbers(stands, form.Places, form.Places);
                renderer.Show(standing, look.SquareColor);
            }

            if (isSeen != IsShown)
            {
                IsShown = isSeen;
                place.SetActive(isSeen);
            }
        }

        /// <summary>Of several the one with the highest order comes last.</summary>
        public void SetOrder(int order) => renderer.SetOrder(order);

        public void Dispose()
        {
            // While the game runs Unity destroys things only at the end of the frame.
            place.SetActive(false);
            renderer.Dispose();
            numbers.Standings.GiveBack(standing, 1);
            CoreUtils.Destroy(place);
        }
    }
}

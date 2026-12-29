using System;
using Overdue.Levels;
using Overdue.Models;
using UnityEngine;
using UnityEngine.Rendering;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// A thing of the level whose model is in no file, and which is all drawn at once. It owns what is made for this
    /// thing alone.
    /// </summary>
    internal abstract class MadeThing : IDisposable
    {
        private readonly Entity thing;
        private readonly int standing;
        private readonly GameObject place;
        private readonly PassRenderer renderer;

        /// <param name="drawing">What it is drawn with.</param>
        /// <param name="places">Where its places begin among all vectors.</param>
        /// <param name="parent">Where Unity has the level.</param>
        protected MadeThing(Entity thing, Drawing drawing, int places, ThingNumbers numbers, Transform parent)
        {
            this.thing = thing;
            Places = places;
            Model = thing.Look.Model;
            Numbers = numbers;
            standing = numbers.Standings.Take(1);
            place = UnityObjects.MakePlace($"Thing {thing.Number}", parent);
            place.SetActive(false);
            renderer = new PassRenderer(drawing, numbers.Drawings, place.transform);
        }

        /// <summary>The model that the thing had when this was made.</summary>
        public string Model { get; }

        public int Number => thing.Number;

        public bool IsShown { get; private set; }

        /// <summary>Where it is in the map for one who sorts it: its place, moved by its offset.</summary>
        public MapVector SortedAt { get; private set; }

        protected ThingNumbers Numbers { get; }

        /// <summary>Where its places begin among all vectors.</summary>
        protected int Places { get; }

        /// <summary>Shows it as it is now. Whether it can be seen where it is does not matter.</summary>
        public void Show(in ThingFrame frame)
        {
            bool isSeen = !thing.Look.IsHidden && thing != frame.Shown.Unseen;
            if (isSeen)
            {
                Look look = thing.Look;
                SortedAt = OnTheWay.PlaceOf(thing, frame.Share) + look.Offset;
                MapVector angles = OnTheWay.AnglesOf(thing, frame.Share);
                Paint(renderer, standing, look, angles.Z);

                // Models roll the other way than the bodies of the map, and it stands as they do.
                angles.Z = -angles.Z;
                var stands = new Standing(
                    OnTheWay.ScaleOf(thing, frame.Share), MapAngles.ToTurn(angles), SortedAt);
                Numbers.Standings.Write(standing, 1)[0] = new StandingNumbers(stands, Places, Places);
            }

            if (isSeen != IsShown)
            {
                IsShown = isSeen;
                place.SetActive(isSeen);
            }
        }

        /// <summary>Of several the one with the highest order comes last.</summary>
        public void SetOrder(int order) => renderer.SetOrder(order);

        public virtual void Dispose()
        {
            // While the game runs Unity destroys things only at the end of the frame.
            place.SetActive(false);
            renderer.Dispose();
            Numbers.Standings.GiveBack(standing, 1);
            CoreUtils.Destroy(place);
        }

        /// <summary>Tells the renderer how it looks in this frame.</summary>
        /// <param name="standing">The index of its <see cref="StandingNumbers"/>.</param>
        /// <param name="roll">That of the thing now, in degrees.</param>
        protected abstract void Paint(PassRenderer renderer, int standing, Look look, float roll);
    }
}

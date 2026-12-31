using System;
using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Unity.Space;
using UnityEngine;
using MapTurn = System.Numerics.Quaternion;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>A body that is not the world, such as a door: it is where the thing is that it belongs to.</summary>
    internal sealed class BodyStand : IDisposable
    {
        // The box that is asked for is so many units wider on every side: a door is flush with its wall.
        private const float WIDER = 4f;

        private readonly Body body;
        private readonly GameObject place;

        // It owns them.
        private readonly List<FaceGroup> groups = new List<FaceGroup>();

        // Those among them that change by themselves.
        private readonly List<FaceGroup> changing = new List<FaceGroup>();

        private bool isShown;

        private MapVector standsAt;
        private MapVector angles;

        // The box around it as it stands, in Unity, and that for the sight in the map.
        private Bounds bounds;
        private MapVector lowest;
        private MapVector highest;

        /// <param name="parent">Where Unity has the level.</param>
        public BodyStand(Body body, int index, Transform parent)
        {
            this.body = body;
            place = UnityObjects.MakePlace($"Body {index}", parent);
            place.SetActive(false);
            Stand(MapVector.Zero, MapVector.Zero);
        }

        /// <summary>Where its faces belong.</summary>
        public Transform Place => place.transform;

        public void Add(FaceGroup group)
        {
            groups.Add(group);
            if (group.Look.IsChanging)
            {
                changing.Add(group);
            }
        }

        /// <param name="thing">Whose body it is now; null when nobody has it.</param>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        /// <param name="sight">Has looked from the eye.</param>
        public void Show(Entity thing, float share, ISight sight, LevelCamera camera)
        {
            bool isThere = thing != null && !thing.Look.IsHidden;
            if (isThere)
            {
                MoveTo(thing, share);
            }

            SetShown(isThere && camera.MaySee(BoundsWithWaves()) && sight.CanSee(lowest, highest));
            if (isShown)
            {
                foreach (FaceGroup group in changing)
                {
                    group.FollowLook(camera);
                }
            }
        }

        public void Dispose()
        {
            foreach (FaceGroup group in groups)
            {
                group.Dispose();
            }
        }

        private void SetShown(bool isShownNow)
        {
            if (isShownNow != isShown)
            {
                isShown = isShownNow;
                place.SetActive(isShown);
            }
        }

        private void MoveTo(Entity thing, float share)
        {
            MapVector at = thing.PlaceNext;
            MapVector turned = thing.AnglesNext;
            MapVector before = thing.PlaceBefore;
            MapVector turnedBefore = thing.AnglesBefore;
            if (at != before || turned != turnedBefore)
            {
                at = MapVector.Lerp(before, at, share);
                turned = MapAngles.Between(turnedBefore, turned, share);
            }

            // Most stand still.
            if (at != standsAt || turned != angles)
            {
                Stand(at, turned);
            }
        }

        private void Stand(MapVector at, MapVector turned)
        {
            standsAt = at;
            angles = turned;
            MapTurn turn = MapAngles.ToTurn(turned);
            place.transform.SetLocalPositionAndRotation(
                MapSpace.ToUnityPosition(at), MapSpace.ToUnityRotation(turn));

            // How far the turned box reaches from its middle: the three halves of its size, each turned.
            MapVector middle = at + MapVector.Transform((body.Lowest + body.Highest) / 2, turn);
            MapVector half = (body.Highest - body.Lowest) / 2;
            MapVector reach = MapVector.Abs(MapVector.Transform(new MapVector(half.X, 0, 0), turn))
                + MapVector.Abs(MapVector.Transform(new MapVector(0, half.Y, 0), turn))
                + MapVector.Abs(MapVector.Transform(new MapVector(0, 0, half.Z), turn));
            bounds = new Bounds(MapSpace.ToUnityPosition(middle), MapSpace.ToUnityPosition(reach) * 2);
            var wider = new MapVector(WIDER);
            lowest = middle - reach - wider;
            highest = middle + reach + wider;
        }

        // Its waves may reach out of its box, to any side when it is turned.
        private Bounds BoundsWithWaves()
        {
            float lift = 0;
            foreach (FaceGroup group in changing)
            {
                lift = Math.Max(lift, group.Look.Lift);
            }

            Bounds widened = bounds;
            widened.Expand(2 * lift);
            return widened;
        }
    }
}

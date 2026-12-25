using System;
using Overdue.Models;
using UnityEngine;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// How a thing stands, the shape it has and the light on it, as the shader takes them. Each is worked out anew only
    /// when something has changed that it goes by.
    /// </summary>
    internal sealed class ThingShape : IDisposable
    {
        // Each of its vectors comes for all places of the model: the places, the normals, and then each of its lights.
        private const int NORMALS = 1;
        private const int LIGHTS = 2;

        private readonly ThingNumbers numbers;
        private readonly LookForm look;
        private readonly LevelLight levelLight;
        private readonly int count;
        private readonly int size;
        private readonly int first;

        private bool isStanding;
        private Stance stance;
        private Moment moment;

        private bool isPosed;
        private Moment posedMoment;
        private readonly float[] posedFace = new float[FaceChannel.COUNT];

        // Whether it has been since it came to where it stands.
        private bool isLit;
        private Lighting litLighting;
        private ModelLight light;

        /// <param name="levelLight">Null for one that is always at full light.</param>
        public ThingShape(ThingNumbers numbers, LookForm look, LevelLight levelLight)
        {
            this.numbers = numbers;
            this.look = look;
            this.levelLight = levelLight;
            count = look.Form.Model.PlaceCount;
            size = count * (LIGHTS + (levelLight == null ? 0 : look.Lights.Count));
            first = numbers.Vectors.Take(size);
            Standing = numbers.Standings.Take(1);
        }

        /// <summary>The index of its <see cref="StandingNumbers"/>.</summary>
        public int Standing { get; }

        /// <summary>Around all of it in Unity, but for what its face does.</summary>
        public Bounds Bounds { get; private set; }

        /// <summary>Where a light on its places begins among all vectors.</summary>
        /// <param name="index">Among the <see cref="LookForm.Lights"/>, or none.</param>
        public int PlaceOfLight(int index) =>
            levelLight == null || index == LookForm.NO_LIGHT
                ? DrawingNumbers.WHITE : first + (LIGHTS + index) * count;

        /// <summary>Has it stand somewhere. The rest follows as it is shown.</summary>
        public void Stand(in Stance now, Moment shown)
        {
            if (isStanding && AreSame(now, stance) && now.ScalesWhole == stance.ScalesWhole && AreSame(shown, moment))
            {
                return;
            }

            isLit &= AreSame(now, stance);
            isStanding = true;
            stance = now;
            moment = shown;
            var standing = new StandingNumbers(
                look.Form.Model.Stand(now, shown), first, first + NORMALS * count);
            numbers.Standings.Write(Standing, 1)[0] = standing;
            Bounds = standing.Around(look.Form.BoxAt(shown));
        }

        /// <summary>To be asked when it is to be seen, after <see cref="Stand"/>.</summary>
        /// <param name="face">How far each channel of its face is open.</param>
        public void Show(ReadOnlySpan<float> face, in Lighting lighting)
        {
            // Both have to follow, whatever the other one does.
            bool hasChanged = Pose(face);
            hasChanged |= levelLight != null && Light(lighting);
            if (hasChanged && levelLight != null)
            {
                Shade();
            }
        }

        public void Dispose()
        {
            numbers.Vectors.GiveBack(first, size);
            numbers.Standings.GiveBack(Standing, 1);
        }

        private static bool AreSame(in Moment one, in Moment other) =>
            one.Frame == other.Frame && one.Next == other.Next && one.Share == other.Share;

        // But for what the light does not go by.
        private static bool AreSame(in Stance one, in Stance other) =>
            one.Place == other.Place && one.Angles == other.Angles && one.Scale == other.Scale
            && one.Offset == other.Offset;

        private static bool AreSame(in Lighting one, in Lighting other) =>
            one.Number == other.Number && one.Color == other.Color && one.Lamp == other.Lamp;

        private bool Pose(ReadOnlySpan<float> face)
        {
            IModel model = look.Form.Model;
            if (isPosed && AreSame(moment, posedMoment) && (!model.HasFace || face.SequenceEqual(posedFace)))
            {
                return false;
            }

            isPosed = true;
            posedMoment = moment;
            Span<MapVector> places = numbers.Vectors.Write(first, count);
            model.Pose(moment, places, numbers.Vectors.Write(first + NORMALS * count, count));
            if (model.HasFace)
            {
                face.CopyTo(posedFace);
                model.MoveFace(moment, face, places);
            }

            return true;
        }

        private bool Light(in Lighting lighting)
        {
            if (isLit && AreSame(lighting, litLighting))
            {
                return false;
            }

            isLit = true;
            litLighting = lighting;
            light = levelLight.On(stance, lighting);
            return true;
        }

        private void Shade()
        {
            ReadOnlySpan<MapVector> normals = numbers.Vectors.Read(first + NORMALS * count, count);
            for (int index = 0; index < look.Lights.Count; index++)
            {
                levelLight.Shade(
                    light, look.Lights[index], normals, numbers.Vectors.Write(PlaceOfLight(index), count));
            }
        }
    }
}

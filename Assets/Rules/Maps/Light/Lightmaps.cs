using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>The light on the faces of a map for one who draws them.</summary>
    internal sealed class Lightmaps : ILightmaps
    {
        private const float BRIGHTEST = 255f;

        // On a face no lamp counts more.
        private const float STRONGEST = 1f;

        // No lamp has this strength, so at first all have changed.
        private const float UNKNOWN = -1f;

        private const int LAMP_NUMBERS = 256;

        private readonly LitFaces faces;
        private readonly LampPatterns lamps;
        private readonly float[] strengths = new float[LAMP_NUMBERS];
        private readonly List<Face> changed = new List<Face>();

        // For each face whether it is in the list of changed ones already.
        private readonly bool[] isChanged;

        private GlowList glows = new GlowList();
        private GlowList glowsBefore = new GlowList();

        // Those of the glows that reach the face that is painted.
        private FaceGlow[] spots = Array.Empty<FaceGlow>();

        public Lightmaps(LitFaces faces, LampPatterns lamps)
        {
            this.faces = faces;
            this.lamps = lamps;
            isChanged = new bool[faces.All.Length];
            Array.Fill(strengths, UNKNOWN);
        }

        public IReadOnlyList<Face> Update(Lights lights)
        {
            if (changed.Count > 0)
            {
                changed.Clear();
                Array.Clear(isChanged, 0, isChanged.Length);
            }

            UpdateLamps(lights);
            (glows, glowsBefore) = (glowsBefore, glows);
            glows.Take(lights.Glows);
            AddFacesOfOther(glows, glowsBefore);
            AddFacesOfOther(glowsBefore, glows);
            return changed;
        }

        public void Paint(Face face, Span<byte> samples)
        {
            if (!faces.TryFind(face.Number, out LitFace lit))
            {
                return;
            }

            ReadOnlySpan<byte> lampsOfFace = lit.Light.Lamps;
            Span<float> strengthsOfFace = stackalloc float[FaceLight.MOST_LAMPS];
            for (int lamp = 0; lamp < lampsOfFace.Length; lamp++)
            {
                strengthsOfFace[lamp] = strengths[lampsOfFace[lamp]];
            }

            int spotCount = FindSpots(lit);
            int number = 0;
            for (int row = 0; row < lit.Light.Height; row++)
            {
                for (int column = 0; column < lit.Light.Width; column++)
                {
                    Vector3 sum = lit.Light.Sum(number, strengthsOfFace);
                    for (int spot = 0; spot < spotCount; spot++)
                    {
                        sum += spots[spot].LightOn(column, row);
                    }

                    Write(sum, samples.Slice(number * FaceLight.SAMPLE_SIZE, FaceLight.SAMPLE_SIZE));
                    number++;
                }
            }
        }

        // What is too bright gets darker in all colours alike, so that it keeps its hue.
        private static void Write(Vector3 sum, Span<byte> sample)
        {
            float brightest = Math.Max(sum.X, Math.Max(sum.Y, sum.Z));
            if (brightest > BRIGHTEST)
            {
                sum *= BRIGHTEST / brightest;
            }

            sample[0] = ToByte(sum.X);
            sample[1] = ToByte(sum.Y);
            sample[2] = ToByte(sum.Z);
        }

        private static byte ToByte(float value) => (byte)Math.Clamp(MathF.Round(value), 0, byte.MaxValue);

        private void UpdateLamps(Lights lights)
        {
            for (int index = 0; index < faces.Lamps.Length; index++)
            {
                int lamp = faces.Lamps[index];
                float strength = Math.Min(lamps.Strength(lamp, lights), STRONGEST);
                if (strength != strengths[lamp])
                {
                    strengths[lamp] = strength;
                    foreach (int place in faces.FacesOfLamps[index])
                    {
                        AddChanged(place);
                    }
                }
            }
        }

        // The faces of the glows that are not in the other list too, or not as often. One that has stayed as it is
        // changes nothing.
        private void AddFacesOfOther(GlowList some, GlowList others)
        {
            for (int index = 0; index < some.Count; index++)
            {
                Glow glow = some[index];
                if (some.CountOf(glow) != others.CountOf(glow))
                {
                    AddFacesOf(glow);
                }
            }
        }

        private void AddFacesOf(Glow glow)
        {
            for (int block = 0; block < faces.Blocks.Count; block++)
            {
                if (!faces.Blocks.MayReach(glow, block, out int first, out int end))
                {
                    continue;
                }

                for (int place = first; place < end; place++)
                {
                    if (!isChanged[place] && FaceGlow.TryCreate(glow, faces.All[place], out _))
                    {
                        AddChanged(place);
                    }
                }
            }
        }

        private void AddChanged(int place)
        {
            if (!isChanged[place])
            {
                isChanged[place] = true;
                changed.Add(faces.All[place].Face);
            }
        }

        private int FindSpots(LitFace face)
        {
            if (spots.Length < glows.Count)
            {
                spots = new FaceGlow[glows.Count];
            }

            int count = 0;
            for (int index = 0; index < glows.Count; index++)
            {
                if (FaceGlow.TryCreate(glows[index], face, out FaceGlow spot))
                {
                    spots[count++] = spot;
                }
            }

            return count;
        }
    }
}

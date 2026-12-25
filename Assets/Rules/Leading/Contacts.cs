using System.Numerics;

namespace Overdue.Leading
{
    /// <summary>
    /// The surfaces that he is up against, which leave him only some of all motions. Each is known by the way it faces.
    /// </summary>
    internal sealed class Contacts
    {
        // More are never needed: three that do not lie along each other hold him already.
        private const int MOST = 4;

        // Two that face the same way as closely as this are one.
        private const float SAME = 0.9999f;

        // What is let through, as a share of the motion, as numbers are not exact.
        private const float SLACK = 0.0001f;

        // How much of a push may be left to who is held.
        private const float HARDLY = 0.01f;

        // How far he keeps off a surface that he goes along, so that he does not graze it: far less than can be seen,
        // and enough for the numbers of places far out in a map.
        private const float OFF = 0.002f;

        private readonly Vector3[] sides = new Vector3[MOST];
        private int count;

        public bool IsNone => count == 0;

        public void Clear() => count = 0;

        /// <summary>Whether they leave nothing of a push that way, as in a corner.</summary>
        public bool Hold(Vector3 way) => Leave(way, out _).Length() < HARDLY;

        /// <summary>A way along the surfaces, a hair away from them. Who does not move is not moved.</summary>
        public Vector3 KeepOff(Vector3 way)
        {
            if (way != Vector3.Zero)
            {
                for (int index = 0; index < count; index++)
                {
                    way += sides[index] * OFF;
                }
            }

            return way;
        }

        public void Add(Vector3 side)
        {
            for (int index = 0; index < count; index++)
            {
                if (Vector3.Dot(sides[index], side) > SAME)
                {
                    return;
                }
            }

            if (count < MOST)
            {
                sides[count++] = side;
            }
        }

        /// <summary>What is left of a motion: of all that go into no surface, the one nearest to it.</summary>
        /// <param name="back">How hard the surfaces push back, all together: what they have taken of it.</param>
        public Vector3 Leave(Vector3 motion, out float back)
        {
            back = 0f;
            float slack = SLACK * motion.Length();
            if (IsLeft(motion, slack))
            {
                return motion;
            }

            for (int one = 0; one < count; one++)
            {
                back = -Vector3.Dot(motion, sides[one]);
                Vector3 left = motion + back * sides[one];
                if (back > 0f && IsLeft(left, slack))
                {
                    return left;
                }
            }

            for (int one = 0; one < count; one++)
            {
                for (int other = one + 1; other < count; other++)
                {
                    if (TryBoth(motion, sides[one], sides[other], out Vector3 left, out back) && IsLeft(left, slack))
                    {
                        return left;
                    }
                }
            }

            back = motion.Length();
            return Vector3.Zero;
        }

        // Two surfaces push back at once, each so hard that nothing goes into either. False if one would have to pull.
        private static bool TryBoth(Vector3 motion, Vector3 one, Vector3 other, out Vector3 left, out float back)
        {
            float shared = Vector3.Dot(one, other);
            float own = 1f - shared * shared;
            float intoOne = -Vector3.Dot(motion, one);
            float intoOther = -Vector3.Dot(motion, other);
            float ofOne = (intoOne - shared * intoOther) / own;
            float ofOther = (intoOther - shared * intoOne) / own;
            left = motion + ofOne * one + ofOther * other;
            back = ofOne + ofOther;
            return ofOne >= 0f && ofOther >= 0f;
        }

        private bool IsLeft(Vector3 motion, float slack)
        {
            for (int index = 0; index < count; index++)
            {
                if (Vector3.Dot(motion, sides[index]) < -slack)
                {
                    return false;
                }
            }

            return true;
        }
    }
}

using System.Numerics;

namespace Overdue.Particles
{
    /// <summary>How the patches of a generator are turned. The numbers are the script's.</summary>
    internal enum Facing
    {
        /// <summary>To the eye, and rolled with it.</summary>
        Eye = 0,

        /// <summary>Flat on the ground.</summary>
        Flat = 1,

        /// <summary>Across the direction of the emitter.</summary>
        Across = 2,

        /// <summary>Upright, and about Z to the eye.</summary>
        Upright = 3,

        /// <summary>Along the direction of the emitter, with the broad side to the eye.</summary>
        AlongToEye = 4,

        /// <summary>Along the direction of the emitter, and the other way level.</summary>
        AlongLevel = 5,
    }

    /// <summary>Finds how such patches stand in the map.</summary>
    internal static class FacingExtensions
    {
        /// <param name="direction">That of the emitter, 1 long.</param>
        /// <returns>False when nothing is to be seen, as the patch has no broad side.</returns>
        public static bool TryStand(this Facing facing, Vector3 direction, in Axes eye, out Sides sides)
        {
            sides = eye.Sides;
            bool isThere = true;
            Vector3 right;
            switch (facing)
            {
                case Facing.Flat:
                    sides = new Sides(Vector3.UnitX, Vector3.UnitY);
                    break;
                case Facing.Across:
                    right = Direction.TryMake(Vector3.Cross(direction, Vector3.UnitZ), out Vector3 level)
                        ? level : Vector3.UnitX;
                    sides = new Sides(right, Vector3.Cross(direction, right));
                    break;
                case Facing.Upright:
                    isThere = Direction.TryMake(new Vector3(eye.Sides.Right.X, eye.Sides.Right.Y, 0f), out right);
                    sides = new Sides(right, Vector3.UnitZ);
                    break;
                case Facing.AlongToEye:
                    isThere = Direction.TryMake(Vector3.Cross(eye.Ahead, direction), out right);
                    sides = new Sides(right, direction);
                    break;
                case Facing.AlongLevel:
                    isThere = Direction.TryMake(Vector3.Cross(Vector3.UnitZ, direction), out right);
                    sides = new Sides(right, direction);
                    break;
            }

            return isThere;
        }
    }
}

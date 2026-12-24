using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>
    /// The lit faces of a map in blocks, each with a box around it, so that a glow need not look at all faces. Faces
    /// that follow each other in the file mostly lie near each other.
    /// </summary>
    internal sealed class LitFaceBlocks
    {
        private const int BLOCK_SIZE = 32;

        private readonly Block[] blocks;

        public LitFaceBlocks(IReadOnlyList<LitFace> faces)
        {
            blocks = new Block[(faces.Count + BLOCK_SIZE - 1) / BLOCK_SIZE];
            for (int number = 0; number < blocks.Length; number++)
            {
                int first = number * BLOCK_SIZE;
                blocks[number] = new Block(faces, first, Math.Min(first + BLOCK_SIZE, faces.Count));
            }
        }

        public int Count => blocks.Length;

        /// <summary>Whether a glow may reach a face of a block. The faces themselves have to be asked then.</summary>
        /// <param name="end">The place of the block's last face among all, and one more.</param>
        public bool MayReach(Glow glow, int number, out int first, out int end)
        {
            Block block = blocks[number];
            first = block.First;
            end = block.End;
            float reach = glow.Reach * block.Stretch;
            Vector3 nearest = Vector3.Clamp(glow.Place, block.Lowest, block.Highest);
            return !(Vector3.DistanceSquared(nearest, glow.Place) > reach * reach);
        }

        // Some faces and the box around all their samples.
        private readonly struct Block
        {
            public Block(IReadOnlyList<LitFace> faces, int first, int end)
            {
                First = first;
                End = end;
                Lowest = new Vector3(float.PositiveInfinity);
                Highest = new Vector3(float.NegativeInfinity);
                Stretch = 1;
                for (int place = first; place < end; place++)
                {
                    LitFace face = faces[place];
                    float unitsAPixel = UnitsAPixel(face);

                    // From the middle of the face to any sample it is no farther than from corner to corner.
                    double width = face.Light.Width * LightGrid.STEP;
                    double height = face.Light.Height * LightGrid.STEP;
                    var size = new Vector3((float)Math.Sqrt(width * width + height * height) * unitsAPixel);
                    Lowest = Vector3.Min(Lowest, face.Face.Middle - size);
                    Highest = Vector3.Max(Highest, face.Face.Middle + size);
                    Stretch = Math.Max(Stretch, unitsAPixel);
                }
            }

            public int First { get; }

            public int End { get; }

            public Vector3 Lowest { get; }

            public Vector3 Highest { get; }

            // How many times farther than its reach a glow can light. Its way is measured in pixels, and these can be
            // larger than the units of the map.
            public float Stretch { get; }

            // The most units that a pixel of the picture takes up on the face, in whichever direction that is. Without
            // end when the picture lies askew, so that all of it is on a line.
            private static float UnitsAPixel(LitFace face)
            {
                (Vector3 across, Vector3 down) = face.Light.Grid.AxesOn(face.Plane.Normal);
                double acrossSize = across.LengthSquared();
                double downSize = down.LengthSquared();
                double difference = acrossSize - downSize;
                double both = 2 * Vector3.Dot(across, down);
                double root = Math.Sqrt(difference * difference + both * both);
                double least = (acrossSize + downSize - root) / 2;
                return least > 0 ? (float)(1 / Math.Sqrt(least)) : float.PositiveInfinity;
            }
        }
    }
}

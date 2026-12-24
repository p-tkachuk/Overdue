using System.Collections.Generic;
using System.Linq;

namespace Overdue.Maps
{
    /// <summary>
    /// Makes the bodies of a map. The file does not say of which solids a body is made, but the leaves under its root
    /// name them.
    /// </summary>
    internal sealed class BodyReader
    {
        private readonly MapFile map;

        // By their numbers in the file; null as long as nobody has asked for them.
        private readonly Solid[] solids;
        private readonly string[] pictures;

        // How many bodies had been begun when a leaf or a solid was last met. So one that was met before under the same
        // body is known.
        private readonly int[] leavesMet;
        private readonly int[] solidsMet;
        private int begun;

        private BodyReader(MapFile map)
        {
            this.map = map;
            solids = new Solid[map.Solids.Length];
            pictures = new string[map.Finishes.Length];
            leavesMet = new int[map.Leaves.Length];
            solidsMet = new int[map.Solids.Length];
        }

        public static IReadOnlyList<Body> Read(MapFile map)
        {
            var reader = new BodyReader(map);
            return map.Bodies.Select(reader.Make).ToArray();
        }

        private Body Make(FileBody body)
        {
            List<int> numbers = SolidsUnder(body.Root);
            numbers.Sort();
            return new Body(body.Lowest, body.Highest, numbers.Select(SolidAt).ToArray());
        }

        // In the order of the leaves.
        private List<int> SolidsUnder(int root)
        {
            begun++;
            var numbers = new List<int>();
            var ahead = new Stack<int>();

            // A map without a tree has a root that is not there.
            if (root < map.Nodes.Length)
            {
                ahead.Push(root);
            }

            while (ahead.Count > 0)
            {
                int next = ahead.Pop();
                if (next >= 0)
                {
                    ahead.Push(map.Nodes[next].Front);
                    ahead.Push(map.Nodes[next].Back);
                }
                else if (IsNew(leavesMet, -1 - next))
                {
                    AddSolids(map.Leaves[-1 - next], numbers);
                }
            }

            return numbers;
        }

        private void AddSolids(in FileLeaf leaf, List<int> numbers)
        {
            for (int index = leaf.FirstSolid; index < leaf.FirstSolid + leaf.SolidCount; index++)
            {
                int number = map.LeafSolids[index];
                if (IsNew(solidsMet, number))
                {
                    numbers.Add(number);
                }
            }
        }

        // Whether something is met for the first time under this body.
        private bool IsNew(int[] met, int number)
        {
            bool isNew = met[number] != begun;
            met[number] = begun;
            return isNew;
        }

        private Solid SolidAt(int number) => solids[number] ??= MakeSolid(map.Solids[number]);

        private Solid MakeSolid(FileSolid solid)
        {
            var sides = new SolidSide[solid.SideCount];
            for (int index = 0; index < sides.Length; index++)
            {
                FileSide side = map.Sides[solid.FirstSide + index];
                FilePlane plane = map.Planes[side.Plane];
                sides[index] = new SolidSide(
                    plane.Normal, plane.Distance, side.Finish < 0 ? null : PictureOf(side.Finish));
            }

            return new Solid((Matter)solid.Contents, sides);
        }

        private string PictureOf(int finish) =>
            pictures[finish] ??= MapPictures.NameOf(map.Finishes[finish].Picture);
    }
}

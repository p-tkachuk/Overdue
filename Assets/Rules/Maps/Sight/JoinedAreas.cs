using System.Collections.Generic;
using System.Linq;

namespace Overdue.Maps
{
    /// <summary>Which areas of a map are joined to that of a place, by the passages that are open.</summary>
    internal sealed class JoinedAreas
    {
        private const int NO_AREA = 0;

        // Before anybody has looked.
        private const int NOWHERE = -1;

        // The ways between two areas, each with the index of its passage.
        private readonly (int One, int Other, int Passage)[] ways;

        // The numbers of the passages, and whether each was open the last time.
        private readonly int[] passages;
        private readonly bool[] wasOpen;

        // For each area another one that it is joined to. From one to the next all of a group end at the same.
        private readonly int[] towards;

        private readonly bool[] isJoined;
        private int from = NOWHERE;

        public JoinedAreas(MapFile map)
        {
            towards = Enumerable.Range(0, map.Areas.Length).ToArray();
            isJoined = new bool[map.Areas.Length];
            var indices = new Dictionary<int, int>();
            var found = new List<(int, int, int)>();
            for (int area = NO_AREA + 1; area < map.Areas.Length; area++)
            {
                FileArea file = map.Areas[area];
                for (int number = file.FirstPortal; number < file.FirstPortal + file.PortalCount; number++)
                {
                    FilePortal portal = map.Portals[number];
                    if (portal.Area == NO_AREA || portal.Area == area)
                    {
                        continue;
                    }

                    if (!indices.TryGetValue(portal.Number, out int passage))
                    {
                        passage = indices.Count;
                        indices.Add(portal.Number, passage);
                    }

                    found.Add((area, portal.Area, passage));
                }
            }

            ways = found.ToArray();
            passages = new int[indices.Count];
            foreach (KeyValuePair<int, int> index in indices)
            {
                passages[index.Value] = index.Key;
            }

            wasOpen = new bool[passages.Length];
        }

        /// <summary>Whether an area is joined to that of the place. In a map without areas everything is.</summary>
        public bool Has(int area) => isJoined.Length == 0 || isJoined[area];

        /// <summary>Goes to a place in an area.</summary>
        /// <param name="open">The numbers of the passages that are open; null when all are.</param>
        /// <returns>Whether other areas are joined to it than to the last one.</returns>
        public bool GoTo(int area, ISet<int> open)
        {
            bool isChanged = SeePassages(open);
            if (isChanged)
            {
                JoinAll();
            }

            if (isJoined.Length == 0 || (!isChanged && area == from))
            {
                return false;
            }

            from = area;
            bool isOther = false;
            int end = EndOf(area);
            for (int other = 0; other < isJoined.Length; other++)
            {
                bool isNow = area == NO_AREA || EndOf(other) == end;
                isOther |= isNow != isJoined[other];
                isJoined[other] = isNow;
            }

            return isOther;
        }

        // Tells whether one was opened or shut.
        private bool SeePassages(ISet<int> open)
        {
            bool isChanged = false;
            for (int passage = 0; passage < passages.Length; passage++)
            {
                bool isOpen = open == null || open.Contains(passages[passage]);
                isChanged |= isOpen != wasOpen[passage];
                wasOpen[passage] = isOpen;
            }

            return isChanged;
        }

        private void JoinAll()
        {
            for (int area = 0; area < towards.Length; area++)
            {
                towards[area] = area;
            }

            foreach ((int one, int other, int passage) in ways)
            {
                if (wasOpen[passage])
                {
                    towards[EndOf(one)] = EndOf(other);
                }
            }
        }

        private int EndOf(int area)
        {
            while (towards[area] != area)
            {
                // Shortens the way for the next time.
                towards[area] = towards[towards[area]];
                area = towards[area];
            }

            return area;
        }
    }
}

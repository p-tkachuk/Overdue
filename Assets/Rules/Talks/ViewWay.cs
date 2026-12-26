using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Talks
{
    /// <summary>
    /// Where the view stands, and the way from there to the place where it is to stand: straight pieces, so that it
    /// glides round corners and not through walls.
    /// </summary>
    internal sealed class ViewWay
    {
        private const int MOST_CORNERS = 14;

        private readonly ViewBox box;

        // The next one first. Behind the last one comes the end.
        private readonly List<Vector3> corners = new List<Vector3>(MOST_CORNERS);
        private Vector3 end;

        public ViewWay(ViewBox box)
        {
            this.box = box;
        }

        /// <summary>Where it stands now.</summary>
        public Vector3 Place { get; private set; }

        /// <summary>Puts it somewhere, with nowhere to go.</summary>
        public void PutAt(Vector3 place)
        {
            Place = place;
            end = place;
            corners.Clear();
        }

        /// <summary>
        /// Gives the way another end, or the same once more, as what is in between may have changed. When there is no
        /// way it stands there at once.
        /// </summary>
        /// <param name="isStoppedByPeople">Whether people and things can be in its way too.</param>
        public void LeadTo(Vector3 place, bool isStoppedByPeople)
        {
            int last = corners.Count - 1;
            if (last >= 0 && box.Gets(place, last > 0 ? corners[last - 1] : Place, isStoppedByPeople))
            {
                corners.RemoveAt(last);
            }
            else if (!box.Gets(place, last >= 0 ? corners[last] : Place, isStoppedByPeople))
            {
                // What was the end can be a corner now.
                if (corners.Count == MOST_CORNERS || !box.Gets(place, end, isStoppedByPeople))
                {
                    PutAt(place);
                    return;
                }

                corners.Add(end);
            }

            end = place;
        }

        /// <summary>
        /// Goes on along the way, round one corner at most: at the second one it stops, and at the end too.
        /// </summary>
        public void Go(float distance)
        {
            bool isRoundCorner = false;
            while (distance > 0f)
            {
                bool isToEnd = corners.Count == 0;
                Vector3 next = isToEnd ? end : corners[0];
                float left = Vector3.Distance(Place, next);
                if (distance < left)
                {
                    Place += (next - Place) * (distance / left);
                    return;
                }

                Place = next;
                if (isToEnd)
                {
                    return;
                }

                corners.RemoveAt(0);
                if (isRoundCorner)
                {
                    return;
                }

                isRoundCorner = true;
                distance -= left;
            }
        }
    }
}

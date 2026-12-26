using System;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>
    /// Finds somebody in a level by a handle, by a name or by what is near. Null is nobody. The world is never found,
    /// and an empty name finds nobody. Each search goes through the whole level, as words can change at any time.
    /// </summary>
    internal sealed class Finder
    {
        private const string PARTY = "PlayerChar";
        private const double FARTHEST = 4096.0;

        private readonly Level level;

        public Finder(Level level) => this.level = level;

        /// <param name="handle">The number, as a dialog keeps it.</param>
        public Entity ByHandle(double handle)
        {
            int number = WholeNumber.Of(handle);
            return number > Others.WORLD ? level.Find(number) : null;
        }

        /// <summary>By the short name of a member of the party, by the targetname or by the sequence.</summary>
        public Entity ByName(string name) => Member(name) ?? ByTargetname(name) ?? BySequence(name);

        /// <summary>The same, and by the class at last.</summary>
        public Entity ByNameOrClass(string name) => ByName(name) ?? ByClass(name);

        public Entity ByClass(string name) => First(EntityWords.CLASS, name);

        public Entity ByTargetname(string name) => First(EntityWords.TARGET, name);

        /// <summary>By the sequence, or by the place in the party.</summary>
        public Entity BySequence(string name) =>
            name.StartsWith(PARTY, StringComparison.OrdinalIgnoreCase)
                ? InParty(name.Substring(PARTY.Length))
                : First(EntityWords.SEQUENCE, name);

        /// <summary>Of all with this targetname the one nearest to a place, over the ground.</summary>
        public Entity NearestOfTargetname(string name, Vector3 place) =>
            NearestOverGround(EntityWords.TARGET, name, place, double.PositiveInfinity);

        /// <summary>Of a class, in any case, the one nearest to a place, over the ground.</summary>
        /// <param name="radius">Only those nearer than this count.</param>
        public Entity NearestOfClass(string name, Vector3 place, double radius) =>
            NearestOverGround(EntityWords.CLASS, name, place, radius);

        /// <summary>Of a class, as it is written, the one nearest to a point in space.</summary>
        public Entity NearestToPoint(string name, Vector3 point)
        {
            var nearest = new Nearest(name.Length > 0 ? FARTHEST : 0.0);
            foreach (Entity who in new Others(level))
            {
                if (who.Says(EntityWords.CLASS, name, StringComparison.Ordinal))
                {
                    nearest.Offer(who, Distance.SquaredInSpace(point, Middle(who)));
                }
            }

            return nearest.Who;
        }

        private Entity Member(string name)
        {
            if (name.Length == 0)
            {
                return null;
            }

            string ofMember = EntityWords.MEMBER + name;
            foreach (Entity who in new Others(level))
            {
                if (who.Kind?.Nature == Nature.Member && who.Says(EntityWords.CLASS, ofMember))
                {
                    return who;
                }
            }

            return null;
        }

        private Entity InParty(string place) => place switch
        {
            "0" => level.Leader,
            "1" => level.Companions[0],
            "2" => level.Companions[1],
            _ => null,
        };

        private Entity NearestOverGround(string key, string name, Vector3 place, double radius)
        {
            var nearest = new Nearest(name.Length > 0 ? radius : 0.0);
            foreach (Entity who in new Others(level))
            {
                if (who.Says(key, name))
                {
                    nearest.Offer(who, Distance.SquaredOverGround(place, who.Place));
                }
            }

            return nearest.Who;
        }

        private Entity First(string key, string value)
        {
            if (value.Length == 0)
            {
                return null;
            }

            foreach (Entity who in new Others(level))
            {
                if (who.Says(key, value))
                {
                    return who;
                }
            }

            return null;
        }

        // What has a shape in the map is as near as its middle, wherever its place is.
        private static Vector3 Middle(Entity who) =>
            who.Stops == Stops.Zone || who.Stops == Stops.Body
                ? who.Place + (who.Lowest + who.Highest) / 2f : who.Place;
    }
}

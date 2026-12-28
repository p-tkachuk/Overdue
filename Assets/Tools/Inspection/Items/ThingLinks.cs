using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Tools.Inspection
{
    /// <summary>
    /// Which things name which, by their "targetname" and the keys that point at one, in any case.
    /// </summary>
    internal sealed class ThingLinks
    {
        public const string PATH_TARGET = "pathtarget";
        public const string KILL_TARGET = "killtarget";
        public const string TEAM = "team";

        // How many classes a list names before it says "and others".
        private const int LISTED = 4;

        /// <summary>The keys whose value is the name of something else in the same map.</summary>
        private static readonly string[] POINTING = { MapWords.TARGET, PATH_TARGET, KILL_TARGET };

        private readonly ILookup<string, string> named;
        private readonly ILookup<string, string> pointing;
        private readonly ILookup<string, string> teams;

        /// <param name="things">What is written about each.</param>
        public ThingLinks(IReadOnlyCollection<IReadOnlyDictionary<string, string>> things)
        {
            named = ClassesBy(things, thing => new[] { thing.Text(MapWords.NAME) });
            pointing = ClassesBy(things, NamesIn);
            teams = ClassesBy(things, thing => new[] { thing.Text(TEAM) });
        }

        /// <summary>The classes of what has this name, such as "func_door x2, light"; or empty.</summary>
        public string Named(string name) => List(named[name]);

        /// <summary>The classes of what points at this name; or empty.</summary>
        public string PointingAt(string name) => List(pointing[name]);

        public int SizeOfTeam(string team) => teams[team].Count();

        // One that points at a name with two keys is told once. An exit names a start of the map that it leads to.
        private static IEnumerable<string> NamesIn(IReadOnlyDictionary<string, string> thing) => POINTING
            .Where(key => key != MapWords.TARGET || thing.ClassName() != ItemGroups.EXIT)
            .Select(key => thing.Text(key)).Distinct(StringComparer.OrdinalIgnoreCase);

        private static ILookup<string, string> ClassesBy(
            IEnumerable<IReadOnlyDictionary<string, string>> things,
            Func<IReadOnlyDictionary<string, string>, IEnumerable<string>> names) =>
            things.SelectMany(thing => names(thing).Select(name => (Name: name, Class: thing.ClassName())))
                .Where(pair => pair.Name.Length > 0)
                .ToLookup(pair => pair.Name, pair => pair.Class, StringComparer.OrdinalIgnoreCase);

        private static string List(IEnumerable<string> classes)
        {
            List<string> counted = classes.GroupBy(name => name)
                .Select(group => group.Count() == 1 ? group.Key : $"{group.Key} x{group.Count()}").ToList();
            return string.Join(", ", counted.Take(LISTED)) + (counted.Count > LISTED ? " and others" : string.Empty);
        }
    }
}

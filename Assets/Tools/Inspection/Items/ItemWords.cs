using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tools.Inspection
{
    /// <summary>What the inspector says about the things of one level: their titles, and the lines below them.</summary>
    internal sealed class ItemWords
    {
        private const string NOTHING = "none";
        private const int BEGINS_OPEN = 1;
        private const int BEGINS_OUT = 1;

        private static readonly IReadOnlyList<string> BOX_OF_PASSAGE =
            new[] { "minsx", "minsy", "minsz", "maxsx", "maxsy", "maxsz" };

        private readonly Level level;

        // The entries that the level gives to doors for which the map writes none.
        private readonly HashSet<string> plain;

        public ItemWords(Level level)
        {
            this.level = level;
            var ofMap = new HashSet<object>(level.Map.Things);
            plain = new HashSet<string>(level.Entities
                .Where(entity => entity.Kind == null && !ofMap.Contains(entity.Words)
                    && ItemGroups.IsDoor(entity.Words.ClassName()) && !entity.Words.Has(MapWords.NAME)
                    && entity.Words.Has(MapWords.SEQUENCE)
                    && !level.Map.Things.Any(thing => IsWrittenSo(thing, entity.Words)))
                .Select(entity => entity.Words.Text(MapWords.SEQUENCE)));
        }

        /// <summary>See <see cref="ItemGroups.UseOf"/>.</summary>
        public string UseOf(IReadOnlyDictionary<string, string> words) => ItemGroups.UseOf(words, plain.Contains);

        public string TitleOfModel(Entity entity, SceneCategory group, bool isThere)
        {
            string message = entity.Words.Text(MapWords.MESSAGE).Trim();
            string title = group is SceneCategory.PickupItem or SceneCategory.Chest && message.Length > 0 ? message
                : ItemGroups.IsSaveSpot(entity.Kind) ? $"Save spot ({entity.Kind.Name})"
                : Named(entity.Words.Text(MapWords.CLASS), entity.Words);
            return isThere ? title : title + " (not there)";
        }

        public IReadOnlyList<string> OfModel(Entity entity, SceneCategory group, bool isThere, string why)
        {
            var details = new ItemDetails(entity.Words, Links());
            if (!isThere)
            {
                details.Add($"Not there now. When it is, it belongs to: {CategoryNames.Of(group)}");
            }

            if (entity == level.Leader)
            {
                details.Add("Leads the party");
            }

            string about = entity.Kind.Description.Trim();
            details.Add($"In the game's table: {entity.Kind.Nature}"
                + (about.Length > 0 && !about.Equals(NOTHING, StringComparison.OrdinalIgnoreCase)
                    ? $", \"{ItemDetails.Clean(about)}\"" : string.Empty));
            details.Add($"Model: {ItemDetails.Clean(entity.Look.Model ?? NOTHING)}");
            if (entity.Animation.Own != null)
            {
                details.Add($"Animation of its own: {entity.Animation.Own}");
            }

            details.Hide("default_anim");
            return Finish(details, entity, isThere, why);
        }

        public string TitleOfBody(IReadOnlyDictionary<string, string> words, SceneCategory group, bool isThere)
        {
            string name = words.Text(MapWords.CLASS);
            string command = words.Text(MapWords.COMMAND).Trim();
            string title = words.ClassName() switch
            {
                ItemGroups.EXIT => TitleOfExit(words),
                ItemGroups.PARTICLES => Named("Sparks in a body", words),
                ItemGroups.FOG => Named("Fog", words),
                { } own when ItemGroups.IsZone(own) => command.Length > 0 ? $"{name}: {command}" : Named(name, words),
                _ when group == SceneCategory.TriggerZone => Named($"Hidden spot ({name})", words),
                _ when group is SceneCategory.InvisibleWall or SceneCategory.Marker => Named($"Unseen {name}", words),
                _ => Named(name, words),
            };
            return ItemDetails.Clean(isThere ? title : title + " (not there)");
        }

        /// <param name="entity">Null for one that is not there.</param>
        public IReadOnlyList<string> OfBody(
            IReadOnlyDictionary<string, string> words, SceneCategory group, Entity entity, string why)
        {
            // A dialog may have changed them.
            words = entity?.Words ?? words;
            string name = words.ClassName();
            var details = new ItemDetails(words, Links());
            if (entity == null)
            {
                details.Add("Not there now, and not drawn");
            }

            if (name == ItemGroups.EXIT)
            {
                AddExit(details);
            }
            else if (AboutBody(name) is string about)
            {
                details.Add(about);
            }
            else if (group is SceneCategory.TriggerZone or SceneCategory.InvisibleWall)
            {
                details.Add("Nothing of it is drawn");
            }

            if (ItemGroups.IsDoor(name) && words.HasFlag(BEGINS_OPEN))
            {
                details.Add("Begins open");
            }

            return Finish(details, entity, entity != null, why);
        }

        public string TitleOfPlace(IReadOnlyDictionary<string, string> words, SceneCategory group)
        {
            string name = words.Text(MapWords.CLASS);
            string brightness = words.Text("light").Trim();
            return ItemDetails.Clean(words.ClassName() switch
            {
                ItemGroups.LIGHT => brightness.Length > 0 ? $"Light {brightness}" : "Light",
                ItemGroups.SPEAKER => $"Sound {FileName(words.Text("noise"))}".Trim(),
                ItemGroups.EXIT => TitleOfExit(words),
                ItemGroups.PASSAGE => Named("Passage", words),
                ItemGroups.LIFT_ZONE => "Zone of a lift",
                "info_player_start" => Named("Start of the player", words),
                "info_party_start" => Named("Start of the party", words),
                "path_corner" => Named("Path point", words),
                "spew" => Named("Sparks", words),
                _ => Named(name, words),
            });
        }

        /// <param name="entity">Null for one that is not there.</param>
        public IReadOnlyList<string> OfPlace(
            IReadOnlyDictionary<string, string> words, SceneCategory group, Entity entity, string why)
        {
            words = entity?.Words ?? words;
            string name = words.ClassName();
            var details = new ItemDetails(words, Links());
            switch (name)
            {
                case ItemGroups.LIGHT:
                    AddLight(details, entity);
                    break;
                case ItemGroups.SPEAKER:
                    details.Add($"File (noise): {ItemDetails.Clean(details.Take("noise"))}");
                    break;
                case ItemGroups.EXIT:
                    AddExit(details);
                    break;
                case ItemGroups.PASSAGE:
                    details.Add("What lies behind it is drawn only while its door is open");
                    details.Hide(BOX_OF_PASSAGE.ToArray());
                    break;
                case ItemGroups.LIFT_ZONE:
                    details.Add("Not written in the map: who steps in calls the lift");
                    break;
                default:
                    if (entity == null)
                    {
                        details.Add("The level leaves it out");
                    }

                    break;
            }

            return Finish(details, entity, entity != null, why);
        }

        private static string AboutBody(string name) => name switch
        {
            ItemGroups.TURNING_DOOR => "A door that swings round",
            ItemGroups.BUTTON => "A button",
            ItemGroups.TRAIN => "Goes from path point to path point",
            ItemGroups.ROTATING => "Turns round and round",
            ItemGroups.LIFT => "A lift",
            ItemGroups.FOG => "Fog in a body. Its group's switch does not hide it",
            ItemGroups.PARTICLES => "Its faces are not drawn: sparks come out of it",
            "trigger_multiple" => "A zone that acts each time it is touched",
            "trigger_once" => "A zone that acts once",
            "trigger_push" => "A zone that pushes who is in it",
            "trigger_console" => "A zone that runs a line of the console",
            _ => null,
        };

        // What all have in common comes last.
        private IReadOnlyList<string> Finish(ItemDetails details, Entity entity, bool isThere, string why)
        {
            details.AddLinks();
            details.AddUse(plain.Contains);
            details.AddMessage();
            details.AddCondition();
            if (entity != null && isThere)
            {
                details.Add(StateOf(entity));
            }

            List<string> lines = details.Finish();
            if (why != null)
            {
                lines.Add($"Probably interactive: {why}");
            }

            return lines;
        }

        private static string StateOf(Entity entity)
        {
            Vector3 at = entity.Place;
            string state = FormattableString.Invariant($"Entity {entity.Number} at {at.X:0} {at.Y:0} {at.Z:0}");
            if (entity.Angles != Vector3.Zero)
            {
                state += FormattableString.Invariant($", turned {entity.Angles.Y:0}");
            }

            state += entity.Stops switch
            {
                Stops.Nothing => ", stops nobody",
                Stops.Zone => ", a zone",
                _ => ", stops others",
            };
            return entity.Look.IsHidden && entity.Stops != Stops.Zone ? state + ", hidden now" : state;
        }

        private static void AddExit(ItemDetails details)
        {
            string map = details.Take(MapWords.EXIT_MAP);
            string start = details.Take(MapWords.TARGET);
            details.Add(map.Length == 0 ? "An exit that names no map" : $"Leads to the map {ItemDetails.Clean(map)}");
            if (map.Length > 0)
            {
                details.Add(start.Length > 0
                    ? $"Arrives at the start named {ItemDetails.Clean(start)}" : "Names no start: arrives at the first");
            }
        }

        private static void AddLight(ItemDetails details, Entity entity)
        {
            details.Add(entity == null
                ? "Only the light of the map was made with it" : "The light of the map was made with it");
            string brightness = details.Take("light");
            string color = details.Take("_color");
            int lamp = int.TryParse(
                details.Take("style"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int style) ? style : 0;
            if (brightness.Length > 0)
            {
                details.Add($"Brightness (light): {ItemDetails.Clean(brightness)}");
            }

            if (color.Length > 0)
            {
                details.Add($"Colour (red, green, blue): {ItemDetails.Clean(color)}");
            }

            if (lamp >= Lights.FIRST_SWITCHED)
            {
                details.Add($"Belongs to lamp {lamp}, which can be switched"
                    + (entity != null && entity.Words.HasFlag(BEGINS_OUT) ? ", and begins out" : string.Empty));
            }
            else if (lamp > 0)
            {
                details.Add($"Belongs to lamp {lamp}, which flickers by itself");
            }
        }

        // As things are now, also for who has come in since.
        private ThingLinks Links() => new ThingLinks(level.Entities.Skip(1).Select(entity => entity.Words)
            .Concat(AbsentThings.Of(level)).Where(words => words != null).ToArray());

        private static string TitleOfExit(IReadOnlyDictionary<string, string> words) => words.Has(MapWords.EXIT_MAP)
            ? $"Exit to {words.Text(MapWords.EXIT_MAP).Trim()}" : "Exit to nowhere";

        private static string FileName(string path)
        {
            string file = path.Trim().Split('/', '\\').Last();
            int dot = file.LastIndexOf('.');
            return dot > 0 ? file.Substring(0, dot) : file;
        }

        // The name in quotes after the words, when it has one.
        private static string Named(string words, IReadOnlyDictionary<string, string> thing) =>
            thing.Has(MapWords.NAME) ? $"{words} \"{thing.Text(MapWords.NAME)}\"" : words;

        // Whether the map has this door with this entry.
        private static bool IsWrittenSo(
            IReadOnlyDictionary<string, string> thing, IReadOnlyDictionary<string, string> door) =>
            thing.Text(MapWords.MODEL) == door.Text(MapWords.MODEL) && thing.Has(MapWords.SEQUENCE);
    }
}

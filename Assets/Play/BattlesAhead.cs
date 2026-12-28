using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Overdue.Battles;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Sounds;
using Overdue.Stories;

namespace Overdue.Play
{
    /// <summary>
    /// Knows what the battles of a level will ask for: those who fight, what the party has on and in hand then, their
    /// sounds, the music, and what is painted over it.
    /// </summary>
    internal sealed class BattlesAhead
    {
        // Words of the layouts, of the game's records, and of what is gone from a map.
        private const string GROUP = "battlegroupname", CLASS = "classname", MUSIC = "music";

        private const string BATTLES = "battle/";

        // How dialogs name the file of a battle: from their own folder.
        private const string FROM_DIALOGS = "../";
        private const string ARMOUR = "_com";
        private const string SOUNDS = "sound/", WAVE = ".wav";

        // What every battle has. A name that is not right only means that it is not read ahead.
        private const string USUAL_TRACK = "music/mp3/bricks/bricks_combat_2_0.mp3";
        private const string PAGES_TRACK = "Music/MP3/battlebooty/Battle_Booty.mp3";
        private const string FONT_FOLDER = "graphics/fonts/", FONT_ENDING = ".pcx";
        private static readonly IReadOnlyList<string> FONTS =
            new[] { "_message", "prochars2", "_anox10", "standardbg2", "_battle", "shopbig" };

        private const string INTERFACE = "graphics/interface/battle/", PLAQUE_OF_MEMBER = "_plaque.tga";
        private static readonly IReadOnlyList<string> PICTURES = new[]
        {
            "graphics/mouse_cursor", INTERFACE + "battle_plaque.tga", "graphics/interface/windows/battle_border2.tga",
        };

        // The dialogs can name another track than the usual one. Then this has the ending of a track in it.
        private const string TRACK_OF_DIALOGS = "BattleMusicOverride$", TRACK_ENDING = ".mp3";

        private readonly Parts parts;
        private readonly IBattleFiles files;
        private readonly ISounds sounds;
        private readonly DialogTurn dialogs;
        private readonly ModelsAhead models;
        private readonly ScenesAhead scenes;

        /// <param name="scenes">For those with which a battle begins and that come up in it.</param>
        public BattlesAhead(
            Parts parts, IBattleFiles files, ISounds sounds, DialogTurn dialogs, ModelsAhead models, ScenesAhead scenes)
        {
            this.parts = parts;
            this.files = files;
            this.sounds = sounds;
            this.dialogs = dialogs;
            this.models = models;
            this.scenes = scenes;
        }

        /// <summary>
        /// Looks at what changes while the level runs, and gives who finds the steps for <see cref="ReadingOn"/>, which
        /// may be asked from any thread.
        /// </summary>
        public Func<IEnumerable<Action>> Finder(Level level, Story story)
        {
            string mapName = level.Map.Name;
            uint map = Gone.NumberOf(mapName);
            var fought = new HashSet<string>(
                story.Gone.All.Where(one => one.Map == map && one.Key == GROUP).Select(one => one.Value),
                StringComparer.OrdinalIgnoreCase);
            var party = story.Party.Members
                .Select(one => (Class: ModelsAhead.ClassOf(one), Worn: one.Worn.Select(thing => thing.Name).ToArray()))
                .ToArray();
            return () => Find(mapName, fought, party);
        }

        private IEnumerable<Action> Find(
            string mapName, HashSet<string> fought, IReadOnlyList<(string Class, string[] Worn)> party)
        {
            int[] numbers = Numbers(mapName).Where(number => !fought.Contains(NameOf(mapName, number))).ToArray();
            BattleLayout[] layouts = numbers
                .Select(number => files.Layout(mapName, number)).Where(layout => layout != null).ToArray();
            if (layouts.Length == 0)
            {
                return Array.Empty<Action>();
            }

            // All who can come, as chance only chooses among them when the battle begins.
            string[] others = layouts.SelectMany(layout => layout.Blocks)
                .Where(block => block.Kind == BlockKind.Fighter).SelectMany(block => block.Records)
                .Select(name => parts.Party.Records.Find(name)?.Text(CLASS)).Where(name => !string.IsNullOrEmpty(name))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            string[] armoured = party.Select(one => one.Class + ARMOUR).ToArray();
            IEnumerable<string> tracks = layouts.Select(layout => layout.Arena.Word(MUSIC))
                .Distinct(StringComparer.OrdinalIgnoreCase);

            // What takes longest comes first, and what is only heard later last.
            return armoured.Concat(party.Select(one => WeaponOf(one.Worn))).Concat(others)
                .Where(name => name != null).Select(models.ModelOf).Where(ModelsAhead.IsOfFile).Distinct()
                .SelectMany(models.Steps)
                .Concat(scenes.Find(numbers.Select(number => NameOf(mapName, number))
                    .Select(name => $"{FROM_DIALOGS}{BATTLES}{mapName}/{name}/{name}").ToArray()))
                .Concat(PICTURES.Concat(party.Select(one => INTERFACE + one.Class + PLAQUE_OF_MEMBER)).Select(Picture))
                .Concat(FONTS.SelectMany(Font))
                .Concat(tracks.Select(track => Sound(() => track.Length > 0 ? track : TrackOfDialogs())))
                .Concat(armoured.Concat(others).SelectMany(SoundsOf).Append(PAGES_TRACK).Select(name => Sound(() => name)));
        }

        private Action Picture(string name) => () => parts.Pictures.Ahead(name);

        // Its letters are measured when it is first asked for, which takes some time too.
        private IEnumerable<Action> Font(string name) =>
            new[] { Picture(FONT_FOLDER + name + FONT_ENDING), () => dialogs.Painter.Font(name) };

        private Action Sound(Func<string> name) => () => sounds.Ahead(name());

        // The numbers of the battles that a map has.
        private IEnumerable<int> Numbers(string mapName)
        {
            foreach (string folder in parts.Files.Folders(BATTLES + mapName))
            {
                string name = folder.Substring(folder.LastIndexOf('/') + 1);
                if (name.StartsWith(mapName, StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(
                        name.Substring(mapName.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int number))
                {
                    yield return number;
                }
            }
        }

        private static string NameOf(string mapName, int number) =>
            mapName + number.ToString(CultureInfo.InvariantCulture);

        // The class of the weapon among what somebody has on; null for none.
        private string WeaponOf(IEnumerable<string> worn) => worn
            .Select(name => parts.Party.Records.Find(name))
            .FirstOrDefault(one => one != null && parts.Party.Things.SlotOf(one) == Slot.Weapon)?.Text(CLASS);

        private string TrackOfDialogs()
        {
            string track = dialogs.Running?.Text(TRACK_OF_DIALOGS) ?? string.Empty;
            return track.IndexOf(TRACK_ENDING, StringComparison.OrdinalIgnoreCase) >= 0 ? track : USUAL_TRACK;
        }

        // As they are asked for: by the way from the folder of the sounds.
        private IEnumerable<string> SoundsOf(string className) =>
            parts.Files.List(SOUNDS + BATTLES + className, WAVE).Select(path => path.Substring(SOUNDS.Length));
    }
}

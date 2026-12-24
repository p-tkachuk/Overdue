using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Basics;
using Overdue.Files;

namespace Overdue.Tests
{
    /// <summary>
    /// Files with made-up records, and a table of attributes. The characters have the game's names, as their rows in
    /// the table go by them. Everything else is made up.
    /// </summary>
    internal sealed class MadeUpData : IGameFiles, IGameTexts
    {
        public const string TABLE = "AttributeLevels";

        /// <summary>Characters, gear and things that most tests go by.</summary>
        public const string RECORDS = @"
#npc Boots
{
	classname string ""char_boots""
	picklock float 1.0
}
#npc Rho
{
	classname string ""char_rho""
	analyze float 2.0
	tractor float 3.0
}
#npc Paco
{
	classname string ""char_paco""
}
#npc Grumpos
{
	classname string ""char_grumpos""
}
#npc Doorman
{
	desc string ""Nobody to take along.""
}

#object Copper Kettle
{
	type string ""weapon""
	usable_by string ""rho""
	damage string ""tohit=90;hp=100.0""
}
#object Iron Kettle
{
	type string ""weapon""
	usable_by string ""Rho""
	damage string ""tohit=90;hp=300.0""
}
#object Spoon
{
	type string ""weapon""
	usable_by string ""boots""
	damage string ""tohit=95;hp=900.0""
}
#object Small Cell
{
	type string ""shield""
	effect string ""add_max_nrg=100;add_max_shields=20""
	current_nrg int 100
	max_nrg int 30
}
#object Big Cell
{
	type string ""shield""
	effect string ""add_max_nrg=400""
	current_nrg int 400
	max_nrg int 80
}
#mystech Humming Box
{
	type string ""mystech""
	host_name string ""Box That Hums""
}
#object Block Ring
{
	type string ""aux""
	effect string ""add_block=17""
}
#object Block Band
{
	type string ""aux""
	effect string ""add_block=20""
}
#object Speed Ring
{
	type string ""aux""
	effect string ""add_beatspeed=34""
}
#object Ointment
{
	type string ""item""
	use_target string ""party""
	effect string ""add_hp=100""
}
#object Tin Key
{
	type string ""special""
}

#object Whistle
{
	type string ""battleskill""
	owner string ""rho""
	bouge_cost int 30
}
#object Loud Whistle
{
	type string ""battleskill""
	owner string ""rho""
	bouge_cost int 70
}
";

        // Might, agility and wisdom for level 1 and for level 40, for each of the eight rows.
        private static readonly int[] ATTRIBUTES =
        {
            11, 50, 12, 51, 13, 52, // Boots: one more with each level
            21, 60, 22, 61, 23, 62,
            31, 70, 32, 71, 33, 72,
            40, 118, 20, 59, 10, 30, // Rho: two, one, and a little more than a half with each level
            51, 90, 52, 91, 53, 92,
            61, 100, 62, 101, 63, 102,
            71, 110, 72, 111, 73, 112,
            5, 200, 6, 201, 7, 202,
        };

        private const string FOLDER = "objects";

        private readonly SortedDictionary<string, byte[]> files =
            new SortedDictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

        /// <param name="records">What the only file has.</param>
        public MadeUpData(string records = RECORDS) => Put(FOLDER + "/things.gdb", records);

        /// <summary>How often a file was read.</summary>
        public int Reads { get; private set; }

        public byte[] AttributeTable { get; set; } = ATTRIBUTES.SelectMany(BitConverter.GetBytes).ToArray();

        /// <summary>A path that is listed and cannot be read.</summary>
        public string Unreadable { get; set; }

        public IReadOnlyList<string> Differing => Array.Empty<string>();

        public string Folder => throw new NotSupportedException();

        public void Put(string path, string text) => files[path] = GameText.ENCODING.GetBytes(text);

        public bool TryRead(string path, out byte[] file)
        {
            Reads++;
            file = null;
            return path != Unreadable && files.TryGetValue(path, out file);
        }

        public bool TryFind(string path, out string place) => throw new NotSupportedException();

        public IReadOnlyList<string> List(string folder, string ending) => files.Keys
            .Where(path => FolderOf(path).Equals(folder, StringComparison.OrdinalIgnoreCase)
                && path.EndsWith(ending, StringComparison.OrdinalIgnoreCase))
            .ToList();

        public IReadOnlyList<string> Folders(string folder) => files.Keys
            .Where(path => path.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase))
            .Select(path => path.Substring(folder.Length + 1).Split('/'))
            .Where(parts => parts.Length > 1)
            .Select(parts => folder + "/" + parts[0])
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        public string Text(string name, params object[] values) => "#" + name;

        public bool HasText(string name) => false;

        public byte[] Table(string name) => name == TABLE ? AttributeTable : Array.Empty<byte>();

        private static string FolderOf(string path) => path.Substring(0, Math.Max(0, path.LastIndexOf('/')));
    }
}

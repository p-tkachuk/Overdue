namespace Overdue.Menus
{
    /// <summary>A small game that the player has found. It never changes.</summary>
    internal sealed class ModGame
    {
        /// <param name="description">Empty for none.</param>
        /// <param name="picture">Empty for none.</param>
        public ModGame(string name, string file, string entry, string description, string picture)
        {
            Name = name;
            File = file;
            Entry = entry;
            Description = description;
            Picture = picture;
        }

        /// <summary>What the player sees. No two games have the same, whatever its case.</summary>
        public string Name { get; }

        /// <summary>The file of the dialogs that has it.</summary>
        public string File { get; }

        /// <summary>The entry in that file with which it begins.</summary>
        public string Entry { get; }

        public string Description { get; }

        /// <summary>The path of its picture.</summary>
        public string Picture { get; }

        /// <summary>Whether it can be played at all.</summary>
        public bool IsWhole => File.Length > 0 && Entry.Length > 0;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Flow;
using Overdue.Pictures;
using Overdue.Settings;

namespace Overdue.Menus
{
    /// <summary>The saved games as they were when they were asked for last, and which slots they are in.</summary>
    internal sealed class KeptGames
    {
        /// <summary>How many slots the player can save into. The first one has the number 1.</summary>
        public const int SLOTS = 9;

        private readonly ISavedGames source;
        private readonly ISettings settings;
        private readonly KeptGame[] slots = new KeptGame[SLOTS];
        private string user;

        public KeptGames(ISavedGames source, ISettings settings)
        {
            this.source = source;
            this.settings = settings;
        }

        /// <summary>In the order in which they are listed.</summary>
        public IReadOnlyList<KeptGame> All { get; private set; } = Array.Empty<KeptGame>();

        /// <summary>By their slots, from the first; null for an empty one.</summary>
        public IReadOnlyList<KeptGame> InSlots => slots;

        /// <summary>Whether they are those of another user than the one who plays now.</summary>
        public bool AreAnothers => settings.User != user;

        /// <summary>Asks for them anew.</summary>
        public void Read()
        {
            user = settings.User;
            All = source.All().Select(game => new KeptGame(game, source)).ToArray();
            for (int slot = 0; slot < slots.Length; slot++)
            {
                slots[slot] = All.FirstOrDefault(game => game.Saved.Slot == slot + 1);
            }
        }
    }

    /// <summary>A saved game with what its comment says.</summary>
    internal sealed class KeptGame
    {
        private readonly ISavedGames source;
        private Picture picture;
        private bool hasAsked;

        public KeptGame(SavedGame saved, ISavedGames source)
        {
            this.source = source;
            Saved = saved;
            Name = saved.Slot == null ? GamesText.Pieces(saved.Comment)[0] : GamesText.NameIn(saved.Comment);
            Lines = GamesText.Lines(saved.Comment);
        }

        public SavedGame Saved { get; }

        public string Name { get; }

        public IReadOnlyList<string> Lines { get; }

        /// <summary>The picture that belongs to it, which is read at the first time; null for none.</summary>
        public Picture ReadPicture()
        {
            if (!hasAsked)
            {
                hasAsked = true;
                picture = source.PictureOf(Saved);
            }

            return picture;
        }
    }
}

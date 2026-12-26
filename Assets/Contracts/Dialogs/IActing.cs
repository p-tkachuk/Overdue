namespace Overdue.Dialogs
{
    /// <summary>
    /// What people and the view do while a window is open. Kept by the part Talks, one for the program, and until that
    /// is there by one that does nothing; asked by the part Dialogs, in the middle of an entry.
    /// </summary>
    public interface IActing
    {
        /// <summary>
        /// A window opens in which somebody talks. Asked again when it opens while it is open. A window that its own first
        /// entry has closed asks for <see cref="End"/> before this, and not once more after it.
        /// </summary>
        void Begin(int window, WindowTalk talk);

        /// <summary>The window closes. Its last entry has not run yet.</summary>
        void End(int window, WindowTalk talk);

        /// <summary>A window opens that wants a view of its own. Asked after <see cref="Begin"/>.</summary>
        /// <param name="talk">Null when nobody talks in it.</param>
        void Look(int window, WindowTalk talk, WindowView view);

        /// <summary>A window closes that wanted one. Asked after <see cref="End"/>.</summary>
        void LookBack(int window, WindowView view);
    }

    /// <summary>
    /// Who talks in a window. The names are of entities, "playerchar0" to "playerchar2" for the
    /// party, or "_click_" for the one that the player has chosen; empty for nobody.
    /// </summary>
    public sealed class WindowTalk
    {
        public string Speaker { get; set; } = string.Empty;

        /// <summary>The name of the animation in which he talks; empty for none.</summary>
        public string SpeakerAnimation { get; set; } = string.Empty;

        /// <summary>Whom he talks to.</summary>
        public string Listener { get; set; } = string.Empty;

        public string ListenerAnimation { get; set; } = string.Empty;

        /// <summary>Whether he looks round to whom he talks to.</summary>
        public bool SpeakerTurns { get; set; }

        public bool ListenerTurns { get; set; }
    }

    /// <summary>
    /// The view that a window wants, with nothing added. What the file leaves out is an empty name, or null for a
    /// number, and is taken from the view that <see cref="Kind"/> names.
    /// </summary>
    public sealed class WindowView
    {
        /// <summary>The name of a view that is described in a file of the game.</summary>
        public string Kind { get; set; } = string.Empty;

        /// <summary>From whom it is seen, or three numbers for a place.</summary>
        public string From { get; set; } = string.Empty;

        /// <summary>Who or what is looked at, likewise.</summary>
        public string To { get; set; } = string.Empty;

        /// <summary>Degrees round the one it is seen from.</summary>
        public int? Yaw { get; set; }

        /// <summary>Degrees; below 0 it is seen from above.</summary>
        public int? Pitch { get; set; }

        /// <summary>The angle of view in degrees.</summary>
        public int? Angle { get; set; }

        /// <summary>How far from the one it is seen from.</summary>
        public int? Distance { get; set; }

        /// <summary>How near to that one it may be. The game keeps it, and nothing goes by it.</summary>
        public int? Nearest { get; set; }

        /// <summary>How far ahead of the leader it looks when it looks at nobody.</summary>
        public int? Ahead { get; set; }

        /// <summary>Its highest speed: how many units it goes in 20 frames, however long they are.</summary>
        public int? Speed { get; set; }

        /// <summary>Units from the one that is looked at up to where it looks.</summary>
        public int? Lift { get; set; }

        /// <summary>How closely it follows: the more, the less it stays behind.</summary>
        public int? Lag { get; set; }

        /// <summary>
        /// 0 if people and things keep it from a place where they stand in between. With anything else, and when it is
        /// left out, only what is solid of the map does, and what moves of it, such as a door.
        /// </summary>
        public int? KeepsClear { get; set; }

        /// <summary>1 if the walking view is there again at once when the window closes.</summary>
        public int? Restores { get; set; }

        /// <summary>Whether it does not glide to its place: with any number it does not.</summary>
        public int? IsAtOnce { get; set; }
    }
}

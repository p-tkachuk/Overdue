namespace Overdue.Dialogs
{
    /// <summary>
    /// What a command of a switch does, by the numbers of the files. Those that are missing here are stepped over, up
    /// to the last one.
    /// </summary>
    internal enum CommandKind
    {
        If = 1,
        Set = 2,
        SetText = 3,

        /// <summary>Runs another entry instead of what is left of this one.</summary>
        Goto = 4,

        /// <summary>Runs another entry and comes back.</summary>
        Gosub = 5,

        Console = 6,
        Target = 8,
        PathTarget = 9,
        Line = 10,
        While = 11,
        PlayScene = 15,
        CloseWindow = 19,
        ReadFile = 20,

        /// <summary>Nothing comes of it, and no file may have a higher one.</summary>
        Last = 21,
    }
}

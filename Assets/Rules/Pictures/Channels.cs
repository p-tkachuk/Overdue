namespace Overdue.Pictures
{
    /// <summary>
    /// What a pixel consists of in a file. For all but a palette the value is how many bytes it has, and the one that a
    /// moving picture's file has for it.
    /// </summary>
    internal enum Channels
    {
        Grey = 1,
        GreyAlpha = 2,
        Color = 3,
        ColorAlpha = 4,

        /// <summary>One byte: the number of a colour.</summary>
        Palette = 5,
    }
}

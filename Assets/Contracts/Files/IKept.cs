namespace Overdue.Files
{
    /// <summary>
    /// Things decoded from files, such as pictures, models and sounds, kept from level to level up to a number of
    /// bytes. The part that reads a kind of file gives the reading; the keeping is the same for all. It is for files
    /// that stay as they are, and not for what the program writes, such as the pictures of saves. Kept by the part
    /// Files; asked by the parts that need the things, and ahead by Play as a level is entered.
    /// </summary>
    public interface IKept<T> where T : class
    {
        /// <summary>Whether all that was asked for ahead has been read.</summary>
        bool IsReady { get; }

        /// <summary>
        /// Whether <see cref="Get"/> has nothing to wait for: the thing has been read, or is known not to be there.
        /// </summary>
        bool IsRead(string path);

        /// <summary>The thing; null when there is none or it cannot be read, which is logged once.</summary>
        T Get(string path);

        /// <summary>Has it read on another thread, for later.</summary>
        void Ahead(string path);
    }
}

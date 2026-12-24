using System.Collections.Generic;

namespace Overdue.Files
{
    /// <summary>Read-only access to one packed file of game content. Names are matched ignoring case.</summary>
    public interface IGameArchive
    {
        /// <summary>Entry names with forward slashes.</summary>
        IEnumerable<string> EntryNames { get; }

        bool TryRead(string name, out byte[] data);
    }
}

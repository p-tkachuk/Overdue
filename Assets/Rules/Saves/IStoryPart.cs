using System;
using System.Collections.Generic;
using System.IO;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>
    /// One kind of a story's blocks that has a record. All that such blocks say goes into the record, and they are made
    /// anew from it each time. <see cref="StoryParts"/> has the list of these. They keep nothing.
    /// </summary>
    internal interface IStoryPart
    {
        (uint Module, uint Kind) Kind { get; }

        /// <summary>Checks the blocks of the kind and takes them apart.</summary>
        /// <param name="contents">What is in each of them, in the order of the file. There is at least one.</param>
        /// <returns>
        /// What puts it into the record of a new story. It never throws, and can be called again for another story and
        /// from any thread.
        /// </returns>
        /// <exception cref="InvalidDataException">One is not as it should be.</exception>
        Action<Story> Read(IReadOnlyList<Piece> contents);

        /// <param name="level">The one that is saved with the story. Hardly any part asks it for something.</param>
        /// <returns>What is to be in each block of the kind, in the order of the file.</returns>
        IEnumerable<byte[]> Write(Story story, Level level);
    }
}

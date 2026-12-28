using System;
using System.Collections.Generic;

namespace Overdue.Battles
{
    /// <summary>One page of the text behind a battle that was won.</summary>
    internal sealed class ResultPage
    {
        /// <summary>One on which nothing stands.</summary>
        public static readonly ResultPage EMPTY = new ResultPage(null, Array.Empty<string>());

        public ResultPage(string heading, IReadOnlyList<string> lines)
        {
            Heading = heading;
            Lines = lines;
        }

        /// <summary>Null for none.</summary>
        public string Heading { get; }

        public IReadOnlyList<string> Lines { get; }
    }
}

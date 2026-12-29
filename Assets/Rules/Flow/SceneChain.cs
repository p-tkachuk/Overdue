using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Dialogs;
using Overdue.Scenes;

namespace Overdue.Flow
{
    /// <summary>
    /// Finds in the dialogs of a level which scenes follow one without a pause. The dialogs say it just before they ask
    /// for that scene, and no save keeps it.
    /// </summary>
    internal sealed class SceneChain
    {
        private const string COMMAND = "chainscripts";

        private const string BETWEEN = " ";

        private readonly IDialogs dialogs;

        public SceneChain(IDialogs dialogs)
        {
            this.dialogs = dialogs;
        }

        /// <param name="files">The files of the dialogs that are open in the level.</param>
        /// <param name="script">The scene that is played first.</param>
        /// <returns>
        /// That scene and those behind it, with blanks between them. Null when none follows, and when the dialogs say
        /// it in one way here and in another there, as nobody knows any more which one it was.
        /// </returns>
        public string From(IEnumerable<string> files, string script)
        {
            string[] chains = files.SelectMany(file => dialogs.CallsOf(file, COMMAND))
                .Select(words => SceneNames.In(string.Join(BETWEEN, words)).ToArray())
                .Where(names => names.Length > 1 && string.Equals(names[0], script, StringComparison.OrdinalIgnoreCase))
                .Select(names => string.Join(BETWEEN, names)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            return chains.Length == 1 ? chains[0] : null;
        }
    }
}

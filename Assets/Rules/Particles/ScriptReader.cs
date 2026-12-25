using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Particles
{
    /// <summary>Reads the text of a script.</summary>
    internal static class ScriptReader
    {
        private const string BEGINNING = "APD1";
        private const string GENERATOR = "generator";
        private const char REMARK = '#';

        private static readonly char[] LINE_ENDS = { '\r', '\n' };

        /// <param name="problem">What is wrong with it; null when nothing is.</param>
        /// <returns>Null for one that is broken.</returns>
        public static Script Read(string text, out string problem)
        {
            problem = null;
            if (!text.StartsWith(BEGINNING, StringComparison.Ordinal))
            {
                problem = $"it does not begin with {BEGINNING}";
                return null;
            }

            var drafts = new List<GeneratorDraft>();
            foreach (string written in text.Substring(BEGINNING.Length).Split(LINE_ENDS))
            {
                string trimmed = written.Trim();
                if (trimmed.Length > 0 && trimmed[0] != REMARK && !TryTake(new ScriptLine(trimmed), drafts))
                {
                    problem = $"its line \"{trimmed}\" says nothing that is known";
                    return null;
                }
            }

            if (drafts.Count == 0)
            {
                problem = "it has no generator";
                return null;
            }

            return new Script(drafts.Select(draft => draft.Finish()));
        }

        private static bool TryTake(in ScriptLine line, List<GeneratorDraft> drafts)
        {
            if (line.Word != GENERATOR)
            {
                return drafts.Count > 0 && drafts[drafts.Count - 1].TryTake(line);
            }

            drafts.Add(new GeneratorDraft());
            return line.Text != null;
        }
    }
}

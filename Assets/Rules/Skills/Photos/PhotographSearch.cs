using System;
using System.Linq;
using Overdue.Asking;
using Overdue.Stories;

namespace Overdue.Skills
{
    /// <summary>Answers the dialogs that ask for a photograph of somebody.</summary>
    internal static class PhotographSearch
    {
        /// <summary>The name of the command.</summary>
        public const string COMMAND = "photo_findentity";

        private const int WORDS = 3;
        private const int NONE = 0;

        // What the name in the line is, by the first letter of the word before it.
        private const char BY_SEQUENCE = 's';
        private const char BY_CLASS_NAME = 'c';
        private const char BY_TARGET_NAME = 't';

        /// <summary>
        /// "photo_findentity v kind name": answers the number of the first place that shows somebody of this name,
        /// counted from 1.
        /// </summary>
        public static void Answer(ICall call, Photographs photographs)
        {
            if (call.Count >= WORDS)
            {
                call.Answer(0, Find(photographs, call.Word(1), call.Word(2)));
            }
        }

        private static int Find(Photographs photographs, string kind, string name)
        {
            for (int place = 0; place < Photographs.COUNT; place++)
            {
                if (photographs[place] is Photograph photograph
                    && photograph.Seen.Any(one => name.Equals(
                        WordOf(one, kind), StringComparison.OrdinalIgnoreCase)))
                {
                    return place + 1;
                }
            }

            return NONE;
        }

        // Null for a kind that there is not, which is nobody's name.
        private static string WordOf(in Photographed one, string kind) => (kind.Length > 0 ? kind[0] : default) switch
        {
            BY_SEQUENCE => one.Sequence,
            BY_CLASS_NAME => one.ClassName,
            BY_TARGET_NAME => one.TargetName,
            _ => null,
        };
    }
}

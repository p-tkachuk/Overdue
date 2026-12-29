using System;

namespace Overdue.Cutscenes
{
    /// <summary>
    /// Writes a command of a script as it is meant that is misspelt in the game's data, or breaks off before its last
    /// numbers. What is missing is taken from the scripts themselves.
    /// </summary>
    internal static class CommandMend
    {
        private const char BEFORE_ARGUMENTS = '=';
        private const char BETWEEN_ARGUMENTS = ',';

        private static readonly (string Wrong, string Right)[] BEGINNINGS =
        {
            ("soondpitch=", "soundpitch="),
            ("loopanim=", "animloop="),
            ("animlopo=", "animloop="),
            ("linkent_", "linkent="),
        };

        // What is added to a command of this name that has only so many arguments. Whatever gets its colour without a
        // time grows to its size in that same script, from the same moment on, and in this time. The feature of a face
        // of which it is not said where it moves was still before, so that it can only begin, and the others of that
        // face begin wholly.
        private static readonly (string Name, int Arguments, string Missing)[] BROKEN_OFF =
        {
            ("colorlerp", 6, ",0.6"),
            ("morphmodex", 2, ",0,1"),
        };

        /// <param name="command">One command, with nothing before it.</param>
        /// <returns>The same when nothing is wrong with it that is known here.</returns>
        public static string Of(string command)
        {
            foreach ((string wrong, string right) in BEGINNINGS)
            {
                if (command.StartsWith(wrong, StringComparison.OrdinalIgnoreCase))
                {
                    return right + command.Substring(wrong.Length);
                }
            }

            foreach ((string name, int arguments, string missing) in BROKEN_OFF)
            {
                if (command.StartsWith(name + BEFORE_ARGUMENTS, StringComparison.OrdinalIgnoreCase)
                    && CountArguments(command.Substring(name.Length + 1)) == arguments)
                {
                    return command.TrimEnd().TrimEnd(BETWEEN_ARGUMENTS) + missing;
                }
            }

            return command;
        }

        private static int CountArguments(string text) =>
            text.Trim().Split(BETWEEN_ARGUMENTS, StringSplitOptions.RemoveEmptyEntries).Length;
    }
}

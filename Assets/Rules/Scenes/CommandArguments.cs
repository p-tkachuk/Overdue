using System.Numerics;
using Overdue.Cutscenes;

namespace Overdue.Scenes
{
    /// <summary>Arguments of scripts' commands as several commands read them.</summary>
    internal static class CommandArguments
    {
        private const float THOUSAND = 1000f;

        /// <summary>Whether something is written there.</summary>
        public static bool Has(this ICutsceneCommand command, int index) => command.Text(index).Length > 0;

        /// <summary>Three numbers, one behind the other.</summary>
        public static Vector3 Three(this ICutsceneCommand command, int first) =>
            new Vector3(command.Real(first), command.Real(first + 1), command.Real(first + 2));

        /// <summary>A time in seconds, which is written in thousandths of one.</summary>
        public static float SecondsAt(this ICutsceneCommand command, int index) => command.Real(index) / THOUSAND;
    }
}

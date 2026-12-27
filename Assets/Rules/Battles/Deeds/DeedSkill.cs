using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>What the record of a battle skill says to more than one of those who carry them out.</summary>
    internal static class DeedSkill
    {
        /// <summary>The key of what it does.</summary>
        public const string EFFECT = "effect";

        private const string SCRIPT = "script", OWN_SCRIPT = "_override";

        /// <summary>The script that shows it, whoever it is aimed at.</summary>
        public static string Script(GameRecord skill) => skill.Text(SCRIPT);

        /// <summary>The script that shows it at somebody, who can have one of his own for it.</summary>
        public static string ScriptAt(Fighter at, GameRecord skill)
        {
            string own = at.Record.Text(skill.Name.Replace(' ', '_') + OWN_SCRIPT);
            return own.Length > 0 ? DeedClass.Script(at, own) : Script(skill);
        }
    }
}

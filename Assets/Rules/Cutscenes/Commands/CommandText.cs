using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Settings;

namespace Overdue.Cutscenes
{
    /// <summary>Splits the text of a command node into its commands.</summary>
    internal sealed class CommandText
    {
        private const char END_OF_COMMAND = ';';

        private static readonly char[] ENDS_OF_NAME = { '=', ' ' };
        private static readonly char[] ENDS_OF_ARGUMENT = { ',', '=' };
        private static readonly char[] BLANKS = { ' ', '\t' };

        private readonly Choices choices;

        public CommandText(Choices choices) => this.choices = choices;

        /// <summary>
        /// Adds the commands of a text. What is wrong is left out and told in the warnings, if any are wanted.
        /// </summary>
        public void Split(
            int actor, string text, ICollection<ICutsceneCommand> commands, ICollection<string> warnings)
        {
            foreach (string part in text.Split(END_OF_COMMAND))
            {
                string command = part.TrimStart(BLANKS);
                if (command.Length == 0)
                {
                    continue;
                }

                if (choices.MendsSceneCommands)
                {
                    command = CommandMend.Of(command);
                }

                if (TryRead(actor, command, out ICutsceneCommand read, out string fault))
                {
                    commands.Add(read);
                }
                else
                {
                    string owner = actor == CutsceneLimits.SCENE ? "The scene" : $"Actor {actor}";
                    warnings?.Add($"{owner}: \"{command}\" {fault}.");
                }
            }
        }

        private static bool TryRead(int actor, string command, out ICutsceneCommand read, out string fault)
        {
            int end = command.IndexOfAny(ENDS_OF_NAME);
            string name = (end < 0 ? command : command.Substring(0, end)).ToLowerInvariant();
            string rest = end < 0 ? "" : command.Substring(end + 1);

            read = null;
            if (!CommandRules.TryGet(name, out CommandRule rule))
            {
                fault = "is not known";
                return false;
            }

            if (rule.IsForScene != (actor == CutsceneLimits.SCENE))
            {
                fault = rule.IsForScene ? "is for the scene" : "is for an actor";
                return false;
            }

            string[] arguments = rule.TakesRestAsOne ? AsOne(rest) : Arguments(rest);
            if (arguments.Length < rule.FewestArguments)
            {
                fault = $"needs at least {rule.FewestArguments} arguments";
                return false;
            }

            read = new CutsceneCommand(actor, name, arguments);
            fault = null;
            return true;
        }

        private static string[] AsOne(string rest) => rest.Length == 0 ? Array.Empty<string>() : new[] { rest };

        private static string[] Arguments(string rest) =>
            rest.Split(ENDS_OF_ARGUMENT, StringSplitOptions.RemoveEmptyEntries);
    }
}

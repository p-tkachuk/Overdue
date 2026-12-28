using System;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Carries out the commands of a switch that do one thing, and after which the next one comes. One without the text
    /// that it needs does nothing.
    /// </summary>
    internal sealed class CommandRunner
    {
        /// <summary>The command that one of the kind <see cref="CommandKind.PlayScene"/> calls.</summary>
        public const string PLAY_SCENE = "playscene";

        private const string TARGET = "target";
        private const string PATH_TARGET = "pathtarget";

        private const char EQUALS = '=';
        private const char QUOTE = '"';

        private readonly Surroundings around;
        private readonly DialogFiles files;
        private readonly Names names;
        private readonly EntryRunner entries;

        public CommandRunner(Surroundings around, DialogFiles files, Names names, EntryRunner entries)
        {
            this.around = around;
            this.files = files;
            this.names = names;
            this.entries = entries;
        }

        public void Run(SwitchCommand command)
        {
            string text = command.Text;
            if (text == null)
            {
                return;
            }

            switch (command.Kind)
            {
                case CommandKind.Set:
                    names.Set(text, (float)(command.Expression?.Number(names) ?? 0));
                    break;
                case CommandKind.SetText:
                    SetText(command);
                    break;
                case CommandKind.Gosub:
                    entries.Run(EntryNumbers.Of(text, names));
                    break;
                case CommandKind.Console:
                    around.Console.Add(Filled(text, command));
                    break;
                case CommandKind.Target:
                    around.Commands.Run(DialogCall.WithOne(TARGET, text, names));
                    break;
                case CommandKind.PathTarget:
                    around.Commands.Run(DialogCall.WithOne(PATH_TARGET, text, names));
                    break;
                case CommandKind.Line:
                    if (DialogCall.OfLine(text, names) is DialogCall call)
                    {
                        around.Commands.Run(call);
                    }

                    break;
                case CommandKind.PlayScene:
                    around.Commands.Run(DialogCall.WithArguments(PLAY_SCENE, text, names));
                    break;
                case CommandKind.CloseWindow:
                    entries.Windows.Close(EntryNumbers.Of(text, names));
                    break;
                case CommandKind.ReadFile:
                    files.Read(Filling.Fill(text, names));
                    break;
            }
        }

        // One of: name$="a text", name$=other$, or name$ alone.
        private void SetText(SwitchCommand command)
        {
            string text = command.Text;
            int equals = text.IndexOf(EQUALS);
            if (equals < 0)
            {
                names.Set(text, null);
                return;
            }

            string value = text.Substring(equals + 1).Trim();
            names.Set(
                text.Substring(0, equals),
                value.Length > 0 && value[0] == QUOTE ? Filled(Unquoted(value), command) : names.Text(value));
        }

        // There can be quotes within the text.
        private static string Unquoted(string value)
        {
            int end = value.LastIndexOf(QUOTE);
            return value.Substring(1, Math.Max(end, 1) - 1);
        }

        private string Filled(string text, SwitchCommand command) =>
            Places.Fill(text, new OperandValues(command.Values, names));
    }
}

using Overdue.Asking;

namespace Overdue.Dialogs
{
    /// <summary>The lines of the console that are for the dialogs.</summary>
    internal static class ConsoleLines
    {
        public static void Add(CommandTable table)
        {
            table.Add("invoke", 1, (run, call) => RunEntry(run, call, 0));
            table.Add("gamevar", 2, SetVariable);
            table.Add("apevar", 2, SetVariable);
            table.Add("ui_closewindow", 1, (run, call) => run.Close(run.NumberOf(call.Text(0))));
            table.Add("ui_closeallwindows", 0, (run, call) => run.CloseAll());
            table.Add("loadape", 1, ReadFile);
            table.Add("loadflo", 1, ReadFile);
        }

        private static void RunEntry(DialogsRun run, ICall call, int argument)
        {
            int number = run.NumberOf(call.Text(argument));
            if (number > EntryNumbers.NONE)
            {
                run.Run(number);
            }
        }

        private static void SetVariable(DialogsRun run, ICall call)
        {
            string name = call.Word(0);
            string value = call.Word(1);
            if (Names.IsOfText(name))
            {
                run.Set(name, value);
            }
            else
            {
                run.Set(name, run.Number(value));
            }
        }

        private static void ReadFile(DialogsRun run, ICall call)
        {
            run.Read(call.Text(0));
            if (call.Count > 1)
            {
                RunEntry(run, call, 1);
            }
        }
    }
}

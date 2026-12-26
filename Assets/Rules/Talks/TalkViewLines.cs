using System;
using Overdue.Asking;

namespace Overdue.Talks
{
    /// <summary>The lines of the dialogs and of the console that move the view of a talk.</summary>
    internal sealed class TalkViewLines
    {
        // A line with so many arguments gives a place, and not a name.
        private const int NUMBERS_OF_PLACE = 3;

        private readonly Func<TalkViewRun> current;

        /// <param name="current">
        /// Gives the view of the level that is played; null for none. Then no line does anything.
        /// </param>
        public TalkViewLines(Func<TalkViewRun> current)
        {
            this.current = current;
        }

        public void AddTo(ICommands dialogs, ICommands console)
        {
            foreach (ICommands table in new[] { dialogs, console })
            {
                Add(table, "cam_anoxmariomode", SetMode);
                Add(table, "cam_restore", (run, call) => run.Restore());
                Add(table, "caminit", Begin);
                Add(table, "camkill", (run, call) => run.GiveBackTo(hisEyes: true));
            }

            Add(dialogs, "cam_from", (run, call) => SetEnd(run, ViewSide.From, call));
            Add(dialogs, "cam_to", (run, call) => SetEnd(run, ViewSide.To, call));
            Add(dialogs, "cam_from_edictnumber", (run, call) => SetEndByNumber(run, ViewSide.From, call));
            Add(dialogs, "cam_to_edictnumber", (run, call) => SetEndByNumber(run, ViewSide.To, call));
            Add(dialogs, "cam_zip", (run, call) => run.Zip());
            Add(dialogs, "cam_set", SetNumber);
        }

        private void Add(ICommands table, string name, Action<TalkViewRun, ICall> line) => table.Add(name, call =>
        {
            TalkViewRun run = current();
            if (run != null)
            {
                line(run, call);
            }
        });

        private static void SetMode(TalkViewRun run, ICall call)
        {
            if (call.Count == 0)
            {
                return;
            }

            if (call.Number(0) != 0)
            {
                run.Take();
            }
            else
            {
                run.GiveBack();
            }
        }

        private static void Begin(TalkViewRun run, ICall call)
        {
            switch (call.Text(0).ToLowerInvariant())
            {
                case "":
                case "anox":
                case "explore":
                    run.GiveBackTo(hisEyes: false);
                    break;
                case "firstperson":
                    run.GiveBackTo(hisEyes: true);
                    break;
                case "mario":
                    run.Take();
                    break;
            }
        }

        private static void SetEnd(TalkViewRun run, ViewSide side, ICall call)
        {
            if (call.Count >= NUMBERS_OF_PLACE)
            {
                run.Set(side, ViewNames.PlaceOf(call.Number(0), call.Number(1), call.Number(2)));
            }
            else if (run.Names.TryFind(call.Text(0), out ViewEnd end))
            {
                run.Set(side, end);
            }
        }

        private static void SetEndByNumber(TalkViewRun run, ViewSide side, ICall call)
        {
            if (ViewNames.IsNobody(call.Text(0)))
            {
                run.Set(side, default);
            }
            else if (run.Names.TryFind(call.Number(0), out ViewEnd end))
            {
                run.Set(side, end);
            }
        }

        // Without a value nothing is set, and not 0.
        private static void SetNumber(TalkViewRun run, ICall call)
        {
            if (call.Count > 1)
            {
                run.Set(call.Text(0), call.Number(1));
            }
        }
    }
}

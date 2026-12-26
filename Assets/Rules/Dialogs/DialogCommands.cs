using System.Collections.Generic;
using Overdue.Asking;

namespace Overdue.Dialogs
{
    /// <summary>The commands that dialogs have for their arrays, texts and lists.</summary>
    internal static class DialogCommands
    {
        public static void Add(CommandTable table)
        {
            table.Add("assign", 2, Assign);
            table.Add("deassign", 2, Clear);
            table.Add("setvar_flexible", 2, (run, call) => run.Set(call.Text(0), call.Number(1)));
            table.Add("string_length", 2, AnswerLength);
            table.Add("sprintf", 2, (run, call) => call.Answer(0, Places.Fill(call.Text(1), new CallValues(call, 2))));
            table.Add("makesequence", 3, AnswerSequence);
            table.Add("stab_create", 1, (run, call) => call.Answer(0, run.Lists.Make()));
            table.Add("stab_destroy", 1, (run, call) => run.Lists.Drop(ListNumber(call)));
            table.Add("stab_append", 2, Append);
            table.Add("stab_getsize", 2, AnswerSize);
            table.Add("stab_getelem", ListPlaces.TEXT + 1, AnswerElement);
        }

        // assign X[i] a b c
        private static void Assign(DialogsRun run, ICall call)
        {
            if (TryElement(run, call, out Element first))
            {
                for (int index = 1; index < call.Count; index++)
                {
                    Element element = first.At(first.Index + index - 1);
                    element.Value = (float)call.Number(index);
                }
            }
        }

        // deassign X[i] j
        private static void Clear(DialogsRun run, ICall call)
        {
            if (!TryElement(run, call, out Element first))
            {
                return;
            }

            Element last = first.At(Whole.Of(call.Number(1)));
            if (last.IsThere)
            {
                for (int index = first.Index; index <= last.Index; index++)
                {
                    Element element = first.At(index);
                    element.Value = 0;
                }
            }
        }

        // Its index is written as a plain number.
        private static bool TryElement(DialogsRun run, ICall call, out Element element) =>
            Element.TryRead(call.Word(0), run.Variables, Whole.Of, out element) && element.IsThere;

        // string_length t a
        private static void AnswerLength(DialogsRun run, ICall call)
        {
            int length = call.Text(0).Length;
            if (length > 0)
            {
                call.Answer(1, length);
            }
        }

        // makesequence a b t
        private static void AnswerSequence(DialogsRun run, ICall call)
        {
            string bank = Whole.Write(Whole.Nearest(call.Number(0)));
            string number = Whole.Write(Whole.Nearest(call.Number(1)));
            call.Answer(2, bank + ":" + number);
        }

        // stab_append a t n c
        private static void Append(DialogsRun run, ICall call)
        {
            if (ListOf(run, call) is List<(string, double)> list)
            {
                list.Add((call.Text(1), call.Number(2)));
                call.Answer(ListPlaces.NUMBER, list.Count - 1);
            }
        }

        // stab_getsize a c
        private static void AnswerSize(DialogsRun run, ICall call)
        {
            if (ListOf(run, call) is List<(string, double)> list)
            {
                call.Answer(1, list.Count);
            }
        }

        // stab_getelem a i t c
        private static void AnswerElement(DialogsRun run, ICall call)
        {
            int place = Whole.Nearest(call.Number(1));
            if (ListOf(run, call) is List<(string Text, double Number)> list && place >= 0 && place < list.Count)
            {
                call.Answer(ListPlaces.TEXT, list[place].Text);
                call.Answer(ListPlaces.NUMBER, list[place].Number);
            }
        }

        private static int ListNumber(ICall call) => Whole.Nearest(call.Number(0));

        private static List<(string Text, double Number)> ListOf(DialogsRun run, ICall call) =>
            run.Lists.Find(ListNumber(call));

        /// <summary>Which arguments of the commands for lists get answers.</summary>
        private static class ListPlaces
        {
            public const int TEXT = 2;
            public const int NUMBER = 3;
        }

        /// <summary>The arguments of a command from one on, to fill the places of a text.</summary>
        private readonly struct CallValues : IPlaceValues
        {
            private readonly ICall call;
            private readonly int first;

            public CallValues(ICall call, int first)
            {
                this.call = call;
                this.first = first;
            }

            public int Count => call.Count - first;

            public double Number(int index) => call.Number(first + index);

            public string Text(int index) => call.Text(first + index);
        }
    }
}

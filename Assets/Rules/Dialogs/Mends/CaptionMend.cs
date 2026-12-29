using System;
using System.Collections.Generic;
using System.Linq;
using static Overdue.Dialogs.Written;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Gives the plans of a ship that hang in its rooms the caption of the room that they mark. Where one stands is
    /// told by the marks that its entry sets: they are 1 for "here", in the order of the ship's rooms.
    /// </summary>
    internal static class CaptionMend
    {
        private const string FILE = "kraptonmaze";
        private const int BANK = 80, PLAN = 7501;

        private const string WHICH = "krapton_whichcomp", KIND = "current_roomtype";
        private const string MARKS = "assign", HERE = "1";
        private const string BEFORE_NAME = ": ";

        // Of how many rooms each line of marks tells, by the name that the line begins at.
        private static readonly IReadOnlyList<(string First, string[] Rooms)> LINES = new[]
        {
            ("E[11]", new[] { "1P-a", "1P-b", "1P-c", "1M-a", "1M-b", "1M-c", "1S-a", "1S-b", "1S-c" }),
            ("E[21]", new[] { "2P-a", "2P-b", "2P-c", "2M-a", "2M-b", "2M-c", "2S-a", "2S-b", "2S-c" }),
            ("E[31]", new[] { "3M-a", "3M-b", "3M-c" }),
        };

        public static void Apply(MendedFile file)
        {
            if (!file.Is(FILE) || !(file.Window(BANK, PLAN) is WindowEntry plan))
            {
                return;
            }

            Place[] places = file.Switches.Select(PlaceOf).Where(one => one.Room != null).ToArray();
            WindowPrint example = null;
            foreach (Place place in places)
            {
                place.Caption = plan.Prints.FirstOrDefault(
                    print => print.Text?.Condition.Compares(WHICH, Operator.Equal, place.Number) == true);
                example ??= place.Caption;
            }

            ILookup<float, string> names = places.Where(one => one.IsRight).ToLookup(one => one.Kind, one => one.Name);
            foreach (Place place in places.Where(one => !one.IsRight))
            {
                // Rooms of one kind have one name. Of several the most common one is meant.
                string name = names[place.Kind].GroupBy(one => one).OrderByDescending(same => same.Count())
                    .FirstOrDefault()?.Key ?? place.Name;
                if (name == null)
                {
                    continue;
                }

                var text = new WindowText(
                    Is(WHICH, Operator.Equal, place.Number), place.Room + BEFORE_NAME + name, Array.Empty<Operand>());
                if (place.Caption != null)
                {
                    place.Caption.Text = text;
                }
                else
                {
                    plan.Prints.Add(new WindowPrint
                    {
                        Left = example.Left, Top = example.Top, Alpha = example.Alpha, Red = example.Red,
                        Green = example.Green, Blue = example.Blue, Font = example.Font, Text = text,
                    });
                }
            }
        }

        private static Place PlaceOf(SwitchEntry entry)
        {
            var place = new Place();
            foreach (SwitchCommand command in entry.Commands)
            {
                if (command.Sets(WHICH))
                {
                    place.Number = NumberIn(command.Expression);
                }
                else if (command.Sets(KIND))
                {
                    place.Kind = NumberIn(command.Expression);
                }
                else if (command.Says(MARKS))
                {
                    string[] rooms = LINES.FirstOrDefault(line => line.First == command.Word(1)).Rooms;
                    for (int room = 0; room < (rooms?.Length ?? 0); room++)
                    {
                        place.Room = command.Word(room + 2) == HERE ? rooms[room] : place.Room;
                    }
                }
            }

            return place;
        }

        // The files write a number as something added to 0.
        private static float NumberIn(Operand operand) =>
            operand is Sum sum ? NumberIn(sum.Left) + NumberIn(sum.Right) : (operand as NumberOperand)?.Value ?? 0f;

        /// <summary>One of the plans.</summary>
        private sealed class Place
        {
            public float Number { get; set; }

            public float Kind { get; set; }

            /// <summary>The room that it marks; null for none.</summary>
            public string Room { get; set; }

            /// <summary>Null when it has none.</summary>
            public WindowPrint Caption { get; set; }

            /// <summary>What its caption calls the room; null without one.</summary>
            public string Name
            {
                get
                {
                    string text = Caption?.Text.Text;
                    int before = text?.IndexOf(BEFORE_NAME, StringComparison.Ordinal) ?? -1;
                    return before < 0 ? null : text.Substring(before + BEFORE_NAME.Length);
                }
            }

            public bool IsRight =>
                Caption != null && Caption.Text.Text.StartsWith(Room + BEFORE_NAME, StringComparison.Ordinal);
        }
    }
}

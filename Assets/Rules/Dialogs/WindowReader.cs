using System.IO;
using System.Linq;

namespace Overdue.Dialogs
{
    /// <summary>Reads the records of a window.</summary>
    internal static class WindowReader
    {
        /// <summary>The letter behind the last record, and behind a switch.</summary>
        public const char END = 'E';

        private const int CORNERS = 4;

        // Stands for a number of a view that is left out.
        private const short LEFT_OUT = -32767;

        /// <summary>Reads all of a window that stands behind its number, with the letter at its end.</summary>
        /// <exception cref="InvalidDataException">It is broken.</exception>
        public static WindowEntry Read(FileBytes file, int number)
        {
            var window = new WindowEntry(number);
            for (char letter = (char)file.Byte(); letter != END; letter = (char)file.Byte())
            {
                ReadRecord(file, letter, window);
            }

            return window;
        }

        private static void ReadRecord(FileBytes file, char letter, WindowEntry window)
        {
            switch (letter)
            {
                case 'T':
                    window.Titles.Add(Text(file));
                    break;
                case 'B':
                    window.Bodies.Add(Text(file));
                    break;
                case 'C':
                    window.Choices.Add(new WindowChoice(Text(file), file.Entry()));
                    break;
                case 'P':
                    window.Prints.Add(Print(file));
                    break;
                case 'I':
                    window.Pictures.Add(Picture(file));
                    break;
                case 'G':
                    window.Left = OperandReader.Expression(file);
                    window.Top = OperandReader.Expression(file);
                    window.Width = OperandReader.Expression(file);
                    window.Height = OperandReader.Expression(file);
                    break;
                case 'D':
                    window.Colors = Enumerable.Range(0, CORNERS).Select(corner => file.UInt()).ToArray();
                    break;
                case 'W':
                    window.Style = file.TextOrEmpty();
                    break;
                case 'F':
                    window.Font = file.TextOrEmpty();
                    break;
                case 'Y':
                    window.Talk = Talk(file);
                    break;
                case 'M':
                    window.View = View(file);
                    break;
                default:
                    ReadWhatRuns(file, letter, window);
                    break;
            }
        }

        private static void ReadWhatRuns(FileBytes file, char letter, WindowEntry window)
        {
            switch (letter)
            {
                case 'L':
                    window.Flags = (WindowFlags)file.UInt();
                    break;
                case 'O':
                    window.Next = file.Text();
                    break;
                case '1':
                    window.First = file.Entry();
                    break;
                case '2':
                    window.Always = file.Entry();
                    break;
                case '3':
                    window.Last = file.Entry();
                    break;
                case 'H':
                    OperandReader.Expression(file);
                    window.Others.Add(file.Entry());
                    break;
                case 'A':
                case 'N':
                case 'S':
                    file.Text();
                    break;
                case 'V':
                    file.Text();
                    OperandReader.Expression(file);
                    break;
                default:
                    throw new InvalidDataException($"There is no record {(int)letter} of a window.");
            }
        }

        private static WindowText Text(FileBytes file)
        {
            Operand condition = OperandReader.Expression(file);
            string text = file.TextOrEmpty();
            return new WindowText(condition, text, OperandReader.Values(file));
        }

        private static WindowPrint Print(FileBytes file)
        {
            // They are read in the order in which they stand here.
            var print = new WindowPrint
            {
                Left = OperandReader.Expression(file),
                Top = OperandReader.Expression(file),
                Alpha = OperandReader.Expression(file),
                Red = OperandReader.Expression(file),
                Green = OperandReader.Expression(file),
                Blue = OperandReader.Expression(file),
                Font = file.TextOrEmpty(),
            };
            string text = file.TextOrEmpty();
            Operand condition = OperandReader.Expression(file);
            print.Text = new WindowText(condition, text, OperandReader.Values(file));
            return print;
        }

        private static WindowPicture Picture(FileBytes file) => new WindowPicture
        {
            Condition = OperandReader.Expression(file),
            Name = file.TextOrEmpty(),
            Left = OperandReader.Expression(file),
            Top = OperandReader.Expression(file),
            Width = OperandReader.Expression(file),
            Height = OperandReader.Expression(file),
            IsBehind = file.UInt() == 1,
        };

        private static WindowTalk Talk(FileBytes file) => new WindowTalk
        {
            SpeakerAnimation = file.TextOrEmpty(),
            ListenerAnimation = file.TextOrEmpty(),
            Speaker = file.TextOrEmpty(),
            Listener = file.TextOrEmpty(),
            ListenerTurns = file.UInt() == 1,
            SpeakerTurns = file.UInt() == 1,
        };

        private static WindowView View(FileBytes file)
        {
            var view = new WindowView
            {
                Kind = file.TextOrEmpty(),
                From = file.TextOrEmpty(),
                To = file.TextOrEmpty(),
            };

            // One that is never there.
            file.Text();
            view.Yaw = Number(file);
            view.Pitch = Number(file);
            view.Angle = Number(file);
            view.Distance = Number(file);
            view.Nearest = Number(file);
            view.Ahead = Number(file);
            view.Speed = Number(file);
            view.Lift = Number(file);
            view.Lag = Number(file);
            view.KeepsClear = Number(file);
            view.Restores = Number(file);
            view.IsAtOnce = Number(file);
            return view;
        }

        private static int? Number(FileBytes file)
        {
            short number = file.Short();
            return number == LEFT_OUT ? (int?)null : number;
        }
    }
}

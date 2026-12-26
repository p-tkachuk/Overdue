using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Overdue.Tests
{
    /// <summary>
    /// A made-up file of dialogs. What stands in an expression or a parameter is a number, a string for the name of a
    /// variable (of a text if it ends in "$"), a <see cref="Written"/> or, in an expression, a <see cref="Sum"/>.
    /// </summary>
    internal sealed class DialogFile
    {
        private readonly List<(int Number, Act<BinaryWriter> Write)> windows =
            new List<(int, Act<BinaryWriter>)>();

        private readonly List<(int Number, Act<BinaryWriter> Write)> switches =
            new List<(int, Act<BinaryWriter>)>();

        public delegate void Act<in T>(T file);

        /// <summary>The number of an entry that is written "bank:entry".</summary>
        public static int Number(string entry)
        {
            string[] parts = entry.Split(':');
            return int.Parse(parts[0]) * 10000 + int.Parse(parts[1]);
        }

        public DialogFile Window(string entry, params Act<BinaryWriter>[] records)
        {
            windows.Add((Number(entry), file => Array.ForEach(records, one => one(file))));
            return this;
        }

        public DialogFile Switch(string entry, params Command[] commands)
        {
            switches.Add((Number(entry), file => Write(file, commands, 1)));
            return this;
        }

        public byte[] Bytes()
        {
            var stream = new MemoryStream();
            var file = new BinaryWriter(stream);
            file.Write(0x13Du);
            file.Write(uint.MaxValue);
            foreach (var window in windows)
            {
                file.Write(window.Number);
                window.Write(file);
                file.Write((byte)'E');
            }

            file.Write(0u);
            file.Write(uint.MaxValue - 1);
            foreach (var one in switches)
            {
                file.Write(one.Number);
                one.Write(file);
                file.Write(0ul);
                file.Write((byte)'E');
            }

            file.Write(0u);
            return stream.ToArray();
        }

        public static void WriteText(BinaryWriter file, string text)
        {
            byte[] letters = Encoding.GetEncoding("ISO-8859-1").GetBytes(text ?? string.Empty);
            file.Write(text == null ? 0 : letters.Length + 1);
            if (text != null)
            {
                file.Write(letters);
                file.Write((byte)0);
            }
        }

        /// <summary>An expression; one that is no sum is put into one that adds 0 to it.</summary>
        public static void WriteExpression(BinaryWriter file, object expression)
        {
            if (expression == null)
            {
                file.Write(0ul);
                return;
            }

            file.Write(1ul);
            WriteNode(file, expression as Sum ?? new Sum(0, "+", expression), 1);
            file.Write(0ul);
        }

        public static void WriteParameters(BinaryWriter file, IEnumerable<object> parameters)
        {
            foreach (object one in parameters)
            {
                file.Write((ushort)TypeOf(one));
                WriteValue(file, one);
            }

            file.Write(ushort.MaxValue);
        }

        private static void Write(BinaryWriter file, IEnumerable<Command> commands, ulong place)
        {
            foreach (Command command in commands)
            {
                file.Write(place);
                file.Write((byte)command.Kind);
                WriteText(file, command.Text);
                WriteParameters(file, command.Parameters);
                WriteExpression(file, command.Expression);
                Write(file, command.Held, place * 4 + 1);
                Write(file, command.Otherwise, place * 4 + 2);
                place = place * 4 + 3;
            }
        }

        private static void WriteNode(BinaryWriter file, Sum sum, ulong place)
        {
            file.Write((ushort)(sum.Operator | TypeOf(sum.Left) | TypeOf(sum.Right) << 1));
            foreach (var (operand, below) in new[] { (sum.Left, place * 4 + 1), (sum.Right, place * 4 + 2) })
            {
                file.Write(below);
                if (operand is Sum inner)
                {
                    WriteNode(file, inner, below);
                }
                else
                {
                    WriteValue(file, operand);
                }
            }
        }

        private static int TypeOf(object value) =>
            value is Sum ? 0
            : value is Written ? 0x1000
            : value is string name ? (name.EndsWith("$") ? 0x1100 : 0x500)
            : 0x400;

        private static void WriteValue(BinaryWriter file, object value)
        {
            if (value is Written || value is string)
            {
                WriteText(file, (value as Written)?.Text ?? (string)value);
            }
            else
            {
                file.Write(Convert.ToSingle(value));
            }
        }
    }

    /// <summary>A text that means itself.</summary>
    internal sealed class Written
    {
        public Written(string text) => Text = text;

        public string Text { get; }
    }

    /// <summary>Two operands and what is done with them.</summary>
    internal sealed class Sum
    {
        private static readonly string[] OPERATORS =
            { "", "||", "&&", "^^", ">", "<", ">=", "<=", "==", "+", "-", "*", "/", "!=" };

        public Sum(object left, string sign, object right)
        {
            Left = left;
            Right = right;
            Operator = Array.IndexOf(OPERATORS, sign);
            if (Operator < 1)
            {
                throw new ArgumentException(sign);
            }
        }

        public object Left { get; }

        public int Operator { get; }

        public object Right { get; }
    }

    /// <summary>A command of a made-up switch.</summary>
    internal sealed class Command
    {
        private Command(int kind, string text = null, object expression = null, params object[] parameters)
        {
            Kind = kind;
            Text = text;
            Expression = expression;
            Parameters = parameters;
        }

        public int Kind { get; }

        public string Text { get; }

        public object Expression { get; }

        public object[] Parameters { get; }

        public Command[] Held { get; private set; } = Array.Empty<Command>();

        public Command[] Otherwise { get; private set; } = Array.Empty<Command>();

        public static Command Of(int kind, string text) => new Command(kind, text);

        public static Command If(object condition, params Command[] held) =>
            new Command(1, null, condition) { Held = held };

        public static Command While(object condition, params Command[] held) =>
            new Command(11, null, condition) { Held = held };

        public static Command Set(string name, object value) => new Command(2, name, value);

        public static Command SetText(string text, params object[] parameters) =>
            new Command(3, text, null, parameters);

        public static Command Goto(string entry) => new Command(4, entry);

        public static Command Gosub(string entry) => new Command(5, entry);

        public static Command Console(string line, params object[] parameters) =>
            new Command(6, line, null, parameters);

        public static Command Target(string name) => new Command(8, name);

        public static Command PathTarget(string name) => new Command(9, name);

        public static Command Line(string line) => new Command(10, line);

        public static Command Scene(string text) => new Command(15, text);

        public static Command Close(string entry) => new Command(19, entry);

        public static Command Read(string file) => new Command(20, file);

        public Command Else(params Command[] otherwise)
        {
            Otherwise = otherwise;
            return this;
        }
    }

    /// <summary>Records of a made-up window.</summary>
    internal static class Record
    {
        public static DialogFile.Act<BinaryWriter> Title(
            string text, object condition = null, params object[] values) => Line('T', text, condition, values);

        public static DialogFile.Act<BinaryWriter> Body(
            string text, object condition = null, params object[] values) => Line('B', text, condition, values);

        public static DialogFile.Act<BinaryWriter> Choice(
            string text, string entry = null, object condition = null, params object[] values) => file =>
        {
            Line('C', text, condition, values)(file);
            file.Write(entry == null ? 0 : DialogFile.Number(entry));
        };

        /// <summary>The numbers are left, top, alpha, red, green and blue; null for one that is left out.</summary>
        public static DialogFile.Act<BinaryWriter> Print(
            string text, string font, object[] numbers, object condition = null, params object[] values) => file =>
        {
            file.Write((byte)'P');
            WriteAll(file, numbers, 6);
            DialogFile.WriteText(file, font);
            DialogFile.WriteText(file, text);
            DialogFile.WriteExpression(file, condition);
            DialogFile.WriteParameters(file, values);
        };

        /// <summary>The numbers are left, top, width and height; null for one that is left out.</summary>
        public static DialogFile.Act<BinaryWriter> Picture(
            string name, object[] numbers, bool isBehind = false, object condition = null) => file =>
        {
            file.Write((byte)'I');
            DialogFile.WriteExpression(file, condition);
            DialogFile.WriteText(file, name);
            WriteAll(file, numbers, 4);
            file.Write(isBehind ? 1 : 0);
        };

        /// <summary>Left, top, width and height; null for one that is left out.</summary>
        public static DialogFile.Act<BinaryWriter> Place(params object[] numbers) => file =>
        {
            file.Write((byte)'G');
            WriteAll(file, numbers, 4);
        };

        public static DialogFile.Act<BinaryWriter> Colors(params uint[] corners) => file =>
        {
            file.Write((byte)'D');
            Array.ForEach(corners, file.Write);
        };

        public static DialogFile.Act<BinaryWriter> Style(string name) => Text('W', name);

        public static DialogFile.Act<BinaryWriter> Font(string name) => Text('F', name);

        public static DialogFile.Act<BinaryWriter> Next(string entry) => Text('O', entry);

        /// <summary>A record with one text, by its letter.</summary>
        public static DialogFile.Act<BinaryWriter> Text(char letter, string text) => file =>
        {
            file.Write((byte)letter);
            DialogFile.WriteText(file, text);
        };

        public static DialogFile.Act<BinaryWriter> Flags(uint flags) => Whole('L', (int)flags);

        public static DialogFile.Act<BinaryWriter> First(string entry) => Whole('1', DialogFile.Number(entry));

        public static DialogFile.Act<BinaryWriter> Always(string entry) => Whole('2', DialogFile.Number(entry));

        public static DialogFile.Act<BinaryWriter> Last(string entry) => Whole('3', DialogFile.Number(entry));

        public static DialogFile.Act<BinaryWriter> With(string entry) => file =>
        {
            file.Write((byte)'H');
            DialogFile.WriteExpression(file, null);
            file.Write(DialogFile.Number(entry));
        };

        public static DialogFile.Act<BinaryWriter> Talk(
            string speakerPlays, string listenerPlays, string speaker, string listener, int listenerTurns,
            int speakerTurns) => file =>
        {
            file.Write((byte)'Y');
            foreach (string one in new[] { speakerPlays, listenerPlays, speaker, listener })
            {
                DialogFile.WriteText(file, one);
            }

            file.Write(listenerTurns);
            file.Write(speakerTurns);
        };

        public static DialogFile.Act<BinaryWriter> View(string kind, string from, string to, params short[] numbers) =>
            file =>
        {
            file.Write((byte)'M');
            foreach (string one in new[] { kind, from, to, null })
            {
                DialogFile.WriteText(file, one);
            }

            foreach (short one in numbers.Concat(Enumerable.Repeat((short)-32767, 12)).Take(12))
            {
                file.Write(one);
            }
        };

        private static DialogFile.Act<BinaryWriter> Whole(char letter, int number) => file =>
        {
            file.Write((byte)letter);
            file.Write(number);
        };

        private static DialogFile.Act<BinaryWriter> Line(
            char letter, string text, object condition, object[] values) => file =>
        {
            file.Write((byte)letter);
            DialogFile.WriteExpression(file, condition);
            DialogFile.WriteText(file, text);
            DialogFile.WriteParameters(file, values);
        };

        private static void WriteAll(BinaryWriter file, object[] numbers, int count)
        {
            for (int index = 0; index < count; index++)
            {
                DialogFile.WriteExpression(file, index < numbers.Length ? numbers[index] : null);
            }
        }
    }
}

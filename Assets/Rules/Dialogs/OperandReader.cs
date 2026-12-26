using System;
using System.Collections.Generic;
using System.IO;
using Overdue.Basics;

namespace Overdue.Dialogs
{
    /// <summary>Reads expressions, and the values with which texts are filled.</summary>
    internal static class OperandReader
    {
        // How an expression begins that is there.
        private const ulong IS_THERE = 1;

        // The types of what is no sum of its own.
        private const int SUM = 0;
        private const int NUMBER = 0x400;
        private const int NUMBER_NAME = 0x500;
        private const int WRITTEN = 0x1000;
        private const int TEXT_NAME = 0x1100;

        // Which bits of a node are its operator and the types of its two operands.
        private const int SIGN = 0xFF;
        private const int LEFT_TYPE = 0x1500;
        private const int RIGHT_TYPE = 0x2A00;

        private const ushort END_OF_VALUES = 0xFFFF;

        // The places in a tree.
        private const ulong ROOT = 1;
        private const ulong BELOW = 4;
        private const ulong LAST_PLACE = (ulong.MaxValue - 2) / BELOW;

        /// <returns>Null when there is none.</returns>
        /// <exception cref="InvalidDataException">It is none, or is cut off.</exception>
        public static Operand Expression(FileBytes file)
        {
            ulong begin = file.ULong();
            if (begin == 0)
            {
                return null;
            }

            FormatGuard.Require(begin == IS_THERE, "An expression does not begin like one.");
            Sum sum = Node(file, ROOT);
            FormatGuard.Require(file.ULong() == 0, "An expression does not end where it should.");
            return sum;
        }

        /// <exception cref="InvalidDataException">One of them is none, or they are cut off.</exception>
        public static IReadOnlyList<Operand> Values(FileBytes file)
        {
            ushort type = file.UShort();
            if (type == END_OF_VALUES)
            {
                return Array.Empty<Operand>();
            }

            var values = new List<Operand>();
            for (; type != END_OF_VALUES; type = file.UShort())
            {
                values.Add(Value(file, type));
            }

            return values;
        }

        private static Sum Node(FileBytes file, ulong place)
        {
            FormatGuard.Require(place <= LAST_PLACE, "An expression goes too deep.");
            int node = file.UShort();
            int sign = node & SIGN;
            if (sign < (int)Operator.Or || sign > (int)Operator.NotEqual)
            {
                throw new InvalidDataException($"There is no operator {sign}.");
            }

            Operand left = Below(file, node & LEFT_TYPE, place * BELOW + 1);
            Operand right = Below(file, (node & RIGHT_TYPE) >> 1, place * BELOW + 2);
            return new Sum((Operator)sign, left, right);
        }

        private static Operand Below(FileBytes file, int type, ulong place)
        {
            FormatGuard.Require(file.ULong() == place, "An operand is not in its place.");
            return type == SUM ? Node(file, place) : Value(file, type);
        }

        private static Operand Value(FileBytes file, int type) => type switch
        {
            NUMBER => new NumberOperand(file.Float()),
            NUMBER_NAME => new NumberName(file.TextOrEmpty()),
            WRITTEN => new TextOperand(file.TextOrEmpty()),
            TEXT_NAME => new TextName(file.TextOrEmpty()),
            _ => throw new InvalidDataException($"There is no type {type} of a value."),
        };
    }
}

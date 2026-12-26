using System;
using System.Globalization;

namespace Overdue.Dialogs
{
    /// <summary>What is done with two operands, by the numbers of the files.</summary>
    internal enum Operator
    {
        Or = 1,
        And = 2,
        OneOfBoth = 3,
        More = 4,
        Less = 5,
        NotLess = 6,
        NotMore = 7,
        Equal = 8,
        Plus = 9,
        Minus = 10,
        Times = 11,
        By = 12,
        NotEqual = 13,
    }

    /// <summary>Two operands and what is done with them.</summary>
    internal sealed class Sum : Operand
    {
        public Sum(Operator sign, Operand left, Operand right)
        {
            Sign = sign;
            Left = left;
            Right = right;
        }

        public Operator Sign { get; }

        public Operand Left { get; }

        public Operand Right { get; }

        public override double Number(Names names)
        {
            if (Left.IsText && Right.IsText && (Sign == Operator.Equal || Sign == Operator.NotEqual))
            {
                bool isSame = string.Equals(Left.Text(names), Right.Text(names), StringComparison.Ordinal);
                return Of(isSame == (Sign == Operator.Equal));
            }

            // Both, whatever the first one is, as reading one can draw from the dice.
            double left = Left.Number(names);
            double right = Right.Number(names);
            return WorkOut(left, right);
        }

        public override string Text(Names names) => Number(names).ToString(CultureInfo.InvariantCulture);

        public override Operand Renamed(Func<string, string> rename) =>
            new Sum(Sign, Left.Renamed(rename), Right.Renamed(rename));

        private static double Of(bool isSo) => isSo ? 1 : 0;

        private double WorkOut(double left, double right) => Sign switch
        {
            Operator.Or => Of(left != 0 || right != 0),
            Operator.And => Of(left != 0 && right != 0),
            Operator.OneOfBoth => Of((left != 0) != (right != 0)),
            Operator.More => Of(left > right),
            Operator.Less => Of(left < right),
            Operator.NotLess => Of(left >= right),
            Operator.NotMore => Of(left <= right),
            Operator.Equal => Of(left == right),
            Operator.NotEqual => Of(left != right),
            Operator.Plus => left + right,
            Operator.Minus => left - right,
            Operator.Times => left * right,
            _ => right != 0 ? left / right : 0,
        };
    }
}

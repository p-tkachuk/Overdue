using System;
using System.Collections.Generic;
using Overdue.Basics;

namespace Overdue.Dialogs
{
    /// <summary>The functions that dialogs can ask, as in "func_mod[many,7]".</summary>
    internal sealed class Functions
    {
        private const char BETWEEN = ',';
        private const double HALF_TURN = 180;

        private readonly Names names;
        private readonly Surroundings around;
        // Each gets the two parts of what is in its brackets.
        private readonly Dictionary<string, Func<string, string, double>> all;

        /// <param name="names">Asked for the numbers that a function is given.</param>
        public Functions(Names names, Surroundings around, PartyNames party)
        {
            this.names = names;
            this.around = around;
            all = new Dictionary<string, Func<string, string, double>>(StringComparer.OrdinalIgnoreCase)
            {
                ["func_mod"] = OfTwo((a, b) => WithoutRest(a, b, (whole, by) => whole % by)),
                ["func_div"] = OfTwo((a, b) => WithoutRest(a, b, (whole, by) => Math.Truncate(whole / by))),
                ["func_drand"] = OfTwo(Draw),
                ["func_trunc"] = OfOne(Math.Floor),
                ["func_ceil"] = OfOne(Math.Ceiling),
                ["func_abs"] = OfOne(Math.Abs),
                ["func_pow"] = OfTwo(Math.Pow),
                ["func_sqrt"] = OfOne(a => a < 0 ? -Math.Sqrt(-a) : Math.Sqrt(a)),
                ["func_dsin"] = OfOne(a => Math.Sin(a * Math.PI / HALF_TURN)),
                ["func_dcos"] = OfOne(a => Math.Cos(a * Math.PI / HALF_TURN)),
                ["func_atof"] = (a, b) => LeadingNumber.Of(names.TextOf(a)),
                ["func_cvar"] = (a, b) => around.Settings.Number(names.TextOf(a)),
                ["func_charinparty"] = (a, b) => party.Of(names.TextOf(a)),
                ["func_charindexinparty"] = OfOne(a => party.Of(Whole.Of(a))),
            };
        }

        /// <param name="name">Without blanks round it.</param>
        /// <returns>False when it is no function.</returns>
        public bool TryWorkOut(string name, out double number)
        {
            number = 0;
            if (!Bracketed.TryRead(name, out Bracketed parts) || !all.TryGetValue(parts.Head, out var function))
            {
                return false;
            }

            string inside = Filling.Fill(parts.Inside, names);
            int between = inside.IndexOf(BETWEEN);
            number = between < 0
                ? function(inside, string.Empty)
                : function(inside.Substring(0, between), inside.Substring(between + 1));
            return true;
        }

        // 0 when nothing can be divided by the second one. Adding 0 makes a plain one of a 0 with a minus.
        private static double WithoutRest(double a, double b, Func<double, double, double> divide)
        {
            double by = Math.Truncate(b);
            return by == 0 ? 0 : divide(Math.Truncate(a), by) + 0.0;
        }

        private Func<string, string, double> OfOne(Func<double, double> function) =>
            (a, b) => function(names.Number(a));

        private Func<string, string, double> OfTwo(Func<double, double, double> function) => (a, b) =>
        {
            double first = names.Number(a);
            return function(first, names.Number(b));
        };

        // Both ends can come out.
        private double Draw(double from, double to)
        {
            int lowest = Whole.Of(from);
            long count = (long)Whole.Of(to) - lowest + 1;
            return count <= 1 ? lowest : lowest + around.Dice.Below((int)Math.Min(count, int.MaxValue));
        }
    }
}

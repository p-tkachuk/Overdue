using System;
using System.Numerics;
using Overdue.Basics;

namespace Overdue.Levels
{
    /// <summary>
    /// The fields of a line of the game's table, by their numbers from 1 on. Those with nothing in them are not
    /// counted. A line may end early: what is missing is empty, and as a number 0.
    /// </summary>
    internal readonly struct KindFields
    {
        private const char BAR = '|';

        private readonly string[] fields;

        public KindFields(string line)
        {
            fields = line.Split(BAR, StringSplitOptions.RemoveEmptyEntries);
        }

        public bool Has(int number) => number <= fields.Length;

        public string Text(int number) => Has(number) ? fields[number - 1] : string.Empty;

        public float Number(int number) => (float)LeadingNumber.Of(Text(number));

        /// <param name="first">The number of the first of three fields.</param>
        public Vector3 Vector(int first) => new Vector3(Number(first), Number(first + 1), Number(first + 2));
    }
}

using System;
using Overdue.Basics;

namespace Overdue.Skills
{
    /// <summary>One part of what a record says that it drops, such as "50%Salve=1~3".</summary>
    internal readonly struct DropPart
    {
        /// <summary>The percent of what is there for certain.</summary>
        public const int CERTAIN = 100;

        private const string MONEY = "money";
        private const char AFTER_PERCENT = '%';
        private const char BEFORE_AMOUNT = '=';
        private const char BEFORE_END = '~';

        private DropPart(string name, bool isMoney, int percent, int least, int end)
        {
            Name = name;
            IsMoney = isMoney;
            Percent = percent;
            Least = least;
            End = end;
        }

        /// <summary>The name of a record, in any case. There may be no such record.</summary>
        public string Name { get; }

        /// <summary>Whether it is money, and no thing.</summary>
        public bool IsMoney { get; }

        /// <summary>The chance that it is there.</summary>
        public int Percent { get; }

        /// <summary>How many there are at least.</summary>
        public int Least { get; }

        /// <summary>There are always fewer than this, but for <see cref="Least"/>.</summary>
        public int End { get; }

        /// <param name="isAlone">Whether it stands by itself. In brackets there is no money.</param>
        public static DropPart Read(string text, bool isAlone)
        {
            int percent = CERTAIN;
            int nameFrom = text.IndexOf(AFTER_PERCENT) + 1;
            if (nameFrom > 0)
            {
                percent = Whole(text);
            }

            int nameEnd = text.IndexOf(BEFORE_AMOUNT, nameFrom);
            int least = 1;
            int end = 1;
            if (nameEnd < 0)
            {
                nameEnd = text.Length;
            }
            else
            {
                string amount = text.Substring(nameEnd + 1);
                least = Whole(amount);
                end = Whole(amount.Substring(amount.IndexOf(BEFORE_END) + 1));
            }

            string name = text.Substring(nameFrom, nameEnd - nameFrom).Trim();
            bool isMoney = isAlone && name.Equals(MONEY, StringComparison.OrdinalIgnoreCase);
            return new DropPart(name, isMoney, percent, least, end);
        }

        /// <summary>The same, and there for certain.</summary>
        public DropPart ForCertain() => new DropPart(Name, IsMoney, CERTAIN, Least, End);

        private static int Whole(string text) => (int)LeadingNumber.Of(text);
    }
}

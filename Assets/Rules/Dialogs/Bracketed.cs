namespace Overdue.Dialogs
{
    /// <summary>A name with something in brackets behind it: an element of an array, or a function.</summary>
    internal readonly struct Bracketed
    {
        private const char OPEN = '[';
        private const char CLOSE = ']';

        private Bracketed(string head, string inside)
        {
            Head = head;
            Inside = inside;
        }

        /// <summary>What stands before the brackets.</summary>
        public string Head { get; }

        /// <summary>As it is written. There can be brackets in it.</summary>
        public string Inside { get; }

        /// <returns>False for a name without them.</returns>
        public static bool TryRead(string name, out Bracketed parts)
        {
            int open = name.IndexOf(OPEN);
            int close = open < 0 ? -1 : name.LastIndexOf(CLOSE);
            bool isOne = open > 0 && close > open;
            parts = isOne
                ? new Bracketed(name.Substring(0, open), name.Substring(open + 1, close - open - 1)) : default;
            return isOne;
        }
    }
}

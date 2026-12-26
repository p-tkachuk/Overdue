namespace Overdue.Dialogs
{
    /// <summary>
    /// Reads which entry a text means, such as "12:0100" or "120100", with a comment behind it or not.
    /// </summary>
    internal static class EntryNumbers
    {
        /// <summary>That of no entry.</summary>
        public const int NONE = 0;

        private const char BETWEEN = ':';
        private const double IN_A_BANK = 10_000;

        /// <returns><see cref="NONE"/> for a text that means no entry.</returns>
        public static int Of(string text, Names names)
        {
            string filled = Filling.Fill(text, names);
            int between = filled.IndexOf(BETWEEN);
            if (between < 0)
            {
                return Whole.Of(filled);
            }

            int bank = Whole.Of(filled.Substring(0, between));
            return Whole.Of(bank * IN_A_BANK + Whole.Of(filled.Substring(between + 1)));
        }
    }
}

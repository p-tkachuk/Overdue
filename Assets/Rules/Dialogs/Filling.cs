using System.Text;

namespace Overdue.Dialogs
{
    /// <summary>Puts numbers into a text where it has their names, as in "door$which$".</summary>
    internal static class Filling
    {
        private const char SIGN = '$';

        /// <summary>The text with every name filled in, cut to a whole number. A single sign stays.</summary>
        public static string Fill(string text, Names names)
        {
            int begin = text.IndexOf(SIGN);
            if (begin < 0)
            {
                return text;
            }

            var filled = new StringBuilder();
            int at = 0;
            for (; begin >= 0; begin = text.IndexOf(SIGN, at))
            {
                int end = text.IndexOf(SIGN, begin + 1);
                if (end < 0)
                {
                    break;
                }

                if (end == begin + 1)
                {
                    // No name is in between. The second one can be the first of others.
                    filled.Append(text, at, end - at);
                    at = end;
                    continue;
                }

                filled.Append(text, at, begin - at);
                filled.Append(Whole.Write(Whole.Of(names.Number(text.Substring(begin + 1, end - begin - 1)))));
                at = end + 1;
            }

            return filled.Append(text, at, text.Length - at).ToString();
        }
    }
}

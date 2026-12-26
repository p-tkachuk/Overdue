using System;
using System.Collections.Generic;
using Overdue.Asking;
using Overdue.Timing;

namespace Overdue.Dialogs
{
    /// <summary>The pictures that a dialog gives the pointer: one, or several that follow each other.</summary>
    internal sealed class PointerPictures
    {
        private const string OWN = "default";
        private const string FOLDER = "graphics/";
        private const string OUTSIDE = "../";
        private const int MILLISECONDS = 1000;

        private readonly IDialogWindows windows;
        private readonly Clock clock;

        private List<string> pictures = new List<string>();

        // How long each is seen; 0 when the first one stays.
        private int time;

        // Since they were given, in milliseconds.
        private double passed;

        public PointerPictures(IDialogWindows windows, Clock clock)
        {
            this.windows = windows;
            this.clock = clock;
        }

        /// <summary>The command: names of pictures, and how many of them are to be seen in a second.</summary>
        public void Set(IDialogsRun dialogs, ICall call)
        {
            var named = new List<string>();
            int? rate = null;
            for (int index = 0; index < call.Count; index++)
            {
                string word = call.Text(index);
                if (word.Length == 0)
                {
                    return;
                }

                if (string.Equals(word, OWN, StringComparison.OrdinalIgnoreCase))
                {
                    Reset();
                    return;
                }

                if (IsDigit(word[0]))
                {
                    rate ??= call.Whole(index);
                }
                else
                {
                    named.Add(PathOf(word));
                }
            }

            if (named.Count > 0)
            {
                Show(named, rate ?? 0);
            }
        }

        /// <summary>The pointer has its own picture.</summary>
        public void Reset()
        {
            time = 0;
            windows.PointerPicture = null;
        }

        /// <summary>Goes on by the time that has really passed.</summary>
        public void Frame()
        {
            if (time > 0)
            {
                passed += (double)clock.RealSeconds * MILLISECONDS;
                windows.PointerPicture = pictures[(int)((long)(passed / time) % pictures.Count)];
            }
        }

        private void Show(List<string> named, int rate)
        {
            pictures = named;
            passed = 0.0;
            time = rate > 0 ? Math.Max(1, MILLISECONDS / rate) : 0;
            windows.PointerPicture = named[0];
        }

        private static string PathOf(string word)
        {
            string path = GamePath.Of(word);
            return path.StartsWith(OUTSIDE, StringComparison.Ordinal)
                ? path.Substring(OUTSIDE.Length) : FOLDER + path;
        }

        private static bool IsDigit(char letter) => letter >= '0' && letter <= '9';
    }
}

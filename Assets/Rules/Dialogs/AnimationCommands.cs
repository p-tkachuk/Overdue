using System;
using System.Collections.Generic;
using Overdue.Asking;
using Overdue.Painting;

namespace Overdue.Dialogs
{
    /// <summary>
    /// The commands that send a moving picture to one of its frames. They know pictures by numbers, which are good as
    /// long as the program runs, whatever story is played.
    /// </summary>
    internal sealed class AnimationCommands
    {
        private const int WORDS = 2;

        private readonly IPainter painter;

        // The path of each number, from 1 on, and the other way round.
        private readonly List<string> paths = new List<string>();
        private readonly Dictionary<string, int> numbers =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public AnimationCommands(IPainter painter)
        {
            this.painter = painter;
        }

        /// <summary>Answers the number of a picture.</summary>
        public void Find(IDialogsRun dialogs, ICall call)
        {
            string path = GamePath.Of(call.Text(1));
            if (call.Count < WORDS || path.Length == 0)
            {
                return;
            }

            if (!numbers.TryGetValue(path, out int number))
            {
                paths.Add(path);
                number = paths.Count;
                numbers.Add(path, number);
            }

            call.Answer(0, number);
        }

        public void GoTo(IDialogsRun dialogs, ICall call)
        {
            int number = call.Whole(0);
            if (call.Count >= WORDS && number > 0 && number <= paths.Count)
            {
                painter.GoTo(paths[number - 1], call.Whole(1));
            }
        }
    }
}

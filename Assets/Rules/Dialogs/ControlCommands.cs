using System;
using System.Collections.Generic;
using Overdue.Asking;
using Overdue.Painting;

namespace Overdue.Dialogs
{
    /// <summary>The commands that make controls, change them and take them away, by their labels.</summary>
    internal sealed class ControlCommands
    {
        // The words of a line that makes one, before its properties.
        private const int KIND = 0;
        private const int LABEL = 1;
        private const int X = 2;
        private const int Y = 3;
        private const int PROPERTIES = 4;

        private readonly IControlBoard board;
        private readonly ControlProperties properties;
        private readonly Dictionary<string, MadeControl> made =
            new Dictionary<string, MadeControl>(StringComparer.Ordinal);

        public ControlCommands(IControlBoard board, ControlProperties properties)
        {
            this.board = board;
            this.properties = properties;
        }

        public void Create(IDialogsRun dialogs, ICall call)
        {
            List<ControlWord> words = ControlWord.Part(call.Rest);
            if (words.Count < PROPERTIES || made.ContainsKey(words[LABEL].Plain))
            {
                return;
            }

            MadeControl control = MadeControl.Of(
                words[KIND].Plain, Whole.Of(dialogs.Number(words[X].Plain)), Whole.Of(dialogs.Number(words[Y].Plain)),
                dialogs);
            if (control == null)
            {
                return;
            }

            // It is there before its properties count, as one of them gives it the keys.
            made.Add(words[LABEL].Plain, control);
            board.Add(control.Control);
            for (int index = PROPERTIES; index < words.Count; index++)
            {
                properties.Set(dialogs, control, words[index], isNew: true);
            }
        }

        public void Modify(IDialogsRun dialogs, ICall call)
        {
            List<ControlWord> words = ControlWord.Part(call.Rest);
            if (words.Count > 0 && made.TryGetValue(words[0].Plain, out MadeControl control))
            {
                for (int index = 1; index < words.Count; index++)
                {
                    properties.Set(dialogs, control, words[index], isNew: false);
                }
            }
        }

        public void Remove(IDialogsRun dialogs, ICall call)
        {
            List<ControlWord> words = ControlWord.Part(call.Rest);
            if (words.Count > 0 && made.Remove(words[0].Plain, out MadeControl control))
            {
                board.Remove(control.Control);
            }
        }

        /// <summary>Takes away all that these commands have made, and nothing else.</summary>
        public void RemoveAll()
        {
            foreach (MadeControl one in made.Values)
            {
                board.Remove(one.Control);
            }

            made.Clear();
        }
    }
}

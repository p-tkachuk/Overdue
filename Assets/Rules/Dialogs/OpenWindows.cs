using System.Collections.Generic;
using Overdue.Holding;
using Overdue.Stories;

namespace Overdue.Dialogs
{
    /// <summary>
    /// The windows that are open: how they open and close, and what runs meanwhile. Which they are stands in the story.
    /// </summary>
    internal sealed class OpenWindows
    {
        private const string SUBTITLES = "subtitles";

        private const WindowFlags LEAVES_LEADER = WindowFlags.Subtitle | WindowFlags.Backdrop | WindowFlags.Aside;

        private readonly Surroundings around;
        private readonly Story story;
        private readonly OpenDialogs open;
        private readonly Entries entries;
        private readonly Names names;
        private readonly EntryRunner runner;
        private readonly HashSet<int> closing = new HashSet<int>();

        public OpenWindows(Surroundings around, Story story, Entries entries, Names names, EntryRunner runner)
        {
            this.around = around;
            this.story = story;
            open = story.Open;
            this.entries = entries;
            this.names = names;
            this.runner = runner;
        }

        /// <summary>The number of the one whose entry of every frame runs now; 0 for none.</summary>
        public int InTurn { get; private set; }

        /// <summary>
        /// Opens one. All of this happens also when no place is free, or when it is closed by what runs meanwhile.
        /// </summary>
        public void Open(WindowEntry window)
        {
            int place = open.Find(window.Number);
            place = place < 0 ? FreePlace() : place;
            if (place >= 0)
            {
                open.Put(place, new OpenWindow(window.Number, story.Played));
            }

            TakeLeader(window);
            runner.Run(window.First);
            if (window.Talk != null)
            {
                around.Acting.Begin(window.Number, window.Talk);
            }

            if (window.View != null)
            {
                around.Acting.Look(window.Number, window.Talk, window.View);
            }

            foreach (int other in window.Others)
            {
                if (entries.FindWindow(other) != null)
                {
                    runner.Run(other);
                }
            }
        }

        /// <summary>Closes one, if it is open and not about to be closed.</summary>
        public void Close(int number)
        {
            if (open.Find(number) < 0 || !closing.Add(number))
            {
                return;
            }

            try
            {
                if (entries.FindWindow(number) is WindowEntry window)
                {
                    Close(window);
                }
            }
            finally
            {
                closing.Remove(number);
            }

            // Not before: until here others find it open. A file that was read meanwhile can have taken it away.
            Drop(open.Find(number));
        }

        /// <summary>Closes all that are there when it gets to their places.</summary>
        public void CloseAll()
        {
            for (int place = 0; place < OpenDialogs.PLACES; place++)
            {
                Close(open.Windows[place].Number);
            }
        }

        /// <summary>Lets go of all as the level is left. Nothing runs.</summary>
        public void DropAll()
        {
            for (int place = 0; place < OpenDialogs.PLACES; place++)
            {
                Drop(place);
            }

            around.Holds.LetGo(Holder.Talk, Things.Leader);
        }

        /// <summary>Has those of a save go on. A place without a window is emptied.</summary>
        public void GoOnFromSave()
        {
            for (int place = 0; place < OpenDialogs.PLACES; place++)
            {
                if (entries.FindWindow(open.Windows[place].Number) is WindowEntry window)
                {
                    TakeLeader(window);
                }
                else
                {
                    Drop(place);
                }
            }
        }

        /// <summary>Runs what the windows do in every frame.</summary>
        public void RunAlways()
        {
            try
            {
                for (int place = 0; place < OpenDialogs.PLACES; place++)
                {
                    if (entries.FindWindow(open.Windows[place].Number) is WindowEntry window)
                    {
                        InTurn = window.Number;
                        runner.Run(window.Always);
                    }
                }
            }
            finally
            {
                InTurn = 0;
            }
        }

        /// <summary>What they show now, by their places.</summary>
        public IReadOnlyList<WindowPage> Pages()
        {
            var pages = new List<WindowPage>();
            foreach (OpenWindow one in open.Windows)
            {
                if (entries.FindWindow(one.Number) is WindowEntry window)
                {
                    pages.Add(PageMaker.Make(window, one.Opened, names));
                }
            }

            return pages;
        }

        /// <summary>Closes a window and runs what is behind one of its choices, if it shows that.</summary>
        public void Choose(int number, int choice)
        {
            WindowEntry window = FindOpen(number);
            if (window != null && choice >= 0 && choice < window.Choices.Count
                && PageMaker.IsShown(window.Choices[choice].Text.Condition, names))
            {
                Close(number);
                runner.Run(window.Choices[choice].Entry);
            }
        }

        /// <summary>Closes a window and runs the entry that follows it, if it shows no choice.</summary>
        public void GoOn(int number)
        {
            WindowEntry window = FindOpen(number);
            if (window != null && !window.Choices.Exists(one => PageMaker.IsShown(one.Text.Condition, names)))
            {
                int next = window.Next == null ? EntryNumbers.NONE : EntryNumbers.Of(window.Next, names);
                Close(number);
                runner.Run(next);
            }
        }

        // All but freeing its place.
        private void Close(WindowEntry window)
        {
            if (window.Talk != null)
            {
                around.Acting.End(window.Number, window.Talk);
            }

            if (window.View != null)
            {
                around.Acting.LookBack(window.Number, window.View);
            }

            runner.Run(window.Last);
            window.Others.ForEach(Close);
            if (!window.Has(WindowFlags.TakesNobody | WindowFlags.LetsNobodyGo | LEAVES_LEADER)
                && !IsLeaderKept(window.Number))
            {
                around.Holds.LetGo(Holder.Talk, Things.Leader);
            }
        }

        private void TakeLeader(WindowEntry window)
        {
            if (!window.Has(WindowFlags.TakesNobody | LEAVES_LEADER))
            {
                around.Holds.Take(Holder.Talk, Things.Leader);
            }
        }

        // Whether another window than this one keeps him.
        private bool IsLeaderKept(int number)
        {
            bool haveSubtitles = around.Settings.Number(SUBTITLES) != 0;
            foreach (OpenWindow one in open.Windows)
            {
                if (one.Number != number && entries.FindWindow(one.Number) is WindowEntry other
                    && !other.Has(WindowFlags.Backdrop | WindowFlags.Aside)
                    && (haveSubtitles || !other.Has(WindowFlags.Subtitle)))
                {
                    return true;
                }
            }

            return false;
        }

        private WindowEntry FindOpen(int number) => open.Find(number) < 0 ? null : entries.FindWindow(number);

        // -1 when all are taken.
        private int FreePlace()
        {
            for (int place = 0; place < OpenDialogs.PLACES; place++)
            {
                if (open.Windows[place].Number == 0)
                {
                    return place;
                }
            }

            return -1;
        }

        private void Drop(int place)
        {
            if (place >= 0)
            {
                open.Put(place, default);
            }
        }
    }
}

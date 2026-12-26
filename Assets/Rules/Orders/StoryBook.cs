using System;
using Overdue.Asking;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>
    /// Adds commands to a table so that each goes to the story that began last. One does nothing before the first
    /// story, and when its line has too few words.
    /// </summary>
    internal sealed class StoryBook
    {
        private readonly ICommands table;
        private readonly Func<BegunStory> begun;
        private readonly Whom whom;

        /// <param name="begun">Gives the story that the commands go to; null before the first one.</param>
        public StoryBook(ICommands table, Func<BegunStory> begun, Whom whom)
        {
            this.table = table;
            this.begun = begun;
            this.whom = whom;
        }

        /// <param name="words">How many words the line has at least, behind the name of the command.</param>
        public void Add(string name, int words, Action<BegunStory, ICall> order) =>
            table.Add(name, call =>
            {
                BegunStory story = begun();
                if (story != null && call.Count >= words)
                {
                    order(story, call);
                }
            });

        /// <summary>A command whose first word is the name of a character. When that is nobody it is logged.</summary>
        public void AddForSomebody(string name, int words, Action<BegunStory, Member, ICall> order) =>
            Add(name, words, (story, call) =>
            {
                Member who = Whom.ByName(story.Party, call.Text(0));
                if (IsSomebody(story, who, call))
                {
                    order(story, who, call);
                }
            });

        /// <summary>The same for a word that can also be a number of somebody in the level.</summary>
        /// <param name="otherwise">What happens for nobody, beside the line in the log; null for nothing.</param>
        public void AddForNumbered(
            string name, int words, Action<BegunStory, Member, ICall> order, Action<ICall> otherwise = null) =>
            Add(name, words, (story, call) =>
            {
                Member who = whom.ByNameOrNumber(story.Party, call, 0);
                if (IsSomebody(story, who, call))
                {
                    order(story, who, call);
                }
                else
                {
                    otherwise?.Invoke(call);
                }
            });

        private static bool IsSomebody(BegunStory story, Member who, ICall call)
        {
            if (who == null)
            {
                story.Mistakes.Tell(call, "finds no character", call.Text(0));
            }

            return who != null;
        }
    }
}

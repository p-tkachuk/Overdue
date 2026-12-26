using Overdue.Asking;
using Overdue.Shops;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>The commands on quests, and on what experience is worth.</summary>
    internal sealed class QuestOrders
    {
        // How a quest stands, as dialogs know it.
        private const int UNKNOWN = 0;
        private const int GIVEN = 1;
        private const int DONE = 2;

        private readonly IQuests quests;

        public QuestOrders(IQuests quests) => this.quests = quests;

        public void AddTo(StoryBook book)
        {
            book.Add("add_quest", 1, Give);
            book.Add("complete_quest", 1, (story, call) => quests.Complete(story.Story, call.Text(0)));
            book.Add("cancel_quest", 1, (story, call) => quests.Cancel(story.Story.Quests, call.Text(0)));
            book.Add("is_quest_done", 2, (story, call) =>
                call.Answer(1, StateOf(story.Story.Quests.Find(call.Text(0)))));
            book.Add("applylevelconfiguration", 1, SetWorth);
        }

        private static int StateOf(Quest quest) => quest == null ? UNKNOWN : quest.IsDone ? DONE : GIVEN;

        private void Give(BegunStory story, ICall call)
        {
            quests.Give(story.Story.Quests, call.Text(0));
            story.HasNews = true;
        }

        private void SetWorth(BegunStory story, ICall call)
        {
            string name = call.Text(0);
            if (!quests.SetWorth(story.Story.Worth, name))
            {
                story.Mistakes.Tell(call, "finds no level's record", name);
            }
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using Overdue.Asking;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>The commands on the battles that have been fought.</summary>
    internal static class BattleOrders
    {
        private const string ALL = "*";

        // By this word a map says to which battle somebody belongs.
        private const string BATTLE = "battlegroupname";

        public static void AddTo(StoryBook book)
        {
            book.Add("have_fought_battle", 2, (story, call) =>
                call.AnswerYes(1, IsFought(story.Story, call.Text(0))));
            AddForgettingTo(book);
        }

        /// <summary>The one that the console has too.</summary>
        public static void AddForgettingTo(StoryBook book) =>
            book.Add("resetbattle", 1, (story, call) => Forget(story.Story, call.Text(0)));

        private static bool IsFought(Story story, string name) =>
            story.Fought.Any(one => StoryWords.IsSame(one.Name, name));

        private static void Forget(Story story, string name)
        {
            IList<FoughtBattle> fought = story.Fought;
            for (int index = fought.Count - 1; index >= 0; index--)
            {
                string battle = fought[index].Name;
                if (name == ALL || StoryWords.IsSame(battle, name))
                {
                    fought.RemoveAt(index);
                    BringBack(story.Gone.All, battle);
                }
            }
        }

        // Whoever was beaten in a battle stands there again when his map is entered.
        private static void BringBack(IList<GoneThings> gone, string battle)
        {
            for (int index = gone.Count - 1; index >= 0; index--)
            {
                if (StoryWords.IsSame(gone[index].Key, BATTLE) && StoryWords.IsSame(gone[index].Value, battle))
                {
                    gone.RemoveAt(index);
                }
            }
        }
    }
}

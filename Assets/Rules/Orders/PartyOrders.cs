using System;
using System.Collections.Generic;
using Overdue.Asking;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>The commands that ask who is in the party. They go by the order in which the members joined.</summary>
    internal static class PartyOrders
    {
        public static void AddTo(StoryBook book)
        {
            book.Add("check_party_size", 1, (story, call) => call.Answer(0, story.Party.Members.Count));
            book.Add("place_in_party", 2, (story, call) =>
                call.Answer(1, PlaceOf(story.Party.Members, call.Text(0))));
            book.Add("get_party_order", 1, AnswerNames);
        }

        // From 1 on; 0 for one who is not in it.
        private static int PlaceOf(IList<Member> members, string name)
        {
            for (int index = 0; index < members.Count; index++)
            {
                if (StoryWords.IsSame(members[index].Name, name))
                {
                    return index + 1;
                }
            }

            return 0;
        }

        private static void AnswerNames(BegunStory story, ICall call)
        {
            IList<Member> members = story.Party.Members;
            for (int index = 0; index < Math.Min(Party.MOST, Math.Min(members.Count, call.Count)); index++)
            {
                call.Answer(index, members[index].Name);
            }
        }
    }
}

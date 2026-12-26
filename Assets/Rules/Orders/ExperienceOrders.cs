using Overdue.Asking;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>The commands on experience and levels.</summary>
    internal sealed class ExperienceOrders
    {
        // A dialog gives no level below or above these. What lies between the highest one and the next is still given.
        private const int LOWEST = 1;
        private const int HIGHEST = 99;

        private readonly IMembers members;

        public ExperienceOrders(IMembers members) => this.members = members;

        public void AddTo(StoryBook book)
        {
            book.AddForSomebody("add_xp", 2, (story, who, call) => members.Gain(who, call.Whole(1)));
            book.AddForSomebody("forceplayerlevel", 2, SetLevel);
            book.Add("setpartylevel", 1, SetLevelOfAll);
            book.Add("clamppartyleveltominimum", 1, RaiseAll);
        }

        private void SetLevel(BegunStory story, Member who, ICall call)
        {
            int level = call.Whole(1);
            if (level >= LOWEST && level <= HIGHEST)
            {
                members.SetLevel(who, level);
            }
        }

        private void SetLevelOfAll(BegunStory story, ICall call)
        {
            int level = call.Whole(0);
            foreach (Member member in story.Party.Members)
            {
                members.SetLevel(member, level);
            }
        }

        private void RaiseAll(BegunStory story, ICall call)
        {
            var level = (float)call.Number(0);
            if (level >= LOWEST && level < HIGHEST + 1)
            {
                members.RaiseAll(story.Party, level);
            }
        }
    }
}

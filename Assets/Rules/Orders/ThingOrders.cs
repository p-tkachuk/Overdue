using System.Linq;
using Overdue.Asking;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>The commands on what the party carries and wears.</summary>
    internal sealed class ThingOrders
    {
        private const string NOT_CARRIED = "finds nothing carried by the name";

        private readonly IThings things;

        public ThingOrders(IThings things) => this.things = things;

        public void AddTo(StoryBook book)
        {
            book.Add("addnew_to_inventory", 1, Give);
            book.Add("remove_from_inventory", 1, Take);
            book.Add("is_in_inventory", 2, (story, call) =>
                call.Answer(1, story.Party.Carried(call.Text(0))?.Count ?? 0));
            book.Add("is_equipped", 2, (story, call) => call.AnswerYes(1, IsWorn(story.Party, call.Text(0))));
            book.Add("equip_item", 1, PutOnLeader);

            // Ours, for mended dialogs: carried or worn, also by somebody who is not in the party now.
            book.Add("is_owned", 2, (story, call) => call.AnswerYes(1, story.Party.Owned(call.Text(0)) > 0));
        }

        private static int CountIn(ICall call) => call.Count > 1 ? call.Whole(1) : 1;

        private static bool IsWorn(Party party, string name) =>
            party.Members.Any(one => one.Worn.Any(thing => StoryWords.IsSame(thing.Name, name)));

        private void Give(BegunStory story, ICall call)
        {
            string name = call.Text(0);
            if (!things.Give(story.Party, name, CountIn(call)))
            {
                story.Mistakes.Tell(call, "finds no thing", name);
            }
        }

        private void Take(BegunStory story, ICall call)
        {
            string name = call.Text(0);
            if (story.Party.Carried(name) == null)
            {
                story.Mistakes.Tell(call, NOT_CARRIED, name);
            }

            things.Take(story.Party, name, CountIn(call));
        }

        private void PutOnLeader(BegunStory story, ICall call)
        {
            Party party = story.Party;
            if (party.Leader == null)
            {
                return;
            }

            string name = call.Text(0);
            Thing carried = party.Carried(name);
            if (carried == null)
            {
                story.Mistakes.Tell(call, NOT_CARRIED, name);
            }
            else
            {
                things.PutOn(party, party.Leader, carried);
            }
        }
    }
}

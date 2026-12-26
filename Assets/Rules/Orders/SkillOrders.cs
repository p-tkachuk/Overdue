using System.Linq;
using Overdue.Asking;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>
    /// The commands on skills. Those of a battle count whoever has them, those of the world only of the members.
    /// </summary>
    internal sealed class SkillOrders
    {
        private const int NOBODY_HAS_IT = -1;

        private readonly IMembers members;

        public SkillOrders(IMembers members) => this.members = members;

        public void AddTo(StoryBook book)
        {
            book.Add("add_battle_skill", 1, Learn);
            book.Add("remove_battle_skill", 1, (story, call) => members.Forget(story.Party, call.Text(0)));
            book.Add("is_skill_acquired", 2, (story, call) => call.AnswerYes(1, Has(story.Party, call.Text(0))));
            book.Add("get_world_skill_level", 2, (story, call) =>
                call.Answer(1, Find(story.Party, call.Text(0)) is WorldSkill skill
                    ? WholeNumber.Of(skill.Level) : NOBODY_HAS_IT));
            book.Add("set_world_skill_level", 2, SetLevel);
        }

        private static bool Has(Party party, string skill) =>
            party.Everybody.Any(one => one.Skills.Any(own => StoryWords.IsSame(own, skill)));

        // That of the first member who has it, also when another has more.
        private static WorldSkill Find(Party party, string name) =>
            party.Members.Select(one => one.WorldSkill(name)).FirstOrDefault(skill => skill != null);

        private static void SetLevel(BegunStory story, ICall call)
        {
            if (Find(story.Party, call.Text(0)) is WorldSkill skill)
            {
                skill.Level = call.Whole(1);
            }
        }

        private void Learn(BegunStory story, ICall call)
        {
            string name = call.Text(0);
            if (!members.Learn(story.Party, name))
            {
                story.Mistakes.Tell(call, "finds no skill, or nobody to learn it, for", name);
            }
        }
    }
}

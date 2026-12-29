using System.Linq;
using Overdue.Asking;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>
    /// The commands on the figures of a character. What a dialog sets is not kept within the most that somebody has:
    /// outside a battle that is done behind each frame, by <see cref="IMembers.Limit"/>.
    /// </summary>
    internal sealed class FigureOrders
    {
        private readonly IThings things;

        public FigureOrders(IThings things) => this.things = things;

        public void AddTo(StoryBook book)
        {
            book.AddForSomebody("getplayercurrenthp", 2, (story, who, call) => call.Answer(1, who.Health));
            book.AddForSomebody("setplayercurrenthp", 2, (story, who, call) => who.Health = AmountIn(call));
            book.AddForSomebody("setplayercurrentnrg", 2, (story, who, call) => who.Nrg = AmountIn(call));
            book.AddForSomebody("getplayercurrentbouge", 2, (story, who, call) => call.Answer(1, who.Bouge));
            book.AddForSomebody("setplayercurrentbouge", 2, (story, who, call) => who.Bouge = AmountIn(call));
            book.AddForNumbered("adjust_nrg", 2, (story, who, call) => things.AddNrg(who, call.Whole(1)));
            book.AddForNumbered("adjust_stat", 2, (story, who, call) =>
                things.Affect(who, things.Effects(call.Text(1))));
            book.AddForNumbered("check_stat", 3, AnswerSum, call => call.Answer(2, 0.0));
        }

        private static float AmountIn(ICall call) => (float)call.Number(1);

        private void AnswerSum(BegunStory story, Member who, ICall call)
        {
            string name = call.Text(1);
            float sum = things.EffectsOf(who).Where(one => StoryWords.IsSame(one.Name, name)).Sum(one => one.Amount);
            call.Answer(2, WholeNumber.Of(sum));
        }
    }
}

namespace Overdue.Orders
{
    /// <summary>The commands on the party's money, which keeps itself between nothing and the most.</summary>
    internal static class MoneyOrders
    {
        public static void AddTo(StoryBook book)
        {
            book.Add("check_money", 1, (story, call) => call.Answer(0, story.Party.Money));
            book.Add("set_money", 1, (story, call) => story.Party.Money = call.Whole(0));
            book.Add("add_money", 1, (story, call) => Add(story, call.Whole(0)));
            book.Add("remove_money", 1, (story, call) => Add(story, -call.Number(0)));
        }

        // What comes of it is cut, and not the amount.
        private static void Add(BegunStory story, double amount) =>
            story.Party.Money = WholeNumber.Of(story.Party.Money + amount);
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Overdue.Asking;
using Overdue.Holding;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>The commands for levels in which there are several parties. Each names one by its number.</summary>
    internal sealed class SplitOrders
    {
        // Where the lines have the point and the names, and how many words one with a point has.
        private const int POINT = 1;
        private const int WORDS_WITH_POINT = 4;
        private const int NAMES = 1;

        // While somebody has one of these the player does not walk.
        private static readonly Things[] WALKING = { Things.Keys, Things.Leader, Things.View };

        private readonly Holds holds;

        public SplitOrders(Holds holds) => this.holds = holds;

        public void AddTo(OrderBook book)
        {
            book.AddForParties("operate_on_party", (level, call) => GoOver(level, call));
            book.AddForParties("activate_party", Activate);
            book.AddForParties("create_party", Create);
            book.AddForParties("set_party_members", SetPeople);
            book.AddForParties("move_party_to_point", Move);
        }

        private static int NumberIn(ICall call) => WholeNumber.Of(call.Number(0));

        private static bool GoOver(EnteredLevel level, ICall call)
        {
            int number = NumberIn(call);
            bool isDone = level.Parties.Split.TryGoOver(number);
            if (!isDone)
            {
                level.Mistakes.Tell(call, "cannot go over to the party", number.ToString(CultureInfo.InvariantCulture));
            }

            return isDone;
        }

        private void Activate(EnteredLevel level, ICall call)
        {
            bool isWalking = WALKING.All(thing => holds.Of(thing) == Holder.Walking);
            if (isWalking && GoOver(level, call) && level.Parties.Characters.ArePlayed)
            {
                level.View.Zip();
            }
        }

        private static void Create(EnteredLevel level, ICall call)
        {
            if (level.Parties.Split.IsFree(NumberIn(call)))
            {
                WithNames(level, call, level.Parties.Split.Create);
            }
        }

        private static void SetPeople(EnteredLevel level, ICall call)
        {
            if (PartyRecords.IsNumber(NumberIn(call)))
            {
                WithNames(level, call, level.Parties.Split.SetPeople);
            }
        }

        private static void Move(EnteredLevel level, ICall call)
        {
            if (call.Count >= WORDS_WITH_POINT)
            {
                level.Parties.Split.Move(NumberIn(call), call.Three(POINT));
            }
        }

        // Nothing happens when nobody of the line is known.
        private static void WithNames(EnteredLevel level, ICall call, Action<int, IReadOnlyList<string>> order)
        {
            var names = new List<string>();
            for (int index = NAMES; index < call.Count && names.Count < Party.MOST; index++)
            {
                string name = call.Text(index);
                Member who = level.Parties.Characters.Meet(name);
                if (who != null && !names.Contains(who.Name))
                {
                    names.Add(who.Name);
                }
                else if (who == null && name.Length > 0)
                {
                    level.TellNoCharacter(call, name);
                }
            }

            if (names.Count > 0)
            {
                order(NumberIn(call), names);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Parties
{
    /// <summary>Puts the best of what is worn and carried on a member.</summary>
    internal sealed class BestGear
    {
        private readonly IGameRecords records;
        private readonly EffectTexts effects;
        private readonly Goods goods;
        private readonly Gear gear;

        public BestGear(IGameRecords records, EffectTexts effects, Goods goods, Gear gear)
        {
            this.records = records;
            this.effects = effects;
            this.goods = goods;
            this.gear = gear;
        }

        /// <param name="worthOfDevice">Null for a device that is not to be put on.</param>
        public void PutOn(Party party, Member member, Func<Thing, float?> worthOfDevice)
        {
            Thing[] carried = goods.Sorted(party.Things)
                .Where(one => one.Count > 0 && Gear.CanWear(member, records.Find(one.Name))).ToArray();
            foreach (Slot slot in Slots.ALL)
            {
                IReadOnlyList<Thing> worn = records.WornIn(slot, member);
                List<Choice> choices = slot == Slot.Mystech
                    ? ChooseDevices(worn, carried, worthOfDevice)
                    : ChooseThings(slot, worn, carried);
                IReadOnlyList<Choice> best = FindBest(choices, Slots.PlacesOf(slot));
                var off = new Queue<Thing>(worn.Where(one => best.All(choice => choice.Thing != one)));
                foreach (Choice choice in best.Where(one => !one.IsWorn))
                {
                    Thing[] before = off.Count > 0 ? new[] { off.Dequeue() } : Array.Empty<Thing>();
                    gear.Exchange(party, member, before, choice.Thing);
                }
            }
        }

        private List<Choice> ChooseDevices(
            IEnumerable<Thing> worn, IEnumerable<Thing> carried, Func<Thing, float?> worthOfDevice)
        {
            var choices = worn.Select(one => new Choice(one, true, Worth.OfDevice(worthOfDevice(one) ?? 0))).ToList();
            foreach (Thing device in carried.Where(one => IsIn(Slot.Mystech, one)))
            {
                float? worth = worthOfDevice(device);
                if (worth != null)
                {
                    choices.Add(new Choice(device, false, Worth.OfDevice(worth.Value)));
                }
            }

            return choices;
        }

        private List<Choice> ChooseThings(Slot slot, IEnumerable<Thing> worn, IEnumerable<Thing> carried)
        {
            // The same for all of one record.
            var worths = new Dictionary<GameRecord, Worth>();
            return worn.Select(one => new Choice(one, true, WorthOf(one)))
                .Concat(carried.Where(one => IsIn(slot, one)).Select(one => new Choice(one, false, WorthOf(one))))
                .ToList();

            Worth WorthOf(Thing thing)
            {
                GameRecord record = records.Find(thing.Name);
                if (!worths.TryGetValue(record, out Worth worth))
                {
                    worth = Worth.OfThing(record, effects);
                    worths.Add(record, worth);
                }

                return worth;
            }
        }

        private bool IsIn(Slot slot, Thing thing) => Slots.Of(records.Find(thing.Name)) == slot;

        private static IReadOnlyList<Choice> FindBest(List<Choice> choices, int places)
        {
            var best = new List<Choice>();
            while (best.Count < places && choices.Count > 0)
            {
                Choice next = FindBest(choices);
                best.Add(next);
                next.Left--;
                if (next.Left == 0)
                {
                    choices.Remove(next);
                }
            }

            return best;
        }

        /// <summary>
        /// Goes from the first one on to the next that is worth more, until there is none. So what is worn stays when
        /// nothing is worth more, and otherwise the first of the best is found.
        /// </summary>
        /// <remarks>
        /// The way can lead round in a circle. Then it goes back to where there was another one to go to, and if that
        /// helps nowhere, one of the circle is as good as any.
        /// </remarks>
        private static Choice FindBest(IEnumerable<Choice> choices)
        {
            Choice[] different = choices.GroupBy(one => one.Worth).Select(alike => alike.First()).ToArray();
            var way = new Stack<Choice>();
            var isPassed = new HashSet<Choice>();
            Choice ofCircle = null;
            way.Push(different[0]);
            while (way.Count > 0)
            {
                Choice now = way.Peek();
                isPassed.Add(now);
                Choice[] better = different.Where(one => one.Worth.IsMoreThan(now.Worth)).ToArray();
                if (better.Length == 0)
                {
                    return now;
                }

                Choice next = Array.Find(better, one => !isPassed.Contains(one));
                if (next != null)
                {
                    way.Push(next);
                }
                else
                {
                    ofCircle ??= now;
                    way.Pop();
                }
            }

            return ofCircle;
        }

        // Something that can be in a place, worn or carried.
        private sealed class Choice
        {
            public Choice(Thing thing, bool isWorn, Worth worth)
            {
                Thing = thing;
                IsWorn = isWorn;
                Worth = worth;
                Left = isWorn ? 1 : thing.Count;
            }

            public Thing Thing { get; }

            public bool IsWorn { get; }

            public Worth Worth { get; }

            /// <summary>How many of it are not chosen yet.</summary>
            public int Left { get; set; }
        }
    }
}

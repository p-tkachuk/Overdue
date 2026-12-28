using System.Collections.Generic;
using System.Linq;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>Something that somebody could wear.</summary>
    internal sealed class GearChoice
    {
        public GearChoice(GameRecord record, Thing carried)
        {
            Record = record;
            Carried = carried;
        }

        public GameRecord Record { get; }

        /// <summary>One of the party's things; null for one that has to be made first.</summary>
        public Thing Carried { get; }
    }

    /// <summary>What somebody wears. There are five places, of which the last two take the same things.</summary>
    internal sealed class GearChanges
    {
        public const int PLACES = 5;

        private const string NAME = "SlotName";

        private static readonly Slot[] SLOTS = { Slot.Weapon, Slot.Mystech, Slot.Shield, Slot.Aux, Slot.Aux };

        private readonly PlayedStory play;

        public GearChanges(PlayedStory play) => this.play = play;

        /// <summary>What the game calls a place.</summary>
        public string NameOf(int place) => play.Texts.Text(NAME + place);

        /// <summary>
        /// What is worn at each place, null for nothing. Of two things for the same kind of place the one that was put
        /// on first has the first.
        /// </summary>
        public Thing[] Worn(Member member)
        {
            var worn = new Thing[PLACES];
            foreach (Thing thing in member.Worn)
            {
                Slot? slot = play.Things.SlotOf(play.Records.Find(thing.Name));
                for (int place = 0; slot != null && place < PLACES; place++)
                {
                    if (SLOTS[place] == slot && worn[place] == null)
                    {
                        worn[place] = thing;
                        break;
                    }
                }
            }

            return worn;
        }

        /// <summary>
        /// All that somebody can wear at a place: what the party carries, then what else the game's data has. Of devices
        /// there can always be a new one.
        /// </summary>
        public IReadOnlyList<GearChoice> Choices(Member member, int place)
        {
            GearChoice[] carried = play.Party.Things
                .Select(thing => new GearChoice(play.Records.Find(thing.Name), thing))
                .Where(choice => IsFit(member, place, choice.Record)).ToArray();
            var held = new HashSet<GameRecord>(
                carried.Select(choice => choice.Record).Where(record => play.Things.SlotOf(record) != Slot.Mystech));
            return carried.Concat(play.Goods.Everything
                .Where(record => IsFit(member, place, record) && !held.Contains(record))
                .Select(record => new GearChoice(record, null))).ToArray();
        }

        /// <summary>Puts something on at a place. What was there is carried again.</summary>
        public string PutOn(Member member, int place, GearChoice choice)
        {
            if (play.IsInBattle)
            {
                return PlayedStory.NOT_IN_A_BATTLE;
            }

            Thing[] worn = Worn(member);
            if (choice.Carried == null && play.Devices.Look(worn[place]) == null
                && PlayedStory.IsSame(worn[place]?.Name, choice.Record.Name))
            {
                // It is there already.
                return null;
            }

            Thing wanted = choice.Carried ?? play.Goods.Make(choice.Record);
            if (wanted == null)
            {
                return $"There is no {choice.Record.Name}.";
            }

            // Where there are two places, the game takes the thing at the second one off. Here it is the one chosen, and
            // the other one goes on again behind the new one if it was there before.
            bool isFirstOfTwo = place + 1 < PLACES && SLOTS[place + 1] == SLOTS[place];
            Thing after = isFirstOfTwo && worn[place] != null ? worn[place + 1] : null;
            if (after != null)
            {
                play.Things.TakeOff(play.Party, member, after);
            }

            if (worn[place] != null && SLOTS[place] == Slot.Aux)
            {
                play.Things.TakeOff(play.Party, member, worn[place]);
            }

            bool isOn = play.Things.PutOn(play.Party, member, wanted);
            if (after != null)
            {
                // It may have been put to others of its name.
                Thing again = play.Party.Things.Contains(after) ? after : play.Party.Carried(after.Name);
                play.Things.PutOn(play.Party, member, again);
            }

            return isOn ? null : $"{choice.Record.Name} could not be put on.";
        }

        public string TakeOff(Member member, int place)
        {
            if (play.IsInBattle)
            {
                return PlayedStory.NOT_IN_A_BATTLE;
            }

            if (Worn(member)[place] is Thing worn)
            {
                play.Things.TakeOff(play.Party, member, worn);
            }

            return null;
        }

        /// <summary>Puts on the best of what is worn and carried, as the page of the party does it.</summary>
        public string WearBest(Member member)
        {
            if (play.IsInBattle)
            {
                return PlayedStory.NOT_IN_A_BATTLE;
            }

            play.Things.WearBest(
                play.Party, member, thing => play.Spells.Worth(play.Devices.Look(thing), member));
            return null;
        }

        private bool IsFit(Member member, int place, GameRecord record) =>
            record != null && play.Things.SlotOf(record) == SLOTS[place] && play.Things.CanWear(member, record);
    }
}

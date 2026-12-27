using System.Collections.Generic;
using System.Linq;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>
    /// The lists of the things that can be used in a battle. All of the party have the same rows, but what is dim there
    /// can differ.
    /// </summary>
    internal sealed class ChoiceThings : ChoiceRows
    {
        private const int COUNT_WIDTH = 3;

        private readonly ChoiceState state;
        private readonly ChoiceGear gear;
        private readonly ChoiceUses uses;
        private readonly ChoiceSounds sounds;
        private readonly IGameTexts texts;
        private readonly Dictionary<Fighter, ChoiceList> lists = new Dictionary<Fighter, ChoiceList>();

        public ChoiceThings(
            ChoiceState state, ChoiceGear gear, ChoiceUses uses, ChoiceWords words, ChoiceSounds sounds,
            IGameTexts texts)
            : base(words)
        {
            this.state = state;
            this.gear = gear;
            this.uses = uses;
            this.sounds = sounds;
            this.texts = texts;
        }

        private IEnumerable<(int Count, GameRecord Record)> Usable => state.Carried
            .Select(thing => (thing.Count, Record: gear.ForBattle(thing)))
            .Where(one => one.Record != null);

        public void Begin() => lists.Clear();

        /// <summary>
        /// Makes them anew, as somebody is to use a thing: for all, as another one can go on with the choice.
        /// </summary>
        public void Start()
        {
            foreach (Fighter user in state.Party)
            {
                lists[user] = new ChoiceList(
                    texts.Text("UseItemList"),
                    Usable.Select(one => new ListRow($"{one.Count,COUNT_WIDTH} {one.Record.Name}")
                    {
                        IsDim = !ChoiceUses.IsForEnemies(one.Record)
                            && !state.Party.Any(target => uses.IsFor(one.Record, user, target)),
                    }));
            }
        }

        /// <summary>The thing that has a row now, whatever the list shows; null for none.</summary>
        public GameRecord At(int row) => Usable.Select(one => one.Record).ElementAtOrDefault(row);

        public override ChoiceList ListOf(Fighter one) => lists[one];

        public override ChoicePlanOfList Take(Fighter user, int place)
        {
            sounds.Select();
            return new ChoiceThing(uses, this, place, At(place));
        }

        protected override bool HasRow(Fighter user, int row) => At(row) != null;

        protected override void SayRow(Fighter user, int row) =>
            Words.Say("ClickToUseItem", user.Member.Name, At(row).Name);

        protected override void SayNone(Fighter user) => Words.Say("SelectItemToUse", user.Member.Name);
    }
}

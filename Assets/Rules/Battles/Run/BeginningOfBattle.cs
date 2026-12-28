using Overdue.Basics;
using Overdue.Holding;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// How a battle begins: its dialogs are read, its spots are laid, the others are brought into the level, and what
    /// comes before it is shown.
    /// </summary>
    internal sealed class BeginningOfBattle
    {
        // What the map calls the word that those have in common who fight in the same battle.
        private const string GROUP = "battlegroupname";

        private readonly CourseFacts facts;

        public BeginningOfBattle(CourseFacts facts) => this.facts = facts;

        public void Begin()
        {
            Battle battle = facts.Battle;
            string mapName = battle.Level.Map.Name;
            battle.Stops = 1;
            facts.Story.PlayedInBattles = 0;
            facts.Taken.Take(Things.Keys | Things.Leader);
            facts.Neighbours.Dialogs.Read($"../battle/{mapName}/{battle.Name}/{battle.Name}");
            facts.Pieces.Field.Lay(battle);
            facts.Pieces.Stage.Begin(battle, facts.Neighbours.Walks);
            foreach (Block block in battle.Layout.Blocks)
            {
                if (block.Kind == BlockKind.Fighter)
                {
                    BringOther(block);
                }
            }

            facts.Pieces.Commands.Take(battle, facts.Course);
            facts.Pieces.Turns.Begin(facts.Story, battle, facts.Course, facts.Neighbours.Dialogs);
            facts.Pieces.Deeds.Begin(facts.Story, battle, facts.Course, facts.Neighbours.Dialogs);
            facts.Pieces.Spells.Begin(facts.Story, battle, facts.Course);
            ShowOpening();

            // Behind the opening, and also when that has ended the battle.
            if (!BlockWords.Has(facts.Arena, BlockWords.REPEATED))
            {
                facts.Story.Gone.All.Add(new GoneThings(Gone.NumberOf(mapName), GROUP, battle.Name));
            }
        }

        private void BringOther(Block block)
        {
            string name = RecordOf(block);
            GameRecord record = facts.Neighbours.Records.Find(name);
            string spot = block.Word(BlockWords.SPOT_OF_FIGHTER);
            if (record == null || CourseNames.SpotOf(facts.Battle, spot) == null)
            {
                facts.Neighbours.Log($"{facts.Battle.Name}: {name} takes no part, as there is no "
                    + (record == null ? "such record." : $"spot '{spot}'."));
                return;
            }

            Fighter who = facts.Pieces.Fighters.Of(record, facts.Story.Worth, block.Number, block);
            if (facts.Pieces.Stage.Bring(who))
            {
                facts.Battle.Fighters.Add(who);
            }
        }

        private string RecordOf(Block block) =>
            block.Records.Count == 0 ? null
            : block.Records.Count == 1 ? block.Records[0]
            : block.Records[facts.Neighbours.Dice.Below(block.Records.Count)];

        private void ShowOpening()
        {
            Block arena = facts.Arena;
            if (!facts.Tell(arena, BlockWords.INTRO) || !facts.Tell(arena, BlockWords.SEQUENCE))
            {
                return;
            }

            if (BlockWords.Has(arena, BlockWords.BOSSES))
            {
                facts.Battle.Bosses = (int)LeadingNumber.Of(arena.Word(BlockWords.BOSSES));
            }

            if (!BlockWords.Has(arena, BlockWords.INTRO))
            {
                facts.Course.EndOpening();
            }
        }
    }
}

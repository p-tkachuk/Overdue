using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Battles;
using Overdue.Chance;
using Overdue.Parties;
using Overdue.Settings;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// What the tests of fighters and blows need: made-up records, and stand-ins for the parts that the rules ask. The
    /// story is at level 20, where a weapon of rating 3 is as good as none.
    /// </summary>
    internal sealed class FighterStage : IGameRecords
    {
        private const string DIFFICULTY = "anox_game_difficulty";

        private readonly Dictionary<string, GameRecord> records =
            new Dictionary<string, GameRecord>(StringComparer.OrdinalIgnoreCase);

        /// <param name="seed">Of the dice that the blows are drawn with.</param>
        public FighterStage(int seed = 1)
        {
            foreach (string name in StageMembers.NAMES)
            {
                Record(name, RecordKind.Npc);
            }

            AddWeapons();
            Effects = new StageEffects();
            Members = new StageMembers();
            Drops = new StageDrops();
            Things = new StageThings(this);
            Fighters = FightersUnderTest.MakeFighters(this, Members, Things, Drops, Effects, Choices);
            Blows = FightersUnderTest.MakeBlows(this, Members, Things, Effects, new Dice(seed));
            Story.Worth.Master = 20f;
        }

        public IFighters Fighters { get; }

        public Choices Choices { get; } = new Choices();

        public IBlows Blows { get; }

        public Story Story { get; } = new Story();

        public StageMembers Members { get; }

        public StageThings Things { get; }

        public StageDrops Drops { get; }

        public StageEffects Effects { get; }

        public Battle Battle { get; } = new Battle("cellar1", null, null);

        public IReadOnlyCollection<GameRecord> All => records.Values;

        public GameRecord Find(string name) =>
            name != null && records.TryGetValue(name, out GameRecord found) ? found : null;

        /// <summary>Adds a record, with words such as "level_adjust 3".</summary>
        public GameRecord Record(string name, RecordKind kind, params string[] words)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string word in words)
            {
                int space = word.IndexOf(' ');
                values[word.Substring(0, space)] = word.Substring(space + 1);
            }

            return records[name] = new GameRecord(name, kind, values);
        }

        public void SetDifficulty(int number) => Story.Variables.Set(DIFFICULTY, number);

        /// <summary>One of the party without gear, at a level, with the attributes that he has there.</summary>
        public Member Member(string name, int level) => new Member(name)
        {
            Level = level, Attributes = Members.AttributesAt(name, level), Health = 100f * level,
            MostHealth = 100f * level,
        };

        /// <summary>The same in a battle.</summary>
        public Fighter Fighter(string name, int level) => Fighters.Of(Member(name, level), 1);

        /// <summary>A monster at a level, whatever the story's is.</summary>
        public Fighter Monster(int level, params string[] words)
        {
            GameRecord record = Record("Marsh Rat", RecordKind.Monster, words.Append($"level {level}").ToArray());
            return Fighters.Of(record, Story.Worth, 2, null);
        }

        public static Block BlockWith(string key) => new Block(
            BlockKind.Fighter, 7, Vector3.Zero, Vector3.Zero, new[] { "Marsh Rat" }, new Way[0],
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { [key] = "1" });

        /// <summary>A blow with effects such as "nevermiss" or "burn=0.5".</summary>
        public Blow Blow(string effects = "", float chance = 1f, float damage = 1f) =>
            new Blow(Things.Effects(effects), chance, damage);

        // The levels at which the ratings of weapons begin and end: 1 to 10, 10 to 20, 20 to 30, 30 to 40 and so on.
        private void AddWeapons()
        {
            var bands = new List<string>();
            Record("stop0", RecordKind.Level, "masterlevel 1");
            for (int rating = 1; rating <= 7; rating++)
            {
                Record($"stop{rating}", RecordKind.Level, $"masterlevel {rating * 10}");
                bands.Add($"begin_{rating} stop{rating - 1}");
                bands.Add($"end_{rating} stop{rating}");
                Record($"Rod {rating}", RecordKind.Object, "type weapon", $"weapon_rating {rating}");
            }

            Record("Weapon Damage Balance", RecordKind.Object, bands.ToArray());
            Record("Plain Rod", RecordKind.Object, "type weapon");
            Record("Bent Rod", RecordKind.Object, "type weapon", "weapon_rating 8");
            Record("Cell", RecordKind.Object, "type shield", "weapon_rating 7");
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Battles;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// A battle of three spots in a row, 11, 12 and 13. The hero, number 1, stands on 11, a guard, number 21, on 12,
    /// and nobody on 13. A friend, number 31, has no spot. All that the commands ask of others is noted in Asked.
    /// </summary>
    internal sealed class BattleCommandStage
    {
        public const float HERO_HEALTH = 80f, GUARD_HEALTH = 45.5f, FRIEND_HEALTH = 60f;

        public BattleCommandStage(bool isFought = true)
        {
            var level = new Level(null);
            Course = new NotedCourse(Asked);
            var arena = Block(BlockKind.Arena, 10, new Dictionary<string, string> { ["music"] = "drums" });
            Block[] spots =
            {
                Block(BlockKind.Spot, 11, null, new Way(12, null)),
                Block(BlockKind.Spot, 12, null, new Way(11, "5:10"), new Way(13, null)),
                Block(BlockKind.Spot, 13, null),
            };
            Block guard = Block(BlockKind.Fighter, 21, new Dictionary<string, string> { ["targetname"] = "first" });
            Battle = new Battle("yard1", level, new BattleLayout(new[] { arena, spots[0], guard, spots[1], spots[2] }));
            foreach (Block block in spots)
            {
                Entity entity = level.Add(null);
                entity.PutAt(new Vector3(block.Number, 0f, 0f), new Vector3(0f, 90f, 0f));
                Battle.Spots.Add(new Spot(block, entity));
            }

            Guard = Add(level, "Guard", Side.Enemy, 21, guard, GUARD_HEALTH);
            Friend = Add(level, "Late One", Side.Friend, 31, null, FRIEND_HEALTH);
            Hero = Add(level, "Hero", Side.Party, 1, null, HERO_HEALTH);
            Hero.Spot = Battle.Spots[0];
            Guard.Spot = Battle.Spots[1];
            Commands = BattleCommandsUnderTest.Make(
                Dialogs, Console, new BattleRequests(Asked), new BattleRecords(Record("Guard"), Record("Late One")),
                new EffectReader(), new NotedEffects(this), new NotedView(Asked), Marks, Logged.Add);
            if (isFought)
            {
                Commands.Take(Battle, Course);
            }
        }

        public List<string> Asked { get; } = new List<string>();

        public List<string> Logged { get; } = new List<string>();

        public BattleCallTable Dialogs { get; } = new BattleCallTable();

        public BattleCallTable Console { get; } = new BattleCallTable();

        public NotedMarks Marks { get; } = new NotedMarks();

        public NotedCourse Course { get; }

        public Battle Battle { get; }

        public Fighter Hero { get; }

        public Fighter Guard { get; }

        public Fighter Friend { get; }

        public IBattleCommands Commands { get; }

        public Spot Spot(int number) => Battle.SpotOf(number);

        /// <summary>Runs a line of a dialog.</summary>
        /// <returns>What it has answered: "index=value", parted by blanks.</returns>
        public string Say(string line) => Dialogs.Say(line);

        /// <summary>Runs a line of the console.</summary>
        public string Type(string line) => Console.Say(line);

        /// <summary>The ways from a spot, with their entries.</summary>
        public string Ways(int from) =>
            string.Join(" ", Spot(from).Ways.Select(way => way.To + (way.Entry == null ? "" : "/" + way.Entry)));

        private static GameRecord Record(string name) =>
            new GameRecord(name, RecordKind.Monster, new Dictionary<string, string>());

        private static Block Block(BlockKind kind, int number, Dictionary<string, string> words, params Way[] ways)
        {
            var all = new Dictionary<string, string>(
                words ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);
            return new Block(kind, number, Vector3.Zero, Vector3.Zero, Array.Empty<string>(), ways, all);
        }

        private Fighter Add(Level level, string name, Side side, int number, Block block, float health)
        {
            var member = new Member(name) { Health = health };
            var one = new Fighter(member, Record(name), side, number, block) { Body = level.Add(null) };
            Battle.Fighters.Add(one);
            return one;
        }
    }
}

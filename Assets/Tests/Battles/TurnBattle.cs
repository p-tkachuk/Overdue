using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Battles;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Settings;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// A made-up battle that is being fought, with spots 1 to 6. The rats Gnaw and Nib stand on 3 and 4, and Vex and
    /// Ora of the party on 1 and 2, in this order. Every entry that a block could have is there, but for what 5 does
    /// when nothing goes on. It is called after its key and the number of the block, such as "event_monsterdie@3";
    /// that of the arena is 0. All that is asked of others is written into one diary.
    /// </summary>
    internal sealed class TurnBattle
    {
        private static readonly string[] KEYS =
        {
            "event_ambient", "event_monsterdie_start", "event_monsterdie", "event_monsterdie_finish",
            "event_globalmonsterdie", "event_partydie", "event_partyarrive", "event_monsterarrive",
        };

        private int number = 100;

        public TurnBattle()
        {
            Doings = new TurnDoings(Diary);
            Others = new TurnOthers(Diary);
            Talk = new TurnTalk(Diary);
            Level = new Level(null);
            Level.Add(Words("classname", "worldspawn"));
            Turns = TurnsUnderTest.Make(
                Doings, Doings, Others, Others, Others, Others, Others, Others, Others, Choices,
                line => Logged.Add(line));
            Begin();
        }

        public ITurns Turns { get; }

        /// <summary>All as in the game, unless a test turns something on.</summary>
        public Choices Choices { get; } = new Choices();

        public Story Story { get; } = new Story();

        public Level Level { get; }

        /// <summary>The one that goes on.</summary>
        public Battle Battle { get; private set; }

        public Fighter Vex { get; private set; }

        public Fighter Ora { get; private set; }

        public Fighter Gnaw { get; private set; }

        public Fighter Nib { get; private set; }

        /// <summary>The deeds, spells and falls, which end when a test says so.</summary>
        public TurnDoings Doings { get; }

        public TurnOthers Others { get; }

        /// <summary>The dialogs, and who is told that it is decided.</summary>
        public TurnTalk Talk { get; }

        public List<string> Diary { get; } = new List<string>();

        public List<string> Logged { get; } = new List<string>();

        /// <summary>The turns that wait, such as "Vex Attack Gnaw".</summary>
        public string Waiting => string.Join(", ", Battle.Waiting.Select(TurnDoings.NameOf));

        /// <summary>Another battle of the same kind begins, with everybody anew.</summary>
        public void Begin()
        {
            Battle = new Battle("cellar1", Level, new BattleLayout(Enumerable.Range(0, 7).Select(NewBlock).ToArray()))
            {
                Phase = Phase.Fighting,
            };
            foreach (Block block in Battle.Layout.Blocks.Skip(1))
            {
                Entity entity = Level.Add(Words("classname", "spot"));
                Battle.Spots.Add(new Spot(block, entity));
            }

            Gnaw = Add("Gnaw", Side.Enemy, 3);
            Nib = Add("Nib", Side.Enemy, 4);
            Vex = Add("Vex", Side.Party, 1);
            Ora = Add("Ora", Side.Party, 2);
            Talk.Battle = Battle;
            Turns.Begin(Story, Battle, Talk, Talk);
            Diary.Clear();
        }

        /// <summary>Somebody new, with half of his gauge.</summary>
        /// <param name="marks">Of his record, keys and values in turn. His tactics are "rat.txt".</param>
        public Fighter Add(string name, Side side, int spot, params string[] marks)
        {
            string[] words = marks.Concat(new[] { "aiscript", "rat.txt" }).ToArray();
            var record = new GameRecord(name, RecordKind.Monster, Words(words));
            var one = new Fighter(new Member(name) { Health = 40f, MostHealth = 60f }, record, side, number++, null)
            {
                Spot = Battle.SpotOf(spot), Body = Level.Add(Words("classname", "monster_rat")), Gauge = 0.5f,
            };
            Battle.Fighters.Add(one);
            return one;
        }

        /// <summary>One with other marks takes the place of somebody, in the list too.</summary>
        public Fighter Replace(Fighter one, params string[] marks)
        {
            int at = Battle.Fighters.IndexOf(one);
            Battle.Fighters.RemoveAt(at);
            Fighter other = Add(one.Member.Name, one.Side, one.Spot.Block.Number, marks);
            Battle.Fighters.Remove(other);
            Battle.Fighters.Insert(at, other);
            return other;
        }

        public void Kill(params Fighter[] them)
        {
            foreach (Fighter one in them)
            {
                one.Member.Health = 0f;
            }
        }

        public void Tick(int times = 1)
        {
            for (int time = 0; time < times; time++)
            {
                Turns.Tick();
            }
        }

        /// <summary>A turn is chosen without a choice before it, and it begins.</summary>
        public void Start(Turn turn)
        {
            Turns.Choose(turn);
            Tick();
            Diary.Clear();
        }

        /// <summary>What was written since this was asked last, but for each "tick" and the view.</summary>
        public string Told()
        {
            string all = string.Join(", ", Diary.Where(line => !line.StartsWith("tick") && line != "let go"));
            Diary.Clear();
            return all;
        }

        /// <summary>Only the lines that begin with one of these words.</summary>
        public string Told(params string[] words)
        {
            string all = string.Join(", ", Diary.Where(line => words.Contains(line.Split(' ')[0])));
            Diary.Clear();
            return all;
        }

        /// <summary>A thing or a skill, by its name and its marks.</summary>
        public static GameRecord Thing(string name, params string[] marks) =>
            new GameRecord(name, RecordKind.Object, Words(marks));

        public static Move Move(MoveKind kind) => new Move(kind, 0, default, new string[0]);

        private static Dictionary<string, string> Words(params string[] pairs)
        {
            var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int at = 0; at < pairs.Length; at += 2)
            {
                words[pairs[at]] = pairs[at + 1];
            }

            return words;
        }

        private static Block NewBlock(int number)
        {
            string[] keys = KEYS.Where(key => number != 5 || key != "event_ambient").ToArray();
            return new Block(
                number == 0 ? BlockKind.Arena : BlockKind.Spot, number, Vector3.Zero, Vector3.Zero, new string[0],
                new Way[0], Words(keys.SelectMany(key => new[] { key, $"{key}@{number}" }).ToArray()));
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Battles;
using Overdue.Levels;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Settings;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// A made-up battle with spots 1 to 5. Vex of the party stands on 1 and wears a device; Ora of the party stands on
    /// 2, the rat Gnaw on 3 and the rat Nib on 4. The spell of the device harms by "poison" and helps by "boon". All
    /// that is asked of others is written into a diary.
    /// </summary>
    internal sealed class CastStage
    {
        private int number = 100;

        public CastStage()
        {
            Scenes = new CastScenes(Diary, Data.Scripts);
            Before = new CastFight(Diary);
            Ground = new CastGround(Diary);
            Magic = new CastMagic(Diary);
            Level = new Level(null);
            Level.Add(CastData.Words("classname", "worldspawn"));
            Battle = MakeBattle();
            Vex = Add("Vex", Side.Party, "character_vex", 1);
            Vex.Member.Nrg = 50f;
            Vex.Member.Worn.Add(new Thing("Humbler"));
            Ora = Add("Ora", Side.Party, "character_ora", 2);
            Gnaw = Add("Gnaw", Side.Enemy, "monster_rat", 3);
            Nib = Add("Nib", Side.Enemy, "monster_rat", 4);
            Data.Add("Humbler", "type", "mystech");
            Battle.TellBars();
            Before.Battle = Battle;
            Scenes.Fight = Before;
            Spells = CastUnderTest.Make(
                Scenes, Ground, Magic, Magic, Magic, Magic, Magic, Data, Data, Ground, Data, Data, Choices);
            Spells.Begin(Story, Battle, Ground);
        }

        public IBattleSpells Spells { get; }

        public Story Story { get; } = new Story();

        public Level Level { get; }

        public Battle Battle { get; }

        public Fighter Vex { get; }

        public Fighter Ora { get; }

        public Fighter Gnaw { get; }

        public Fighter Nib { get; }

        public CastScenes Scenes { get; }

        /// <summary>Who answers the scripts for all other deeds.</summary>
        public CastFight Before { get; }

        public CastGround Ground { get; }

        public CastMagic Magic { get; }

        public CastData Data { get; } = new CastData();

        public Choices Choices { get; } = new Choices();

        public List<string> Diary { get; } = new List<string>();

        /// <summary>How many spells and effects were said to be over.</summary>
        public int Ended { get; private set; }

        /// <summary>The numbers that rise: harm as it is, help in brackets.</summary>
        public string Rising => Shown(Battle.Rising);

        public string ToRise => Shown(Battle.ToRise);

        /// <summary>The names of those in <see cref="Overdue.Battles.Battle.Busy"/>.</summary>
        public string Busy => string.Join(" ", Battle.Busy.Select(one => one.Member.Name).OrderBy(one => one));

        public void End() => Ended++;

        public Battle MakeBattle()
        {
            Block[] blocks = Enumerable.Range(0, 6).Select(NewBlock).ToArray();
            var battle = new Battle("cellar1", Level, new BattleLayout(blocks));
            foreach (Block block in blocks.Skip(1))
            {
                Entity entity = Level.Add(CastData.Words("classname", "spot"));
                entity.PutAt(block.Place, Vector3.Zero);
                battle.Spots.Add(new Spot(block, entity));
            }

            return battle;
        }

        /// <summary>Somebody new in the battle, with 40 of 60 health.</summary>
        /// <param name="marks">Of his record, keys and values in turn.</param>
        public Fighter Add(string name, Side side, string className, int spot, params string[] marks)
        {
            var member = new Member(name) { Health = 40f, MostHealth = 60f, MostNrg = 100f };
            var one = new Fighter(member, Data.Add($"{name}'s record", marks), side, number++, null)
            {
                Spot = Battle.SpotOf(spot),
                Body = Level.Add(CastData.Words("classname", className)),
            };
            Battle.Fighters.Add(one);
            return one;
        }

        /// <summary>Vex casts the first spell of his device.</summary>
        public void Cast(Fighter at) => Cast(at, End);

        public void Cast(Fighter at, Action then) => Spells.Cast(Turn.Spell(Vex, at, 0, 1), then);

        /// <summary>The spell reaches these besides the one at whom it is aimed.</summary>
        public void Reach(params Fighter[] them)
        {
            Magic.HasArea = true;
            Ground.Around.AddRange(them);
        }

        /// <summary>The main script of the last spell comes to its end.</summary>
        public void EndMain() => Scenes.Played.Last(one => !one.Order.IsAmbient).End();

        /// <summary>All scripts that play beside the game come to their end, but for loops.</summary>
        public void EndRest()
        {
            foreach (CastScript one in Scenes.Played.Where(one => one.IsPlaying && !one.Order.Loops).ToArray())
            {
                one.End();
            }
        }

        /// <summary>The names of the scripts that were asked for, without the folder "mystech".</summary>
        public string Names(params string[] beginnings) => string.Join(" ", Scenes.Played
            .Select(one => one.Name.Replace("mystech/", string.Empty))
            .Where(name => beginnings.Length == 0 || beginnings.Any(name.StartsWith)));

        /// <summary>The loops that play on somebody, by the effects.</summary>
        public string Seen(Fighter who) => string.Join(" ", Scenes.Played
            .Where(one => one.IsPlaying && one.Order.Loops && one.Order.Target == who.Body)
            .Select(one => one.Name.Substring(one.Name.IndexOf("amb_", StringComparison.Ordinal) + 4)));

        /// <summary>Something is on somebody, passing and with ten seconds left.</summary>
        public static EffectOn Put(Fighter who, string effect, float left = 10f, bool lasts = false)
        {
            var on = new EffectOn(effect, 1f, lasts) { Left = left };
            who.Effects.Add(on);
            return on;
        }

        /// <summary>What the diary has of these beginnings, in its order.</summary>
        public string[] Noted(params string[] beginnings) =>
            Diary.Where(line => beginnings.Any(one => line.StartsWith(one, StringComparison.Ordinal))).ToArray();

        private static string Shown(IEnumerable<Rising> all) => string.Join(" ", all.Select(one =>
            one.Kind == RisingKind.Harm ? $"{one.Over.Member.Name}:{one.Text}"
                : one.Kind == RisingKind.Help ? $"({one.Over.Member.Name}:{one.Text})" : one.Kind.ToString()));

        private static Block NewBlock(int number) => new Block(
            number == 0 ? BlockKind.Arena : BlockKind.Spot, number, new Vector3(number * 100f, 0f, 0f), Vector3.Zero,
            new string[0], new Way[0], CastData.Words());
    }
}

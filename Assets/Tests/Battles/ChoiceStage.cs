using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Battles;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// A made-up battle. Vex, Oda and Tam are the party, in this order, and Oda leads it, so that the plaques are those
    /// of Oda, Vex and Tam. They stand on the spots 1 (Oda), 2 (Vex) and 3 (Tam), the enemies Gnaw and Nib on 4 and 5.
    /// From 1 ways lead to 7, 4, 99, which is not there, 8, where nobody may step, 9, which is hidden, and 6. Oda has
    /// a Stick, the device Charm, and the skills Jab, Mend and Storm; the party carries two Salves, a Key, which does
    /// nothing, and eleven Bombs. Oda has 20 of 100 bouge. Oda and Tam can choose, Vex cannot yet. The other spots, up
    /// to 15, are free.
    /// </summary>
    internal sealed class ChoiceStage
    {
        private const int LAST_SPOT = 15;

        private readonly string arena;
        private readonly Party party = new Party();
        private readonly Pointer pointer = new Pointer();
        private readonly Clock clock = new Clock();
        private readonly Level level = new Level(null);
        private int number = 100;

        /// <param name="arena">The words of the arena, as <see cref="ChoiceData.Words"/> has them.</param>
        /// <param name="spots">A spot and the words for it, such as "1 event_use"; empty for none.</param>
        /// <param name="members">How many are in the party: Oda alone, Oda and Vex, or all.</param>
        public ChoiceStage(string arena = "", string spots = "", int members = 3)
        {
            this.arena = arena;
            Fill();
            level.Add(ChoiceData.Words("classname=worldspawn"));
            Battle = Lay(spots);
            Course = new ChoiceCourse(Battle);
            Board = new ChoiceBoard(pointer);
            Choice = new PlayersChoice(
                Board, pointer, Ground, Ground, Data, Data, Data, Data, Ground, Data, Ground, clock,
                Choices);
            Gnaw = Enemy("Gnaw", 4);
            Nib = Enemy("Nib", 5);
            Vex = members > 1 ? Friend("Vex", 2) : null;
            Oda = Friend("Oda", 1);
            Tam = members > 2 ? Friend("Tam", 3) : null;
            party.Leader = Oda.Member;
            foreach (string worn in new[] { "Stick", "Charm" })
            {
                Oda.Member.Worn.Add(new Thing(worn));
            }

            foreach (string skill in new[] { "Jab", "Mend", "Storm" })
            {
                Oda.Member.Skills.Add(skill);
            }

            Oda.Member.Bouge = 20f;
            foreach (Fighter one in new[] { Tam, Oda }.Where(one => one != null))
            {
                one.Gauge = 1f;
            }

            Begin();
        }

        public Battle Battle { get; }

        public ChoiceCourse Course { get; }

        public ChoiceBoard Board { get; }

        public Choices Choices { get; } = new Choices();

        public ChoiceData Data { get; } = new ChoiceData();

        public ChoiceGround Ground { get; } = new ChoiceGround();

        public IPlayersChoice Choice { get; }

        public Fighter Oda { get; }

        public Fighter Vex { get; }

        public Fighter Tam { get; }

        public Fighter Gnaw { get; }

        public Fighter Nib { get; }

        public IList<Thing> Things => party.Things;

        public string Shown => Board.Shown;

        /// <summary>What was asked of the battle's course.</summary>
        public string Asked => string.Join(", ", Course.Asked);

        public string Viewed => string.Join(", ", Ground.Views);

        public string Heard => string.Join(", ", Ground.Sounds);

        public string News => string.Join(", ", Battle.News);

        /// <summary>Whom or what it is aimed at, and what is said of it.</summary>
        public string Aim
        {
            get
            {
                string at = string.Join(" ", Battle.AimedAt.Select(one => one.Member.Name));
                string to = Battle.AimedSpot == null ? string.Empty : $"spot {Battle.AimedSpot.Block.Number}";
                return $"{Choice.Aimed}{(Choice.IsKind ? " kindly" : string.Empty)} {at}{to}".Trim();
            }
        }

        /// <summary>The place of the icon or the face at which it is aimed, from 0, and whether all are.</summary>
        public string Mark => (Choice.AimedIcon >= 0 ? $"icon {Choice.AimedIcon}" : "no icon")
            + (Choice.AimedFace >= 0 ? $", face {Choice.AimedFace}" : ", no face")
            + (Choice.IsWholeSide ? ", all" : string.Empty);

        public string Cost => $"{Choice.Cost.Bouge} {Choice.Cost.Nrg} {Choice.Cost.MostNrg}";

        /// <param name="isWaiting">Whether time goes by until every bar shows what somebody has.</param>
        public void Begin(bool isWaiting = true)
        {
            Battle.Phase = Phase.Fighting;
            Choice.Begin(Battle, Course, party);
            Frame();
            if (isWaiting)
            {
                WaitForBars();
            }
        }

        /// <summary>
        /// The battle ends whatever the player is choosing, and the next one begins. What was asked for, seen and heard
        /// until then is not told any more.
        /// </summary>
        public void EndAndBegin()
        {
            Battle.Phase = Phase.Closing;
            Frame();
            Battle.Choosing = null;
            Begin();
            Course.Asked.Clear();
            Ground.Views.Clear();
            Ground.Sounds.Clear();
        }

        /// <summary>One of the party leaves, and somebody new, who is not ready yet, comes to his spot.</summary>
        public Fighter Swap(Fighter who, string with)
        {
            int spot = who.Spot.Block.Number;
            party.Members.Remove(who.Member);
            Battle.Fighters.Remove(who);
            Fighter one = Friend(with, spot);
            Begin();
            return one;
        }

        /// <param name="seconds">How long the frame is. The battle's own time stands still meanwhile.</param>
        public void Frame(bool isPointers = true, float seconds = 0.01f)
        {
            clock.Advance(seconds, false, true);
            Choice.Frame(isPointers);
        }

        public void Point(int x, int y)
        {
            pointer.Place = new Vector2(x, y);
            Frame();
        }

        /// <summary>To a corner of the screen with nothing in it.</summary>
        public void PointAway() => Point(0, 0);

        /// <summary>The left button goes down at a place, a frame after the pointer has come there.</summary>
        public void Hold(int x, int y, bool isPointers = true)
        {
            Point(x, y);
            pointer.Buttons = 1;
            Frame(isPointers);
        }

        /// <summary>The left button goes down in the same frame in which the pointer comes there.</summary>
        public void Jump(int x, int y)
        {
            pointer.Buttons = 1;
            Point(x, y);
        }

        /// <summary>As <see cref="Hold"/>, and in the next frame the button goes up again.</summary>
        public void Click(int x, int y)
        {
            Hold(x, y);
            Release();
        }

        public void Release()
        {
            pointer.Buttons = 0;
            Frame();
        }

        /// <summary>Clicks on one of Oda's commands, and is away before anything has come up there.</summary>
        /// <param name="place">From 1.</param>
        public void Order(int place)
        {
            Hold((33 * place) - 15, 370);
            pointer.Buttons = 0;
            PointAway();
        }

        /// <summary>
        /// To a row of Oda's list, where no icon of an enemy is if there are less than six.
        /// </summary>
        /// <param name="place">From 1; one more than there are rows is below the last one.</param>
        /// <param name="rows">How many the list has.</param>
        public void PointAtRow(int place, int rows) => Point(185, 384 - (12 * (rows - place)));

        public void ClickRow(int place, int rows)
        {
            PointAtRow(place, rows);
            pointer.Buttons = 1;
            Frame();
            Release();
        }

        /// <summary>Gives Oda so much bouge, and waits until his bar shows it.</summary>
        public void SetBouge(float bouge)
        {
            Oda.Member.Bouge = bouge;
            WaitForBars();
        }

        /// <summary>Presses keys one after the other, with a frame after each.</summary>
        /// <param name="keys">Their names, with spaces between them.</param>
        public void Press(string keys)
        {
            foreach (string key in keys.Split(' '))
            {
                Choice.Press(key);
                Frame();
            }
        }

        /// <summary>An enemy more in the battle, behind all others.</summary>
        public Fighter Enemy(string name, int spot, string marks = "") =>
            Add(new Member(name), $"battle_icon={name.ToLowerInvariant()} {marks}", Side.Enemy, spot);

        private void WaitForBars()
        {
            for (int frame = 0; frame < 40; frame++)
            {
                Frame(seconds: 0.1f);
            }
        }

        private static Block SpotBlock(int number, string words, params int[] ways) => new Block(
            BlockKind.Spot, number, Vector3.Zero, Vector3.Zero, new string[0],
            ways.Select(way => new Way(way, null)).ToArray(), ChoiceData.Words(words));

        private void Fill()
        {
            Data.Add("Stick", "type=weapon");
            Data.Add("Bow", "type=weapon range_damage=3");
            Data.Add("Charm", "type=mystech");
            Data.Add("Salve", "type=item effect=add_hp:20 use_target=party use_context=battle");
            Data.Add("Bomb", "type=item effect=hurt:9 use_target=monster");
            Data.Add("Key", "type=item");
            Data.Add("Jab", "effect=hurt:5 use_target=monster bouge_cost=10");
            Data.Add("Mend", "effect=haste:1;party:1 use_target=party bouge_cost=20");
            Data.Add("Storm", "effect=hurt:5;radial:2000 use_target=monster bouge_cost=21");
            party.Things.Add(new Thing("Salve", 2));
            party.Things.Add(new Thing("Key"));
            party.Things.Add(new Thing("Bomb", 11));
        }

        private Battle Lay(string spots)
        {
            string[] words = Enumerable.Repeat(string.Empty, LAST_SPOT + 1).ToArray();
            words[8] = "nomove";
            words[9] = "nontarget";
            string[] own = spots.Split(new[] { ' ' }, 2);
            if (own.Length == 2)
            {
                words[int.Parse(own[0])] = own[1];
            }

            var blocks = new List<Block> { SpotBlock(1, words[1], 7, 4, 99, 8, 9, 6) };
            blocks.AddRange(Enumerable.Range(2, LAST_SPOT - 1).Select(one => SpotBlock(one, words[one])));
            blocks.Add(new Block(
                BlockKind.Arena, 0, Vector3.Zero, Vector3.Zero, new string[0], new Way[0], ChoiceData.Words(arena)));
            var battle = new Battle("cellar1", level, new BattleLayout(blocks));
            foreach (Block block in blocks.Where(one => one.Kind == BlockKind.Spot))
            {
                battle.Spots.Add(new Spot(block, level.Add(ChoiceData.Words("classname=spot"))));
            }

            return battle;
        }

        private Fighter Friend(string name, int spot)
        {
            var member = new Member(name) { MostBouge = 100f };
            party.Members.Add(member);
            return Add(member, string.Empty, Side.Party, spot);
        }

        private Fighter Add(Member member, string marks, Side side, int spot)
        {
            member.Health = 40f;
            var one = new Fighter(member, Data.Add(member.Name, marks), side, number++, null)
            {
                Spot = Battle.SpotOf(spot),
                Body = level.Add(ChoiceData.Words("classname=somebody")),
            };
            one.Body.Stops = Stops.Box;
            Battle.Fighters.Add(one);
            return one;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Asking;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Orders;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// A story and a level in which it is played. Before a level is entered a test says who is in the party and what is
    /// there. The leader stands at <see cref="HOME"/> and faces along X, so the others stand at smaller X.
    /// </summary>
    internal sealed class PartyStage
    {
        public static readonly Vector3 HOME = new Vector3(1000f, 200f, 30f);

        private readonly IOrders orders;
        private IOrdersRun run;

        /// <param name="party">Who is in it, in the order in which they joined. The first leads.</param>
        public PartyStage(params string[] party)
        {
            Requests = new OrderRequests(Said);
            orders = OrdersUnderTest.Create(
                new PartyMakers(), new OrderLights(), Members, Settings, Holds, Requests, Dialogs, new OrderTable(),
                line => Logged.Add(line));
            foreach (string name in party)
            {
                Members.Join(Story.Party, name);
            }

            Prepare();
        }

        public Story Story { get; } = new Story();

        public Party Party => Story.Party;

        public PartyMembers Members { get; } = new PartyMembers();

        public PartySettings Settings { get; } = new PartySettings();

        public Holds Holds { get; } = new Holds();

        public OrderRequests Requests { get; }

        public OrderTable Dialogs { get; } = new OrderTable();

        /// <summary>What was asked of the view and of the story, in its order.</summary>
        public List<string> Said { get; } = new List<string>();

        public List<string> Logged { get; } = new List<string>();

        public Dictionary<string, double> Numbers { get; } = new Dictionary<string, double>();

        public Dictionary<string, string> Texts { get; } = new Dictionary<string, string>();

        public Level Level { get; private set; }

        public PartyWalks Walks { get; private set; }

        /// <summary>The classes of the leader and of the two others, without the word that all begin with.</summary>
        public string InTheLevel => string.Join(
            " ", Level.Companions.Prepend(Level.Leader)
                .Select(one => one == null ? "-" : one.Words["classname"].Replace("character_", "")));

        /// <summary>Who is in the party, the leader with a star.</summary>
        public string InTheParty =>
            string.Join(" ", Party.Members.Select(one => one.Name + (one == Party.Leader ? "*" : "")));

        /// <summary>A new level with the world and the leader of the party, not entered yet.</summary>
        /// <param name="ticks">How many have run in it: some in a level of a save.</param>
        public void Prepare(long ticks = 0)
        {
            Level = new Level(null) { Ticks = ticks, Space = new NoSpace() };
            Level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn" });
            if (Party.Leader != null)
            {
                Level.Leader = Add("character_" + Party.Leader.Name.ToLowerInvariant(), HOME);
            }

            Walks = new PartyWalks(Level);
        }

        /// <summary>Somebody or something that the map or the save has.</summary>
        /// <param name="more">Further words, each key before its value.</param>
        public Entity Add(string className, Vector3 place, params string[] more)
        {
            var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["classname"] = className };
            for (int index = 0; index < more.Length; index += 2)
            {
                words[more[index]] = more[index + 1];
            }

            Entity made = Level.Add(words, PartyMakers.KindOf(className));
            made.PutAt(place, Vector3.Zero);
            made.Stops = Stops.Box;
            return made;
        }

        public PartyStage Enter(bool isNew = true)
        {
            run = orders.Enter(Level, Story, isNew, new OrderMovers(Said), Walks, new OrderView(Said, Level));
            return this;
        }

        public void Leave() => orders.Leave();

        /// <summary>For the story of another one, as if it came out of a save. No level is entered here.</summary>
        public void EndSplitOf(PartyStage other) => orders.EndSplit(other.Story);

        /// <summary>Runs lines of a dialog.</summary>
        public PartyStage Say(params string[] lines)
        {
            foreach (string line in lines)
            {
                Dialogs.Run(new OrderCall(line, Numbers, Texts));
            }

            return this;
        }

        public void Tick()
        {
            Level.Ticks++;
            foreach (Entity one in Level.Entities)
            {
                if (one.Driver == Driver.Walk)
                {
                    Walks.Tick(one);
                }
            }
        }

        public void Frame() => run.Frame();

        public void LineUp() => run.LineUp();

        /// <summary>The first of a character's class; null for none.</summary>
        public Entity Who(string name) => Level.Entities.FirstOrDefault(
            one => one.Words["classname"] == "character_" + name.ToLowerInvariant());

        /// <summary>Whom somebody follows, by the short name, and how far behind; "-" for nobody.</summary>
        public string Following(string name) => Who(name).Walk?.Follows is Entity whom
            ? FormattableString.Invariant(
                $"{whom.Words["classname"].Replace("character_", "")} {Who(name).Walk.Distance:0.##}")
            : "-";

        /// <summary>Those of the seven numbers that are not 0.</summary>
        public string InNumbers() => string.Join(" ", Story.Variables.Numbers
            .Where(one => one.Key.EndsWith("_in_party", StringComparison.OrdinalIgnoreCase) && one.Value == 1.0)
            .Select(one => one.Key.ToLowerInvariant().Replace("_in_party", "")).OrderBy(one => one));
    }
}

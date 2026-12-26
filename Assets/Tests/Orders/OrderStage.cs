using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Asking;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Orders;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// A level with the world, number 0, and the leader, number 1, whose variable is "hero". Whoever is added has a
    /// variable for his number too.
    /// </summary>
    internal sealed class OrderStage
    {
        public static readonly Vector3 HOME = new Vector3(10f, 20f, 30f);

        private readonly IOrders orders;
        private IOrdersRun run;

        public OrderStage()
        {
            Walks = new OrderWalks(Said);
            Requests = new OrderRequests(Said);
            orders = OrdersUnderTest.Create(
                Makers, new OrderLights(), new PartyMembers(), new PartySettings(), Holds, Requests, Dialogs, Console,
                line => Logged.Add(line));
            Dialogs.Add("cam_anoxmariomode", call => Said.Add("camera " + call.Number(0)));
            Enter();
        }

        /// <summary>All that was asked of other parts, in its order.</summary>
        public List<string> Said { get; } = new List<string>();

        public List<string> Logged { get; } = new List<string>();

        public Dictionary<string, double> Numbers { get; } = new Dictionary<string, double>();

        public Dictionary<string, string> Texts { get; } = new Dictionary<string, string>();

        public Holds Holds { get; } = new Holds();

        public ICommands Dialogs { get; } = new OrderTable();

        public ICommands Console { get; } = new OrderTable();

        public OrderMakers Makers { get; } = new OrderMakers();

        public OrderWalks Walks { get; }

        public OrderRequests Requests { get; }

        public Level Level { get; private set; }

        public Entity Hero => Level.Leader;

        /// <summary>A level of its own, with nobody but the leader.</summary>
        public void Enter()
        {
            Level = new Level(null) { Ticks = 100, Space = new NoSpace() };
            Level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn", ["sequence"] = "1:1" });
            Level.Leader = Level.Add(
                1, new Dictionary<string, string> { ["classname"] = "character_hero", ["sequence"] = "7:1" },
                new EntityKind("character_hero", Nature.Member));
            Level.Leader.PutAt(HOME, Vector3.Zero);
            Numbers["hero"] = 1;
            run = orders.Enter(Level, new Story(), true, new OrderMovers(Said), Walks, new OrderView(Said, Level));
        }

        public void Leave() => orders.Leave();

        /// <summary>Somebody whose "targetname" is his variable too.</summary>
        /// <param name="more">Further words, each key before its value.</param>
        public Entity Add(string name, Vector3 place, params string[] more)
        {
            var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["classname"] = "npc", ["targetname"] = name,
            };
            for (int index = 0; index < more.Length; index += 2)
            {
                words[more[index]] = more[index + 1];
            }

            return Add(name, place, words, new EntityKind(words["classname"], Nature.Character));
        }

        public Entity Add(string variable, Vector3 place, Dictionary<string, string> words, EntityKind kind)
        {
            Entity made = Level.Add(words, kind);
            made.PutAt(place, Vector3.Zero);
            made.Stops = Stops.Box;
            Numbers[variable] = made.Number;
            Tick();
            return made;
        }

        /// <summary>Runs a line of a dialog.</summary>
        public OrderStage Say(string line)
        {
            Dialogs.Run(new OrderCall(line, Numbers, Texts));
            return this;
        }

        /// <summary>Runs a line of the console.</summary>
        public OrderStage Tell(string line)
        {
            Console.Run(new OrderCall(line, Numbers, Texts));
            return this;
        }

        public void Tick() => Level.Ticks++;

        public void Frame() => run.Frame();
    }
}

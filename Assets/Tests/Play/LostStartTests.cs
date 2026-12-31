using System;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using NUnit.Framework;
using Overdue.Basics;
using Overdue.Play;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>The way back from the strip, whose start the tunnel does not have, and our mend of it.</summary>
    public sealed class LostStartTests
    {
        private const string TUNNEL = "servicetunnel";
        private const string LEADER = "character_boots";

        private static readonly Vector2 FIRST = new Vector2(100f, 0f);
        private static readonly Vector2 BY_THE_LAB = new Vector2(300f, 0f);

        private Choices choices;
        private Parts parts;
        private Game game;

        [SetUp]
        public void MakeGame()
        {
            var files = new MadeUpFiles();
            var map = new MadeUpMap
            {
                Things = "{ \"classname\" \"worldspawn\" }" + Start("fromstarport", FIRST)
                    + Start("fromlabbuilding", BY_THE_LAB),
            };
            files.All["maps/" + TUNNEL + ".bsp"] = map.ToFile();
            files.All["maps/attic.bsp"] = map.ToFile();
            files.All["models/entity.dat"] = GameText.ENCODING.GetBytes(
                MadeUpTable.Line(LEADER, "char", box: "-12|-12|0|12|12|64", gait: "60|180", speed: "6"));
            choices = new Choices { MendsBlockedWays = true };
            parts = MadeUpParts.Of(files, _ => { }, choices: choices);
            game = new Game(parts, null);
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void ItEndsByTheLab() => Assert.That(PlaceIn(TUNNEL, "FromSunstrip"), Is.EqualTo(BY_THE_LAB));

        [Test]
        public void ItEndsWhereItDidWhenThePlayerWantsNoMend()
        {
            choices.MendsBlockedWays = false;

            Assert.That(PlaceIn(TUNNEL, "fromsunstrip"), Is.EqualTo(FIRST));
        }

        [TestCase(TUNNEL, "fromstarport")]
        [TestCase(TUNNEL, "fromnowhere")]
        [TestCase(TUNNEL, null)]
        [TestCase("attic", "fromsunstrip")]
        public void AllOtherWaysStayAsTheyAre(string map, string start) =>
            Assert.That(PlaceIn(map, start), Is.EqualTo(FIRST));

        private static string Start(string name, Vector2 place) =>
            $"{{ \"classname\" \"info_player_start\" \"targetname\" \"{name}\" \"origin\" \"{place.X} {place.Y} 0\" }}";

        // Where he stands on the floor.
        private Vector2 PlaceIn(string map, string start)
        {
            game.EnterMap(map, LEADER, start);
            Stopwatch waited = Stopwatch.StartNew();
            while (game.IsLoading)
            {
                Assert.That(waited.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
                game.Frame(new FrameInput(0f));
                Thread.Sleep(1);
            }

            Vector3 place = game.Level.Leader.Place;
            return new Vector2(place.X, place.Y);
        }
    }
}

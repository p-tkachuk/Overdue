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
    /// <summary>
    /// The way back from the strip, whose start the tunnel does not have, and our mend of it; and an exit whose map
    /// forgets to name a start.
    /// </summary>
    public sealed class LostStartTests
    {
        private const string TUNNEL = "servicetunnel";
        private const string CELLAR = "cellar";
        private const string STREET = "street";
        private const string LEADER = "character_boots";

        // For a tick, in seconds.
        private const float LONG_ENOUGH = 0.1f;

        private static readonly Vector2 FIRST = new Vector2(100f, 0f);
        private static readonly Vector2 BY_THE_LAB = new Vector2(300f, 0f);
        private static readonly Vector2 WITHOUT_A_NAME = new Vector2(500f, 0f);
        private static readonly Vector3 IN_THE_EXIT = new Vector3(900f, 0f, 0f);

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
            files.All["maps/" + STREET + ".bsp"] = new MadeUpMap
            {
                Things = "{ \"classname\" \"worldspawn\" }" + Start("fromcellar", FIRST)
                    + $"{{ \"classname\" \"info_player_start\" \"origin\" \"{WITHOUT_A_NAME.X} 0 0\" }}",
            }.ToFile();
            var cellar = new MadeUpMap
            {
                Things = "{ \"classname\" \"worldspawn\" }" + Start("fromstreet", FIRST)
                    + $"{{ \"classname\" \"trigger_changelevel\" \"map\" \"{STREET}\" \"model\" \"*1\" }}",
            };
            cellar.Boxes[1] = (IN_THE_EXIT - new Vector3(60f), IN_THE_EXIT + new Vector3(60f));
            files.All["maps/" + CELLAR + ".bsp"] = cellar.ToFile();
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

        [Test]
        public void AnExitThatNamesNoStartLeadsToTheFirst()
        {
            PlaceIn(CELLAR, null);

            game.Level.Leader.PutAt(IN_THE_EXIT, Vector3.Zero);
            game.Frame(new FrameInput(LONG_ENOUGH));
            Assert.That(game.IsLoading);

            Assert.That(PlaceWhenThere(), Is.EqualTo(FIRST));
            Assert.That(game.Level.Map.Name, Is.EqualTo(STREET));
        }

        [Test]
        public void ALineThatNamesNoStartLeadsToTheOneWithoutAName() =>
            Assert.That(PlaceIn(STREET, null), Is.EqualTo(WITHOUT_A_NAME));

        private static string Start(string name, Vector2 place) =>
            $"{{ \"classname\" \"info_player_start\" \"targetname\" \"{name}\" \"origin\" \"{place.X} {place.Y} 0\" }}";

        // Where he stands on the floor.
        private Vector2 PlaceIn(string map, string start)
        {
            game.EnterMap(map, LEADER, start);
            return PlaceWhenThere();
        }

        private Vector2 PlaceWhenThere()
        {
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

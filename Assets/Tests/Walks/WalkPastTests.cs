using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>
    /// How he gets by those who stand in his way, and that neither they nor a corner without room keep him for good.
    /// </summary>
    [TestFixture]
    internal sealed class WalkPastTests
    {
        private static readonly Vector3 FAR = new Vector3(900f, 0f, 20f);

        private static Street Along(Vector3 far, params string[] words)
        {
            var street = new Street();
            street.AddCorner(
                "far", far, words.Concat(new[] { "target", "home", "touchconsole", "there" }).ToArray());
            street.AddCorner("home", Vector3.Zero, "target", "far");
            return street;
        }

        // Walls to his left, to his right and behind him, and somebody ahead. He can go so far to each side.
        private static void ShutIn(Street street, float room)
        {
            float wall = Street.HALF_WIDTH + room;
            street.Build(new Vector3(-wall - 20f, -wall - 20f, 0f), new Vector3(-wall, wall + 20f, 100f));
            street.Build(new Vector3(-wall, wall, 0f), new Vector3(wall + 40f, wall + 20f, 100f));
            street.Build(new Vector3(-wall, -wall - 20f, 0f), new Vector3(wall + 40f, -wall, 100f));
            street.AddSomebody(null, new Vector3(wall + Street.HALF_WIDTH, 0f, 0f));
        }

        private static float LongestStep(IReadOnlyList<Vector3> places) =>
            places.Zip(places.Skip(1), Street.Between).Max();

        [TestCase(4f)]
        [TestCase(6f)]
        [TestCase(8f)]
        [TestCase(10f)]
        [TestCase(12f)]
        public void WhoIsShutInBySomebodyAppearsAtHisCorner(float room)
        {
            Street street = Along(FAR);
            ShutIn(street, room);
            Entity who = street.AddWalker("far", Vector3.Zero);
            street.Enter();
            street.Until(() => who.Place.X > 100f, 80);
            Assert.That(Street.Between(who.Place, FAR), Is.LessThan(0.01f));
            Assert.That(who.PlaceBefore, Is.EqualTo(who.Place), "Nobody sees him go there.");
        }

        [Test]
        public void OnlyFiveSecondsWithoutComingNearerCount()
        {
            // Somebody walks ahead of him all the way, and no faster than he does.
            Street street = Along(new Vector3(1500f, 0f, 20f));
            street.AddCorner("farther", new Vector3(3000f, 0f, 20f));
            street.AddWalker("farther", new Vector3(60f, 0f, 0f), 7f);
            List<Vector3> places = street.Watch(street.AddWalker("far", Vector3.Zero), 150);
            Assert.That(LongestStep(places), Is.LessThan(8.1f));
            Assert.That(places.Last().X, Is.GreaterThan(800f));
        }

        [TestCase("1")]
        [TestCase("0")]
        public void WhoFindsSomebodyOnHisCornerIsThereBesideHim(string wait)
        {
            Street street = Along(FAR, "wait", wait);
            Entity other = street.AddSomebody(null, new Vector3(FAR.X, FAR.Y, 0f));
            Entity who = street.AddWalker("far", Vector3.Zero);
            street.Enter();
            street.Until(() => street.Requests.Asked.Contains("line there"), 260);
            Assert.That(Street.Between(who.Place, FAR), Is.LessThan(64f));
            Assert.That(Street.Between(other.Place, FAR), Is.LessThan(0.01f));
        }

        [TestCase(-40f, 0f, 40f)]
        [TestCase(-80f, -40f, 0f)]
        [TestCase(-36f, 0f, 36f)]
        public void HeGoesRoundARowOfPeople(float first, float second, float third)
        {
            Street street = Along(FAR);
            foreach (float beside in new[] { first, second, third })
            {
                street.AddSomebody(null, new Vector3(300f, beside, 0f));
            }

            List<Vector3> places = street.Watch(street.AddWalker("far", Vector3.Zero), 220);
            Assert.That(street.Requests.Asked, Is.Not.Empty, "He has got there.");
            Assert.That(LongestStep(places), Is.LessThan(8.1f), "On his feet.");
        }

        [Test]
        public void HeGoesByWhoStandsAtAWall()
        {
            Street street = Along(FAR);
            street.Build(new Vector3(-100f, -60f, 0f), new Vector3(1000f, -40f, 100f));
            street.AddSomebody(null, new Vector3(300f, -20f, 0f));
            List<Vector3> places = street.Watch(street.AddWalker("far", Vector3.Zero), 200);
            Assert.That(street.Requests.Asked, Is.Not.Empty, "He has got there.");
            Assert.That(LongestStep(places), Is.LessThan(8.1f), "On his feet.");
        }

        [Test]
        public void UnderALowCeilingHeAppearsUnderHisCorner()
        {
            var corner = new Vector3(900f, 0f, 50f);
            Street street = Along(corner);
            street.AddBody("func_plat", new Vector3(100f, -900f, 0f), new Vector3(116f, 900f, 100f));
            street.Build(new Vector3(700f, -200f, 80f), new Vector3(1100f, 200f, 120f));
            Entity who = street.AddWalker("far", Vector3.Zero);
            street.Enter();
            street.Until(() => who.Place.X > 300f);
            Assert.That(Street.Between(who.Place, corner), Is.LessThan(0.01f));
            Assert.That(who.Place.Z, Is.EqualTo(Street.OVER).Within(0.1f));
        }

        [TestCase(100f, true)]
        [TestCase(140f, false)]
        public void UnderAHighCornerHeAppearsOnTheGround(float height, bool isPut)
        {
            var corner = new Vector3(900f, 0f, height);
            Street street = Along(corner);
            street.AddBody("func_plat", new Vector3(100f, -900f, 0f), new Vector3(116f, 900f, 100f));
            List<Vector3> places = street.Watch(street.AddWalker("far", Vector3.Zero), 100);
            Assert.That(places.Any(place => Street.Between(place, corner) < 0.01f), Is.EqualTo(isPut));
            Assert.That(places.Max(place => place.Z), Is.EqualTo(Street.OVER).Within(0.1f));
        }

        [Test]
        public void AnErrandEndsAlsoWhereThereIsNoRoomForHim()
        {
            var street = new Street();
            var place = new Vector3(300f, 0f, Street.OVER);
            street.Build(new Vector3(260f, 10f, 0f), new Vector3(340f, 60f, 100f));
            street.Build(new Vector3(260f, -60f, 0f), new Vector3(340f, -10f, 100f));
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.Send(who, new Errand { Place = place, Reach = 16f, IsExact = true });
            street.Until(() => who.Walk.Finished == 1, 300);
            Assert.That(Street.Between(who.Place, place), Is.LessThan(0.01f));
        }

        [TestCase(6f)]
        [TestCase(8f)]
        [TestCase(10f)]
        public void NobodyKeepsHimForGoodFromTheOneAfterWhomHeGoes(float room)
        {
            var street = new Street();
            ShutIn(street, room);
            Entity other = street.AddSomebody(null, new Vector3(600f, 0f, 0f));
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.Send(who, new Errand { After = other });
            street.Until(() => who.Walk.Finished == 1, 150);
            Assert.That(Street.Between(who.Place, other.Place), Is.LessThan(0.01f));
        }
    }
}

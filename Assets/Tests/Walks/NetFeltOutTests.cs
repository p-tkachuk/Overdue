using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>
    /// How a net is felt out, to a hair. It has 21 by 25 cells whose borders are at multiples of 32, as in
    /// <see cref="NetTests"/>.
    /// </summary>
    public class NetFeltOutTests
    {
        private static readonly Vector3 HERE = new Vector3(16f, 16f, 0f);
        private static readonly Vector3 THERE = new Vector3(310f, 20f, 0f);

        // It is over the floor by less than 18, and the way goes on the floor all the same.
        [Test]
        public void ANetMayHangALittleOverTheFloor()
        {
            var street = new Street();
            street.AddNet(new Vector3(128f, 0f, 48f), new Vector3(-256f, -352f, -32f), new Vector3(352f, 352f, 32f));
            Entity who = street.AddSomebody(null, HERE);
            street.Run.Send(who, To(THERE, 0f));
            street.Pass();
            Assert.That(who.Walk.IsOnWay, Is.True);
            Assert.That(street.Watch(who, 90).Max(place => place.Z), Is.EqualTo(Street.OVER).Within(0.2f));
        }

        // The middles of the first one's cells are at 304 and of the second one's at 288 or 352.
        [Test]
        public void OfTwoNetsTheFirstCounts()
        {
            Street street = Room();
            street.AddNet(
                new Vector3(128f, 0f, 32f), new Vector3(-256f, -352f, -32f), new Vector3(352f, 352f, 32f),
                "gridsize", "64");
            Entity who = street.AddSomebody(null, HERE);
            street.Run.Send(who, To(THERE, 0f));
            street.Until(() => who.Walk.Errand == null);
            Assert.That(who.Place.X, Is.EqualTo(304f).Within(0.01f));
        }

        // The box that is let down is 31.968 wide: the gap goes from a little beside the cell's one border to a little
        // before its other. The wall is lower than the net, and higher than one could step.
        [TestCase(0.01f, true)]
        [TestCase(0.05f, false)]
        public void TheBoxThatIsLetDownIsAHairLessThanTheCell(float beside, bool hasWay)
        {
            Street street = Room();
            street.Build(new Vector3(160f, -500f, -10f), new Vector3(176f, 96f + beside, 30f));
            street.Build(new Vector3(160f, 128f - beside, -10f), new Vector3(176f, 501f, 30f));
            Assert.That(HasWayThrough(street), Is.EqualTo(hasWay));
        }

        // The one that is carried is 15.984 wide. The walls are thin and stand between two cells, where only it comes.
        [TestCase(7.996f, true)]
        [TestCase(7.98f, false)]
        public void TheBoxThatIsCarriedIsAHairLessThanHalfTheCell(float beside, bool hasWay)
        {
            Street street = Room();
            street.Build(new Vector3(159.99f, -500f, -10f), new Vector3(160.01f, 112f - beside, 200f));
            street.Build(new Vector3(159.99f, 112f + beside, -10f), new Vector3(160.01f, 501f, 200f));
            Assert.That(HasWayThrough(street), Is.EqualTo(hasWay));
        }

        private static bool HasWayThrough(Street street)
        {
            Entity who = street.AddSomebody(null, HERE);
            street.Run.Send(who, To(THERE, 0f));
            street.Pass();
            return who.Walk.IsOnWay;
        }

        private static Street Room()
        {
            var street = new Street();
            street.AddNet(new Vector3(128f, 0f, 32f), new Vector3(-256f, -352f, -32f), new Vector3(352f, 352f, 32f));
            return street;
        }

        private static Errand To(Vector3 place, float yaw) =>
            new Errand { Place = place, Reach = 32f, IsExact = true, Yaw = yaw };
    }
}

using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    public class ErrandAfterTests
    {
        [Test]
        public void HeGoesUntilHeTouches()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            Entity other = street.AddSomebody(null, new Vector3(300f, 0f, 0f));
            street.Run.Send(who, new Errand { After = other });
            street.Until(() => who.Walk.Errand == null);

            // His box counts half as large again: 24 to each side, and 16 of the other's.
            Assert.That(Beside(who, other), Is.InRange(31.9f, 40.1f));
            Assert.That(who.Walk.Finished, Is.EqualTo(1));
            Assert.That(who.Driver, Is.EqualTo(Driver.Nobody));
        }

        [Test]
        public void HeGoesWhereTheOtherGoes()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero, 12f);
            Entity other = street.AddLeader(new Vector3(200f, 0f, 0f));
            var errand = new Errand { After = other, Yaw = 90f, Reach = 500f, IsExact = true };
            street.Run.Send(who, errand);
            street.Pass(3);
            for (int step = 1; step <= 80 && who.Walk.Errand != null; step++)
            {
                street.Lead(new Vector3(200f, step * 5f, 0f), 5f);
            }

            Assert.That(who.Place.Y, Is.GreaterThan(50f));

            // The other may have gone on by a step or two since.
            Assert.That(Beside(who, other), Is.InRange(20f, 60.1f));
            Assert.That(who.Walk.Finished, Is.EqualTo(1));
        }

        [Test]
        public void ItIsWrittenDownWhereTheOtherIs()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            Entity other = street.AddSomebody(null, new Vector3(300f, 0f, 0f));
            var errand = new Errand { After = other };
            street.Run.Send(who, errand);
            street.Pass();
            Assert.That(errand.Place, Is.EqualTo(other.Place));
            other.PutAt(new Vector3(0f, 300f, 0f), Vector3.Zero);
            street.Pass(12);
            Assert.That(errand.Place, Is.EqualTo(other.Place));
            Assert.That(who.Place.Y, Is.GreaterThan(30f));
        }

        [Test]
        public void ItIsOverWhenTheOtherIsGoneAndDoesNotCount()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            Entity other = street.AddSomebody(null, new Vector3(300f, 0f, 0f));
            street.Run.Send(who, new Errand { After = other });
            street.Pass(5);
            street.Level.Remove(other);
            street.Pass(2);
            Assert.That(who.Walk.Errand, Is.Null);
            Assert.That(who.Walk.Finished, Is.EqualTo(0));
            Assert.That(who.Driver, Is.EqualTo(Driver.Nobody));
        }

        [Test]
        public void HeightsCountForTouching()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            Entity other = street.AddSomebody(null, new Vector3(120f, 0f, 0f));

            // His box half as large again is 96 high.
            other.PutAt(new Vector3(120f, 0f, 100f), Vector3.Zero);
            street.Run.Send(who, new Errand { After = other });
            street.Pass(11);
            Assert.That(who.Walk.Errand, Is.Not.Null);
            other.PutAt(new Vector3(who.Place.X + 38f, who.Place.Y, 90f), Vector3.Zero);
            street.Until(() => who.Walk.Errand == null, 20);
            Assert.That(who.Walk.Finished, Is.EqualTo(1));
        }

        // Along the axis on which they are farther from each other.
        private static float Beside(Entity one, Entity other)
        {
            Vector3 apart = Vector3.Abs(one.Place - other.Place);
            return MathF.Max(apart.X, apart.Y);
        }
    }
}

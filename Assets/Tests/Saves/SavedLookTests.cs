using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>What an entity is and looks like.</summary>
    internal sealed class SavedLookTests : SaveTestBase
    {
        [Test]
        public void AnEntityStandsWhereItStoodAndIsNotOnItsWay()
        {
            Entity crate = OnlyMade(new WrittenEntity(2, "Crate").At(-10f, 20.5f, 3f)
                .Three(136, new Vector3(10f, 270f, -5f)).Three(148, new Vector3(500f, 0f, 0f))
                .Three(1776, new Vector3(-16f, -8f, 0f)).Three(1788, new Vector3(16f, 8f, 40f))
                .Three(1860, new Vector3(50f, 0f, 0f)));

            Assert.That(crate.Place, Is.EqualTo(new Vector3(-10f, 20.5f, 3f)));
            Assert.That(crate.PlaceBefore, Is.EqualTo(crate.Place));
            Assert.That(crate.Angles, Is.EqualTo(new Vector3(10f, 270f, -5f)));
            Assert.That(crate.AnglesBefore, Is.EqualTo(crate.Angles));
            Assert.That(crate.Lowest, Is.EqualTo(new Vector3(-16f, -8f, 0f)));
            Assert.That(crate.Highest, Is.EqualTo(new Vector3(16f, 8f, 40f)));
            Assert.That(crate.Kind, Is.SameAs(Parts.Kinds.Find("crate")));
            Assert.That(crate.Driver, Is.EqualTo(Driver.Nobody));
            Assert.That(crate.Velocity, Is.EqualTo(Vector3.Zero), "only the leader's is of use");
        }

        [TestCase(0, Stops.Nothing)]
        [TestCase(1, Stops.Zone)]
        [TestCase(2, Stops.Box)]
        [TestCase(3, Stops.Body)]
        [TestCase(7, Stops.Nothing)]
        [TestCase(-1, Stops.Nothing)]
        public void ItStopsWhatItStopped(int written, Stops stops) =>
            Assert.That(OnlyMade(new WrittenEntity(2, "crate").Whole(272, written)).Stops, Is.EqualTo(stops));

        [Test]
        public void TheWorldItselfStopsNothing()
        {
            Entity world = LevelOf(new SavedMap("message", "Harbour")).Find(0);

            Assert.That(world.Stops, Is.EqualTo(Stops.Nothing));
            Assert.That(world.Look.Model, Is.Null);
            Assert.That(world.Look.Scale, Is.EqualTo(Vector3.One));
        }

        [Test]
        public void SomethingOfAKindLooksAsTheSaveSays()
        {
            Look look = OnlyMade(new WrittenEntity(2, "crate").Model("models/crate/crate.mda!OLD")
                .Three(112, new Vector3(2f, 1f, 0.5f)).Whole(104, 0x4000000).Three(160, new Vector3(0f, 0f, 8f))
                .Whole(16, -1).Three(48, new Vector3(1f, 0.5f, 0.25f)).Float(64, 0.1f).Float(68, -0.2f)).Look;

            Assert.That(look.Model, Is.EqualTo("models/crate/crate.mda!OLD"));
            Assert.That(look.Body, Is.EqualTo(0));
            Assert.That(look.Scale, Is.EqualTo(new Vector3(2f, 1f, 0.5f)));
            Assert.That(look.ScalesWhole, Is.True);
            Assert.That(look.Offset, Is.EqualTo(new Vector3(0f, 0f, 8f)));
            Assert.That(look.Lighting.Number, Is.EqualTo(Lighting.BY_COLOR));
            Assert.That(look.Lighting.Color, Is.EqualTo(new Vector3(1f, 0.5f, 0.25f)));
            Assert.That(look.Drift, Is.EqualTo(new Vector2(0.1f, -0.2f)));
            Assert.That(look.Blend, Is.EqualTo(Blend.Covers));
            Assert.That(look.IsHidden, Is.False);
        }

        [Test]
        public void SomethingWithoutAKindHasNoLookOfItsOwn()
        {
            Look look = OnlyMade(new WrittenEntity(2, "path_corner").Three(112, new Vector3(2f, 2f, 2f)).Model("x.md2")
                .Whole(104, 0x4000800).Three(160, Vector3.One).Whole(16, 500).Three(48, Vector3.One)).Look;

            Assert.That(look.Model, Is.Null);
            Assert.That(look.Scale, Is.EqualTo(Vector3.One));
            Assert.That(look.ScalesWhole, Is.False);
            Assert.That(look.Offset, Is.EqualTo(Vector3.Zero));
            Assert.That(look.Lighting.Number, Is.EqualTo(Lighting.BY_MAP));
            Assert.That(look.Lighting.Lamp, Is.Null);
        }

        [Test]
        public void SomethingCanBeSeenThrough()
        {
            Look look = OnlyMade(new WrittenEntity(2, "crate").Whole(184, 0x10000).Float(60, 0.4f)).Look;

            Assert.That(look.Blend, Is.EqualTo(Blend.Adds));
            Assert.That(look.Alpha, Is.EqualTo(0.4f));
        }

        [TestCase(1, 0, true)]
        [TestCase(5, 0, true)]
        [TestCase(4, 0, false)]
        [TestCase(0, 0x2000, true)]
        [TestCase(0, 0x800, false)]
        public void SomethingCanBeHidden(int first, int second, bool isHidden)
        {
            Entity crate = OnlyMade(new WrittenEntity(2, "crate").Whole(192, first).Whole(104, second));
            Assert.That(crate.Look.IsHidden, Is.EqualTo(isHidden));
        }

        [TestCase("*3", 3)]
        [TestCase("*4", 0)]
        [TestCase("*99999999999", 0)]
        [TestCase("*x", 0)]
        [TestCase("*-1", 0)]
        public void ABodyIsOneOfTheMaps(string model, int body)
        {
            Entity wall = Only(new WrittenEntity(2, "func_wall").Model(model), "classname", "func_wall", "model", model);

            Assert.That(wall.Look.Body, Is.EqualTo(body));
            Assert.That(wall.Look.Model, Is.Null);
        }

        [Test]
        public void AChestIsEmptyOnceItWasOpened()
        {
            Assert.That(OnlyMade(new WrittenEntity(2, "chest").Whole(208, 0x20000)).IsEmpty, Is.True);
            Assert.That(OnlyMade(new WrittenEntity(2, "chest").Whole(208, 0x4000)).IsEmpty, Is.False);
        }

        [Test]
        public void ASoundThatIsHeardIsThatOfTheMap()
        {
            var words = new[] { "classname", "func_rotating", "noise", "machines/pump.wav" };

            Assert.That(Only(new WrittenEntity(2, "func_rotating").Whole(72, 0x4011), words).Hum,
                Is.EqualTo("machines/pump.wav"));
            Assert.That(Only(new WrittenEntity(2, "func_rotating").Whole(72, 0x8011), words).Hum, Is.Null);
            Assert.That(OnlyMade(new WrittenEntity(2, "func_rotating").Whole(72, 0x4011)).Hum, Is.Null);
        }

        [TestCase("0", "waves.wav")]
        [TestCase("4.5", null)]
        public void ASpeakerWithPausesIsNotHeardAllTheTime(string wait, string hum)
        {
            Entity speaker = Only(
                new WrittenEntity(2, "target_speaker").Whole(72, 0x4011).Whole(200, 1).Float(1760, float.Parse(wait)),
                "classname", "target_speaker", "noise", "waves.wav", "wait", wait, "spawnflags", "1");
            Assert.That(speaker.Hum, Is.EqualTo(hum));
        }

        [Test]
        public void NumbersThatAreNoneAreNothing()
        {
            Entity crate = OnlyMade(new WrittenEntity(2, "crate").At(float.NaN, float.PositiveInfinity, 5f)
                .Float(60, float.NaN).Three(1776, new Vector3(float.NegativeInfinity)));

            Assert.That(crate.Place, Is.EqualTo(new Vector3(0f, 0f, 5f)));
            Assert.That(crate.Look.Alpha, Is.EqualTo(0f));
            Assert.That(crate.Lowest, Is.EqualTo(Vector3.Zero));
        }
    }
}

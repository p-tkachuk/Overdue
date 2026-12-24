using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Tests
{
    public sealed class EntityLookTests
    {
        [Test]
        public void AThingStandsWhereTheMapPutsIt()
        {
            Entity entity = Enter("classname", "crate", "origin", "10 -20.5  30");

            Assert.That(entity.Place, Is.EqualTo(new Vector3(10f, -20.5f, 30f)));
            Assert.That(entity.PlaceBefore, Is.EqualTo(entity.Place));
        }

        [Test]
        public void AngleIsItsYaw() =>
            Assert.That(Enter("classname", "crate", "angle", " 135").Angles, Is.EqualTo(new Vector3(0f, 135f, 0f)));

        [Test]
        public void AnglesArePitchYawAndRoll() =>
            Assert.That(
                Enter("classname", "crate", "angles", "  10   20 -30").Angles, Is.EqualTo(new Vector3(10f, 20f, -30f)));

        [Test]
        public void ItsBoxIsThatOfItsKindWhateverItsScale()
        {
            Entity entity = Enter("classname", "crate", "scale", "3 3 3");

            Assert.That(entity.Lowest, Is.EqualTo(new Vector3(-8f, -8f, 0f)));
            Assert.That(entity.Highest, Is.EqualTo(new Vector3(8f, 8f, 16f)));
        }

        [TestCase("crate", Stops.Box)]
        [TestCase("coin", Stops.Nothing)]
        [TestCase("clerk", Stops.Box)]
        public void OnlyTheSolidStop(string name, Stops stops) =>
            Assert.That(Enter("classname", name).Stops, Is.EqualTo(stops));

        [Test]
        public void ItsModelIsThatOfItsKind()
        {
            Look look = Enter("classname", "clerk").Look;

            Assert.That(look.Model, Is.EqualTo("models/clerk/clerk.mda!SUIT"));
            Assert.That(look.Body, Is.Zero);
            Assert.That(look.IsHidden, Is.False);
        }

        [Test]
        public void TheScaleOfTheMapIsTimesThatOfTheKind() =>
            Assert.That(
                Enter("classname", "lantern", "scale", "0.5 1 2").Look.Scale, Is.EqualTo(new Vector3(1f, 3f, 8f)));

        [Test]
        public void WithoutAScaleItHasThatOfItsKind() =>
            Assert.That(Enter("classname", "lantern").Look.Scale, Is.EqualTo(new Vector3(2f, 3f, 4f)));

        [Test]
        public void AnOffsetOnlyMovesTheModel()
        {
            Entity entity = Enter("classname", "crate", "origin", "1 2 3", "offset", "0 0  -4");

            Assert.That(entity.Look.Offset, Is.EqualTo(new Vector3(0f, 0f, -4f)));
            Assert.That(entity.Place, Is.EqualTo(new Vector3(1f, 2f, 3f)));
        }

        [Test]
        public void AKeySaysThatTheWholeModelIsScaled()
        {
            Assert.That(Enter("classname", "crate", "newscaling", "1").Look.ScalesWhole, Is.True);
            Assert.That(Enter("classname", "crate", "newscaling", "0").Look.ScalesWhole, Is.False);
            Assert.That(Enter("classname", "crate").Look.ScalesWhole, Is.False);
        }

        [Test]
        public void OneCanBeSeenThrough()
        {
            Look look = Enter("classname", "crate", "alphaflags", "1", "alpha", ".25").Look;

            Assert.That(look.Blend, Is.EqualTo(Blend.Adds));
            Assert.That(look.Alpha, Is.EqualTo(0.25f));
        }

        [Test]
        public void MostAreNotSeenThrough()
        {
            Look look = Enter("classname", "crate").Look;

            Assert.That(look.Blend, Is.EqualTo(Blend.Covers));
            Assert.That(look.Alpha, Is.Zero);
        }

        [Test]
        public void PicturesCanDrift() =>
            Assert.That(
                Enter("classname", "crate", "scrollx", ".5", "scrolly", "-1").Look.Drift,
                Is.EqualTo(new Vector2(0.5f, -1f)));

        [Test]
        public void OneIsLitByWhatTheMapWritesAboutIt() =>
            Assert.That(
                Enter("classname", "crate", MadeUpLights.OF_THING, "250").Look.Lighting.Number, Is.EqualTo(250));

        [Test]
        public void TheLampOfTheWorldShinesOnThoseWhoseKindHasIt()
        {
            Level level = LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights()).Enter(
                new WrittenMap().With("classname", "worldspawn", MadeUpLights.OF_WORLD, "7")
                    .With("classname", "lantern").With("classname", "crate"),
                new Arrival());

            Assert.That(level.Lamp.Color.X, Is.EqualTo(7f));
            Assert.That(level.Find(2).Look.Lighting.Lamp, Is.SameAs(level.Lamp));
            Assert.That(level.Find(3).Look.Lighting.Lamp, Is.Null);
        }

        [TestCase("origin", "here")]
        [TestCase("origin", "1 2")]
        [TestCase("origin", "")]
        [TestCase("angle", "north")]
        [TestCase("angles", "1 x 3")]
        [TestCase("scale", "large")]
        [TestCase("scale", "")]
        [TestCase("offset", "1e99 - +")]
        [TestCase("alpha", "half")]
        [TestCase("scrollx", ".")]
        [TestCase("spawncondition", "((((")]
        [TestCase("spawncondition", "99999999999999999999 == one")]
        [TestCase("spawncondition", ")(")]
        [TestCase("classname", "")]
        public void ABrokenThingDoesNotStopTheLevel(string key, string value)
        {
            var words = new Dictionary<string, string> { ["classname"] = "crate", ["alphaflags"] = "1", [key] = value };
            WrittenMap map = new WrittenMap().With(words.SelectMany(word => new[] { word.Key, word.Value }).ToArray());

            Assert.That(
                LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights()).Enter(map, new Arrival()), Is.Not.Null);
        }

        private static Entity Enter(params string[] words) =>
            LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights())
                .Enter(new WrittenMap().With(words), new Arrival()).Find(2);
    }
}

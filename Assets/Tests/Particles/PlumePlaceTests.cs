using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>Where a plume comes out, and in which direction.</summary>
    public sealed class PlumePlaceTests
    {
        // A single millisecond may be counted sooner or later.
        private const float IN_TIME = 0.15f;

        // One particle at each full tenth of a second, which goes straight ahead with 100 units a second.
        private static readonly string[] AHEAD =
        {
            "generator : a", "flow : 1000 : 0 : 10", "alpha : 100 : 0 : 255", "angle : 0 : 0 : 0 : 0",
            "initvel : 0 : 0 : 100 : 100",
        };

        private ParticleStage stage;
        private Entity entity;

        [SetUp]
        public void SetUp()
        {
            stage = new ParticleStage();
            stage.Files.AddScript("jet", AHEAD);
            stage.Models.Add("models/pipe.md2", new SpottedModel()
                .With("mouth", new Vector3(10f, 0f, 5f), Vector3.UnitX)
                .With("chimney0", new Vector3(0f, 4f, 20f), Vector3.UnitY));
            entity = stage.Add("prop_pipe", new Vector3(100f, 200f, 300f));
            entity.Look.Model = "models/pipe.md2!RED";
        }

        [TestCase(null)]
        [TestCase("elbow")]
        public void WithoutASpotItComesOutOfThePlaceAndUp(string spot)
        {
            entity.Look.Offset = new Vector3(0f, 0f, 50f);
            AssertComesOut(spot, new Vector3(100f, 200f, 300f), Vector3.UnitZ);
        }

        [Test]
        public void WithoutAModelThereIsNoSpot()
        {
            entity.Look.Model = null;
            AssertComesOut("mouth", new Vector3(100f, 200f, 300f), Vector3.UnitZ);
        }

        [Test]
        public void ASpotHasAPlaceAndAWayOut() =>
            AssertComesOut("mouth", new Vector3(110f, 200f, 305f), Vector3.UnitX);

        [Test]
        public void WithAnotherModelItComesOutOfTheSpotOfThatOne()
        {
            stage.Models.Add("models/hose.md2", new SpottedModel()
                .With("nozzle", Vector3.Zero, Vector3.UnitY).With("mouth", new Vector3(0f, 30f, 0f), Vector3.UnitY));
            stage.Files.AddScript(
                "mark", "generator : a", "genfollow : 1", "flow : 1000 : 0 : 10", "alpha : 9000 : 0 : 255");
            stage.Particles.Start(entity, new Plume("mark", "mouth", 9));
            stage.Pass(0.105f);
            ParticleStage.AssertNear(ParticleStage.MiddleOf(stage.Only), new Vector3(110f, 200f, 305f), 0.1f);
            entity.Look.Model = "models/hose.md2";
            stage.Frame(0.01f);
            ParticleStage.AssertNear(ParticleStage.MiddleOf(stage.Only), new Vector3(100f, 230f, 300f), 0.1f);
        }

        [Test]
        public void OnlyEightLettersOfASpotCount() =>
            AssertComesOut("chimney01", new Vector3(100f, 204f, 320f), Vector3.UnitY);

        [Test]
        public void ItGoesByHowTheModelStandsAndWhatItShows()
        {
            entity.PutAt(new Vector3(100f, 200f, 300f), new Vector3(0f, 90f, 0f));
            entity.Look.Scale = new Vector3(3f, 1f, 1f);
            entity.Look.Offset = new Vector3(0f, 0f, 50f);
            entity.Look.Moment = new Moment(2, 4, 0.5f);
            AssertComesOut("mouth", new Vector3(100f, 230f, 358f), Vector3.UnitY);
            entity.Look.ScalesWhole = true;
            stage.Particles.Stop(entity);
            stage.Pass(1f);
            AssertComesOut("mouth", new Vector3(100f, 260f, 366f), Vector3.UnitY);
        }

        [Test]
        public void ItIsWhereTheEntityIsDrawnBetweenTwoTicks()
        {
            stage.Files.AddScript("mark", "generator : a", "genfollow : 1", "flow : 1000 : 0 : 1000",
                "alpha : 100 : 0 : 255");
            stage.Particles.Start(entity, new Plume("mark", null, 9));
            stage.Pass(0.105f);
            entity.MoveTo(new Vector3(140f, 200f, 300f), Vector3.Zero);
            stage.Frame(0.02f);
            ParticleStage.AssertNear(
                ParticleStage.MiddleOf(stage.Seen[0]), new Vector3(100f + 40f * stage.Clock.Share, 200f, 300f));
            Assert.That(stage.Clock.Share, Is.EqualTo(0.25f).Within(0.01f));
        }

        [Test]
        public void ItGoesWithOneWhomADialogMoves()
        {
            stage.Files.AddScript("mark", "generator : a", "genfollow : 1", "flow : 1000 : 0 : 1000",
                "alpha : 100 : 0 : 255");
            stage.Particles.Start(entity, new Plume("mark", null, 9));
            stage.Pass(0.105f);
            entity.GlideTo(new Vector3(140f, 200f, 300f), Vector3.Zero);
            stage.Frame(0.02f);
            ParticleStage.AssertNear(ParticleStage.MiddleOf(stage.Seen[0]), new Vector3(100f, 200f, 300f));
        }

        [Test]
        public void ItIsSortedByWhereTheModelIsDrawn()
        {
            entity.Look.Offset = new Vector3(0f, 0f, 50f);
            stage.Particles.Start(entity, new Plume("jet", "mouth", 9));
            stage.Pass(0.105f);
            entity.MoveTo(new Vector3(140f, 200f, 300f), Vector3.Zero);
            stage.Frame(0.02f);
            foreach (Patch patch in stage.Seen)
            {
                Assert.That(patch.At, Is.Not.Null);
                ParticleStage.AssertNear(patch.At.Value, new Vector3(100f + 40f * stage.Clock.Share, 200f, 350f));
            }
        }

        [Test]
        public void ItTurnsTheShorterWayRound()
        {
            stage.Files.AddScript("mark", "generator : a", "genfollow : 1", "flow : 1000 : 0 : 1000",
                "alpha : 100 : 0 : 255");
            entity.PutAt(new Vector3(0f, 0f, 0f), new Vector3(0f, 350f, 0f));
            stage.Particles.Start(entity, new Plume("mark", "mouth", 9));
            stage.Pass(0.105f);
            entity.MoveTo(Vector3.Zero, new Vector3(0f, 10f, 0f));
            stage.Frame(0.045f);
            ParticleStage.AssertNear(ParticleStage.MiddleOf(stage.Seen[0]), new Vector3(10f, 0f, 5f), 0.1f);
        }

        [Test]
        public void NewOnesBeginOnTheWayFromTheLastFrame()
        {
            stage.Files.AddScript("trail", "generator : a", "flow : 1000 : 0 : 100", "alpha : 1000 : 0 : 255");
            entity.Look.Model = null;
            stage.Particles.Start(entity, new Plume("trail", null, 1));
            stage.Frame(0.095f);
            Assert.That(stage.Seen.Count, Is.EqualTo(9));
            Assert.That(stage.Seen.Max(one => ParticleStage.MiddleOf(one).X), Is.EqualTo(100f).Within(0.01f));
            entity.PutAt(new Vector3(200f, 200f, 300f), Vector3.Zero);
            stage.Frame(0.1f);
            Assert.That(stage.Seen.Count, Is.EqualTo(19));
            float[] places = stage.Seen.Select(one => ParticleStage.MiddleOf(one).X).OrderBy(x => x).ToArray();
            for (int index = 0; index < 10; index++)
            {
                Assert.That(places[9 + index], Is.InRange(94f + 10f * index, 106f + 10f * index));
            }

            stage.Frame(0.01f);
            Assert.That(
                stage.Seen.Min(one => ParticleStage.MiddleOf(one).X), Is.EqualTo(100f).Within(0.01f), "they stay");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WhatFollowsGoesAlongButDoesNotTurn(bool isFollowing)
        {
            stage.Files.AddScript("sparks", AHEAD.Append($"genfollow : {(isFollowing ? 1 : 0)}").ToArray());
            stage.Particles.Start(entity, new Plume("sparks", "mouth", 1));
            stage.Pass(0.15f);
            Vector3 before = ParticleStage.MiddleOf(stage.Only);
            ParticleStage.AssertNear(before, new Vector3(115f, 200f, 305f), IN_TIME);
            entity.PutAt(new Vector3(100f, 300f, 300f), new Vector3(0f, 90f, 0f));
            stage.Frame(0.01f);
            ParticleStage.AssertNear(ParticleStage.MiddleOf(stage.Only), isFollowing
                ? new Vector3(106f, 310f, 305f) : new Vector3(116f, 200f, 305f), IN_TIME);
        }

        // Of a particle that is 0.05 seconds old.
        private void AssertComesOut(string spot, Vector3 place, Vector3 direction)
        {
            stage.Particles.Start(entity, new Plume("jet", spot, 1));
            stage.Pass(0.15f);
            ParticleStage.AssertNear(ParticleStage.MiddleOf(stage.Only), place + direction * 5f, IN_TIME);
        }
    }
}

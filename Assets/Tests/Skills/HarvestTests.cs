using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>Section 6: nests and flowers.</summary>
    public class HarvestTests
    {
        private SkillStage stage;
        private Entity nest;

        [SetUp]
        public void SetUp()
        {
            stage = new SkillStage();
            nest = stage.Add(
                Nature.Thing, Vector3.Zero, null, "target", "red Mite", "count", "3.0000", "random", "1.5", "wait",
                "100.0000");
            stage.Variables.PointedAt = nest.Number;
            stage.Variables.Set("@getbug_result", 9);
            stage.Variables.Set("@getflower_result", 9);
        }

        [TestCase(true, 0)]
        [TestCase(false, 2)]
        public void ANestGivesABugAndRests(bool isCaught, int answer)
        {
            stage.Bugs.AreCaught = isCaught;

            stage.Say("getbug");

            Assert.That(stage.Said, Is.EqualTo(new[] { "catch Red Mite with 3, spread 1.5" }));
            Assert.That(stage.Variables.Number("@getbug_result"), Is.EqualTo(answer));
            Assert.That(stage.Variables.Text("@getbug_type$"), Is.EqualTo("red Mite"));
            Assert.That(nest.RestsUntil, Is.EqualTo(1100));
            Assert.That((nest.Look.Blend, nest.Look.Alpha), Is.EqualTo((Blend.Adds, 0.33f)));
        }

        [Test]
        public void WhileItRestsNobodyGetsAnything()
        {
            stage.Say("getbug");
            stage.Said.Clear();
            stage.Variables.Set("@getbug_type$", "");
            stage.Tick(999);

            stage.Say("getbug");

            Assert.That((stage.Said.Count, nest.RestsUntil, nest.Look.Alpha), Is.EqualTo((0, 1100L, 0.33f)));
            Assert.That(stage.Variables.Number("@getbug_result"), Is.EqualTo(1));
            Assert.That(stage.Variables.Text("@getbug_type$"), Is.Empty);
        }

        [Test]
        public void AfterThatItIsAsBefore()
        {
            stage.Say("getbug");
            stage.Tick(1000);
            Assert.That((nest.RestsUntil, nest.Look.Blend, nest.Look.Alpha), Is.EqualTo((0L, Blend.Covers, 1f)));

            stage.Said.Clear();
            stage.Say("getbug");
            Assert.That(stage.Said, Has.Count.EqualTo(1));
        }

        [Test]
        public void AFlowerGivesAPetalAndRestsLikeANest()
        {
            stage.Variables.PointedAt = stage.Add(Nature.Pickup, Vector3.Zero, null, "wait", "20").Number;
            stage.Say("getflower");
            Assert.That((stage.Said.Count, stage.Variables.Number("@getflower_result")), Is.EqualTo((1, 0.0)));
            Assert.That(stage.Said[0], Is.EqualTo("petal"));

            stage.Tick(199);
            stage.Say("getflower");
            Assert.That((stage.Said.Count, stage.Variables.Number("@getflower_result")), Is.EqualTo((1, 1.0)));

            stage.Tick();
            stage.Say("getflower");
            Assert.That((stage.Said.Count, stage.Variables.Number("@getflower_result")), Is.EqualTo((2, 0.0)));
            Assert.That(stage.Variables.Number("@getbug_result"), Is.EqualTo(9));
        }

        [Test]
        public void WhereNothingWasPointedAtNothingHappens()
        {
            stage.Variables.PointedAt = 0;

            stage.Say("getbug");
            stage.Say("getflower");

            Assert.That(stage.Said, Is.Empty);
            Assert.That(stage.Level.Find(0).RestsUntil, Is.EqualTo(0));
            Assert.That(stage.Variables.Number("@getbug_result"), Is.EqualTo(9));
            Assert.That(stage.Variables.Number("@getflower_result"), Is.EqualTo(9));
        }

        [Test]
        public void OneOfASaveGoesOnResting()
        {
            nest.RestsUntil = stage.Level.Ticks + 3;
            nest.Look.Blend = Blend.Adds;
            nest.Look.Alpha = 0.33f;
            // As if the level had just been made.
            stage.Enter();

            stage.Tick(2);
            stage.Say("getbug");
            Assert.That(stage.Variables.Number("@getbug_result"), Is.EqualTo(1));

            stage.Tick();
            Assert.That((nest.RestsUntil, nest.Look.Blend, nest.Look.Alpha), Is.EqualTo((0L, Blend.Covers, 1f)));
        }

        [TestCase(true, 0)]
        [TestCase(false, 2)]
        public void ALineCanGiveABugToo(bool isCaught, int answer)
        {
            stage.Bugs.AreCaught = isCaught;

            stage.Say("getbug \"blue mite\" 7");

            Assert.That(stage.Said, Is.EqualTo(new[] { "catch Blue Mite with 7, spread 0" }));
            Assert.That(stage.Variables.Number("@getbug_result"), Is.EqualTo(answer));
            Assert.That(stage.Variables.Text("@getbug_type$"), Is.EqualTo("blue mite"));
            Assert.That(nest.RestsUntil, Is.EqualTo(0));
        }

        [TestCase("getbug \"Green Mite\" 7", 0)]
        [TestCase("getbug", 1100)]
        public void AKindThatNobodyKnowsIsLogged(string line, long restsUntil)
        {
            nest.SetWord("target", "Green Mite");

            stage.Say(line);
            if (restsUntil == 0)
            {
                stage.Say(line);
            }

            Assert.That((stage.Said.Count, stage.Logged.Count, nest.RestsUntil), Is.EqualTo((0, 1, restsUntil)));
            Assert.That(stage.Variables.Number("@getbug_result"), Is.EqualTo(9));
        }
    }
}

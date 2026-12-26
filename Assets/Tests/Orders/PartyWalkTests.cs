using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>What goes for all who walk behind somebody.</summary>
    public sealed class PartyWalkTests
    {
        private PartyStage stage;
        private Entity boots, rho, pal;

        [SetUp]
        public void Begin()
        {
            stage = new PartyStage("Boots", "Rho", "PAL").Enter();
            boots = stage.Who("boots");
            rho = stage.Who("rho");
            pal = stage.Who("pal");
        }

        [TestCase(0f, "boots 96", "boots 192")]
        [TestCase(95f, "boots 96", "boots 192")]
        [TestCase(96f, "boots 144", "boots 288")]
        [TestCase(120f, "boots 180", "boots 360")]
        public void HowFarBehindIsASetting(float setting, string first, string second)
        {
            stage.Settings.Farthest = setting;
            Assert.That(stage.Following("rho"), Is.EqualTo("boots 96"));

            stage.LineUp();

            Assert.That(stage.Following("rho"), Is.EqualTo(first));
            Assert.That(stage.Following("pal"), Is.EqualTo(second));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void WhoeverBeginsToFollowDropsAllElse(bool hasErrand)
        {
            rho.PutAt(Vector3.Zero, Vector3.Zero);
            rho.Walk.Errand = hasErrand ? new Errand() : null;
            rho.Walk.StandsUntil = hasErrand ? 0 : 1000;
            rho.Walk.IsKept = true;

            stage.Say("remove_npc_from_party pal");
            stage.Tick();

            Assert.That(rho.Walk.Errand, Is.Null);
            Assert.That(rho.Walk.StandsUntil, Is.Zero);
            Assert.That(rho.Walk.IsKept, Is.False);
            Assert.That(rho.Place, Is.EqualTo(PartyStage.HOME - new Vector3(96f, 0f, 0f)));
        }

        [Test]
        public void TheOthersAreSeenAsTheirLeaderIs()
        {
            boots.Look.IsHidden = true;
            boots.Look.Blend = Blend.Adds;
            boots.Look.Alpha = 0.25f;
            stage.Frame();
            foreach (Entity one in new[] { rho, pal })
            {
                Assert.That(one.Look.IsHidden, Is.True);
                Assert.That(one.Look.Blend, Is.EqualTo(Blend.Adds));
                Assert.That(one.Look.Alpha, Is.EqualTo(0.25f));
            }

            boots.Look.IsHidden = false;
            stage.Frame();
            Assert.That(rho.Look.IsHidden, Is.False);
        }

        [Test]
        public void SoIsEverybodyWhoWalksBehindSomebody()
        {
            Entity guard = stage.Add("npc", Vector3.Zero), dog = stage.Add("dog", Vector3.Zero);
            stage.Walks.Follow(guard, dog, 50f);
            dog.Look.IsHidden = true;

            stage.Frame();

            Assert.That(guard.Look.IsHidden, Is.True);
            Assert.That(rho.Look.IsHidden, Is.False);
        }

        [TestCase("errand")]
        [TestCase("wait")]
        [TestCase("kept")]
        [TestCase("scene")]
        public void NotWhileHeDoesSomethingElse(string what)
        {
            rho.Walk.Errand = what == "errand" ? new Errand() : null;
            rho.Walk.StandsUntil = what == "wait" ? 1000 : 0;
            rho.Walk.IsKept = what == "kept";
            if (what == "scene")
            {
                rho.Take(Driver.Scene);
            }

            boots.Look.IsHidden = true;
            stage.Frame();

            Assert.That(rho.Look.IsHidden, Is.False);
            Assert.That(pal.Look.IsHidden, Is.True);
        }

        [Test]
        public void AnEntryOfTheSameFrameIsSeenOnThemAtOnce()
        {
            Entity guard = stage.Add("npc", Vector3.Zero, "targetname", "guard");
            stage.Numbers["guard"] = guard.Number;
            stage.Numbers["boots"] = boots.Number;
            stage.Requests.Entries["1:1"] = () => stage.Say("ShowEntity boots 0");
            stage.Say("AI_SetCompletionCallback guard \"1:1\"");
            guard.Walk = new WalkState { Finished = 1 };

            stage.Frame();

            Assert.That(boots.Look.IsHidden, Is.True);
            Assert.That(rho.Look.IsHidden, Is.True);
        }

        [Test]
        public void AfterABattleTheyStandBehindTheLeaderOnANewWay()
        {
            int before = stage.Walks.WayBehind(boots);
            boots.PutAt(Vector3.Zero, new Vector3(0f, 180f, 0f));
            rho.Walk.Errand = new Errand();
            pal.Walk.IsKept = true;

            stage.LineUp();
            stage.Tick();

            Assert.That(stage.Walks.WayBehind(boots), Is.Not.EqualTo(before));
            Assert.That(rho.Place.X, Is.EqualTo(96f).Within(0.01f));
            Assert.That(pal.Place.X, Is.EqualTo(192f).Within(0.01f));
        }
    }
}

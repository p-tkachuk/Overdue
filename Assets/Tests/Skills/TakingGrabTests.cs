using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Section 3: the way to the thing, and the grab.</summary>
    public class TakingGrabTests
    {
        private static readonly Vector3 PLACE = new Vector3(10f, 60f, 90f);

        private SkillStage stage;

        [SetUp]
        public void SetUp() => stage = new SkillStage();

        [Test]
        public void HeGoesToTheNearestCornerOfTheThing()
        {
            Entity thing = stage.AddThing("Old Ring", PLACE, "targetname", "ring");
            // Nearer over the ground, but far above.
            Corner(new Vector3(20f, 20f, 400f), "ring", 10f);
            Entity nearest = Corner(new Vector3(90f, 20f, 100f), "RING", 45f);
            Corner(new Vector3(120f, 20f, 100f), "ring", 20f);
            Corner(new Vector3(30f, 20f, 100f), "rings", 30f);

            stage.PickUp(thing);

            Errand sent = stage.Walks.Sent;
            Assert.That((sent.Place, sent.Reach, sent.IsExact), Is.EqualTo((nearest.Place, 10f, true)));
            Assert.That((sent.Yaw, sent.After), Is.EqualTo(((float?)45f, (Entity)null)));
        }

        [Test]
        public void WithoutACornerHeGoesNearTheThing()
        {
            Entity thing = stage.AddThing("Old Ring", PLACE);
            thing.PutAt(PLACE, new Vector3(0f, 90f, 0f));
            // Something without the word is no corner of a thing without a name.
            stage.Add(Nature.Thing, SkillStage.HOME, null, "target", "");

            stage.PickUp(thing);

            Errand sent = stage.Walks.Sent;
            Assert.That((sent.Place, sent.Reach, sent.IsExact), Is.EqualTo((PLACE, 32f, false)));
            Assert.That((sent.Yaw + 360f) % 360f, Is.EqualTo(270f).Within(0.01f));
        }

        [Test]
        public void HeGrabsInTheTickInWhichHeIsThere()
        {
            stage.PickUp(stage.AddThing("Old Ring", PLACE));
            stage.Tick(50);
            Assert.That(stage.Hero.Animation.Asked, Is.Empty);

            stage.Walks.Arrive();
            stage.Tick();

            Act act = stage.Hero.Animation.Asked.Single();
            Assert.That((act.Kind, act.IsAtOnce), Is.EqualTo((ActKind.Once, true)));
            Assert.That(Vector3.Distance(stage.Hero.Angles, new Vector3(0f, 90f, 0f)), Is.LessThan(1f));
            Assert.That(stage.Hero.Place, Is.EqualTo(SkillStage.HOME));
        }

        [Test]
        public void AnotherErrandEndsHisOwnToo()
        {
            stage.PickUp(stage.AddThing("Old Ring", PLACE));
            stage.Hero.Walk.Errand = new Errand();
            stage.Tick();

            Assert.That(stage.Hero.Animation.Asked, Has.Count.EqualTo(1));
        }

        // His box is 80 high, and his place 20 above its bottom.
        [TestCase(-50f, "grab_l")]
        [TestCase(19.5f, "grab_l")]
        [TestCase(20.5f, "grab_m")]
        [TestCase(59.5f, "grab_m")]
        [TestCase(60.5f, "grab_h")]
        public void HowHighItLiesSaysHowHeGrabs(float height, string sequence)
        {
            stage.Grab(stage.AddThing("Old Ring", SkillStage.HOME + new Vector3(20f, 0f, height)), 0);

            Assert.That(stage.Hero.Animation.Asked[0].Sequence, Is.EqualTo(sequence));
        }

        [Test]
        public void WhereHeStandsExactlyBelowItHisYawIsZero()
        {
            stage.Grab(stage.AddThing("Old Ring", SkillStage.HOME + new Vector3(0f, 0f, 30f)), 0);

            Assert.That(stage.Hero.Angles, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void HisLastStepIsStillDrawnAsHeTurns()
        {
            Vector3 end = SkillStage.HOME + new Vector3(0f, 4f, 0f);
            stage.PickUp(stage.AddThing("Old Ring", PLACE));
            // The walks bring him there in the tick in which he grabs.
            stage.Tick(() =>
            {
                stage.Hero.MoveTo(end, stage.Hero.Angles);
                stage.Walks.Arrive();
            });

            Assert.That(stage.Hero.Animation.Asked, Has.Count.EqualTo(1));
            Assert.That((stage.Hero.PlaceBefore, stage.Hero.Place), Is.EqualTo((SkillStage.HOME, end)));
        }

        [Test]
        public void TheThingGoesSevenTicksLater()
        {
            Entity thing = stage.AddThing("Old Ring", PLACE);
            stage.Grab(thing, 6);
            Assert.That(stage.Level.Find(thing.Number), Is.SameAs(thing));
            Assert.That(stage.Hero.Walk.PassesOthers, Is.True);

            stage.Tick();
            Assert.That(stage.Level.Find(thing.Number), Is.Null);
            Assert.That(stage.Hero.Walk.PassesOthers, Is.False);
            Assert.That(stage.Hero.Walk.IsKept, Is.True);
        }

        [Test]
        public void AChestOpensAndStays()
        {
            Entity chest = stage.AddChest(PLACE);
            stage.Grab(chest, 6);
            Assert.That((chest.IsEmpty, chest.Animation.Asked.Count), Is.EqualTo((false, 0)));

            stage.Tick();
            Act act = chest.Animation.Asked.Single();
            Assert.That((act.Sequence, act.Kind, chest.IsEmpty), Is.EqualTo(("amb_b", ActKind.Hold, true)));

            stage.Tick(20);
            Assert.That(stage.Level.Find(chest.Number), Is.SameAs(chest));
        }

        [TestCase("0", 0f)]
        [TestCase("1", 1f)]
        public void TwentyTicksLaterItIsOver(string pointerBefore, float pointerAfter)
        {
            stage.Settings.Set("forcecursormode", pointerBefore);
            stage.Grab(stage.AddThing("Old Ring", PLACE), 19);
            Assert.That(stage.Holds.Of(Things.Leader), Is.EqualTo(Holder.Talk));
            Assert.That(stage.Settings.Number("forcecursormode"), Is.EqualTo(1f));

            stage.Tick();
            AssertIsOver(pointerAfter);
        }

        [Test]
        public void WhenOneOfTheTwoIsGoneItIsOver()
        {
            Entity thing = stage.AddThing("Old Ring", PLACE);
            stage.PickUp(thing);
            stage.Level.Remove(thing);
            stage.Tick();
            AssertIsOver(0f);

            Entity hero = stage.Hero;
            stage.Grab(stage.AddThing("Old Ring", PLACE), 3);
            stage.Level.Remove(hero);
            stage.Tick();
            Assert.That((stage.Holds.Of(Things.Leader), hero.Walk.IsKept), Is.EqualTo((Holder.Walking, false)));
        }

        private void AssertIsOver(float pointer)
        {
            Assert.That((stage.Hero.Walk.IsKept, stage.Hero.Walk.PassesOthers), Is.EqualTo((false, false)));
            Assert.That(stage.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
            Assert.That(stage.Hero.Animation.IsAsked, Is.False);
            Assert.That(stage.Settings.Number("forcecursormode"), Is.EqualTo(pointer));
            Assert.That(stage.Variables.Number("anox_interface_active"), Is.EqualTo(0));
        }

        private Entity Corner(Vector3 place, string target, float yaw)
        {
            Entity corner = stage.Add(null, place, null, "target", target);
            corner.PutAt(place, new Vector3(0f, yaw, 0f));
            return corner;
        }
    }
}

using System.Numerics;
using NUnit.Framework;
using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>Sections 7 to 9: the key for the skill, the other commands, and the end of a level.</summary>
    public class SkillLineTests
    {
        private SkillStage stage;

        [SetUp]
        public void SetUp() => stage = new SkillStage();

        [Test]
        public void WhetherHeChoosesForHisSkillGoesByAVariable()
        {
            stage.Frames(0.05f);
            Assert.That(stage.Ahead.IsForSkill, Is.False);

            stage.Variables.Set("anox_worldskill_active", 1);
            stage.StillFrame(1f);
            Assert.That(stage.Ahead.IsForSkill, Is.True);

            stage.Variables.Set("anox_worldskill_active", 0);
            stage.Frames(0.05f);
            Assert.That(stage.Ahead.IsForSkill, Is.False);
        }

        [TestCase(WindowTraits.None, 0)]
        [TestCase(WindowTraits.Backdrop, 0)]
        [TestCase(WindowTraits.NoBox | WindowTraits.Whole, 0)]
        [TestCase(WindowTraits.Aside | WindowTraits.NoBox, 1)]
        [TestCase(WindowTraits.Subtitle, 1)]
        public void AWindowThatTakesHimEndsHisWalk(WindowTraits traits, int answer)
        {
            stage.Variables.Open.Add(new WindowPage { Traits = WindowTraits.Aside });
            stage.Variables.Open.Add(new WindowPage { Traits = traits });

            Assert.That(State(), Is.EqualTo(answer));
        }

        [TestCase(Holder.Talk, Things.Leader, 1)]
        [TestCase(Holder.Battle, Things.Leader, 0)]
        [TestCase(Holder.Scene, Things.Leader, 0)]
        [TestCase(Holder.Scene, Things.View, 1)]
        [TestCase(Holder.Menu, Things.Keys, 0)]
        [TestCase(Holder.Tool, Things.Keys, 0)]
        [TestCase(Holder.Talk, Things.Keys, 1)]
        [TestCase(Holder.Photographing, Things.Keys, 0)]
        public void SoDoesWhoeverHasHimButADialog(Holder holder, Things thing, int answer)
        {
            stage.Holds.Take(holder, thing);

            Assert.That(State(), Is.EqualTo(answer));
        }

        [TestCase(false, false, false, 0)]
        [TestCase(true, false, false, 1)]
        [TestCase(false, true, false, 1)]
        [TestCase(false, false, true, 1)]
        [TestCase(true, true, true, 1)]
        public void AButtonIsDownOrWasInThisFrame(bool isHeld, bool wasPressed, bool wasReleased, int answer)
        {
            stage.Variables.Set("state", 9);
            stage.Variables.Set("moveleft", 5);
            stage.Keys.Buttons["moveleft"] = new ButtonState(isHeld, wasPressed, wasReleased);
            stage.Keys.Buttons["forward"] = new ButtonState(true, false, false);

            stage.Say("GetButtonState moveleft state time");

            Assert.That(stage.Variables.Number("state"), Is.EqualTo(answer));
        }

        [Test]
        public void TheLeaderHangsAtTheGun()
        {
            Entity hero = stage.Hero;
            stage.Tell("reset specialoff");
            Assert.That(hero.Driver, Is.EqualTo(Driver.Nobody));

            stage.Tell("reset SpecialOn");
            hero.Take(Driver.Keys);
            Assert.That(hero.Driver, Is.EqualTo(Driver.Still));

            stage.Tell("reset something");
            stage.Tell("reset");
            Assert.That(hero.Driver, Is.EqualTo(Driver.Still));

            stage.Tell("reset specialoff");
            Assert.That(hero.Driver, Is.EqualTo(Driver.Keys));
        }

        [Test]
        public void ThePointerIsPutFromTheMiddleOfTheScreen()
        {
            stage.Tell("setmousepos -20 30");

            Assert.That(stage.Said, Is.EqualTo(new[] { "pointer to 300 270" }));
        }

        [TestCase("pickup_getitem hero")]
        [TestCase("getbug \"Red Mite\"")]
        [TestCase("checkgamestate")]
        [TestCase("getbuttonstate forward")]
        public void ALineThatIsTooShortDoesNothing(string line)
        {
            // A nest that he has clicked on is for the line without words alone.
            Entity nest = stage.Add(
                Nature.Thing, Vector3.Zero, null, "target", "Red Mite", "count", "3", "random", "1", "wait", "9");
            stage.Variables.PointedAt = nest.Number;

            stage.Say(line);
            stage.Tell("setmousepos 3");

            Assert.That(stage.Said, Is.Empty);
        }

        [Test]
        public void WithoutALevelTheLinesDoNothing()
        {
            stage = new SkillStage(isEntered: false);
            SayAll(stage);

            stage.Leave();
            stage.Enter();
            stage.Leave();
            SayAll(stage);
        }

        [Test]
        public void ALevelThatIsLeftLetsHimGo()
        {
            stage.PickUp(stage.AddThing("Old Ring", Vector3.Zero, "sequence", "9:1"));
            Entity hero = stage.Hero;

            stage.Leave();

            Assert.That((stage.Holds.Of(Things.Leader), hero.Walk.IsKept), Is.EqualTo((Holder.Walking, false)));
            Assert.That(stage.Settings.Number("forcecursormode"), Is.EqualTo(0f));
            Assert.That(stage.Variables.Number("anox_interface_active"), Is.EqualTo(0));

            stage.Said.Clear();
            stage.GoOn();
            stage.PickUp(stage.AddThing("Old Ring", Vector3.Zero));
            Assert.That(stage.Said, Is.EqualTo(new[] { "give 1 Old Ring", "send" }));
        }

        private static void SayAll(SkillStage stage)
        {
            stage.AddThing("Old Ring", Vector3.Zero, "sequence", "9:1");
            stage.Variables.Set("v", 9);
            foreach (string line in new[]
            {
                "pickup_getitem hero 9:1", "getbug \"Red Mite\" 3", "getbug", "getflower", "checkgamestate v",
                "getbuttonstate forward v",
            })
            {
                stage.Say(line);
            }

            stage.Tell("reset specialon");
            Assert.That((stage.Said.Count, stage.Variables.Number("v")), Is.EqualTo((0, 9.0)));
            Assert.That(stage.Hero.Driver, Is.EqualTo(Driver.Nobody));
        }

        private double State()
        {
            stage.Variables.Set("v", 9);
            stage.Say("CheckGameState v");
            return stage.Variables.Number("v");
        }
    }
}

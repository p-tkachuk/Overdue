using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Section 2: what can be taken, and what happens at once.</summary>
    public class TakingBeginTests
    {
        private static readonly Vector3 PLACE = new Vector3(50f, 20f, 90f);

        private SkillStage stage;

        [SetUp]
        public void SetUp() => stage = new SkillStage();

        [Test]
        public void AThingIsThePartysAtOnceAndGoneForGood()
        {
            stage.PickUp(stage.AddThing("OLD ring", PLACE));

            Assert.That(stage.Said, Is.EqualTo(new[] { "give 1 Old Ring", "send" }));
            GoneThings gone = stage.Story.Gone.All.Single();
            Assert.That((gone.Map, gone.Key, gone.Place), Is.EqualTo((Gone.NumberOf("harbour"), (string)null, PLACE)));
        }

        [Test]
        public void AChestIsTooAndIsGoneInTheSameWay()
        {
            stage.Drops.Next.Enqueue(new Drop(0, new[] { new DroppedThings("Old Ring", 2) }));

            stage.PickUp(stage.AddChest(PLACE));

            Assert.That(stage.Said, Is.EqualTo(new[] { "give 2 Old Ring", "send" }));
            Assert.That(stage.Story.Gone.All.Single().Place, Is.EqualTo(PLACE));
        }

        [TestCase(Nature.Thing, "Old Ring", false)]
        [TestCase(Nature.Nest, "Old Ring", false)]
        [TestCase(null, "Old Ring", false)]
        [TestCase(Nature.Chest, "Iron Box", true)]
        [TestCase(Nature.Pickup, null, false)]
        [TestCase(Nature.Chest, null, false)]
        public void NothingElseCanBeTaken(Nature? nature, string message, bool isEmpty)
        {
            Entity thing = stage.Add(nature, PLACE, message);
            thing.IsEmpty = isEmpty;

            stage.PickUp(thing);

            Assert.That((stage.Said.Count, stage.Dialogs.Others.Count), Is.EqualTo((0, 0)));
            Assert.That(stage.Story.Gone.All, Is.Empty);
            Assert.That(stage.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
        }

        [Test]
        public void WithoutALeaderNothingHappens()
        {
            Entity thing = stage.AddThing("Old Ring", PLACE);
            stage.Level.Leader = null;

            stage.PickUp(thing);

            Assert.That((stage.Said.Count, stage.Story.Gone.All.Count), Is.EqualTo((0, 0)));
        }

        [Test]
        public void ASecondOneHasToWaitForTheEndOfTheFirst()
        {
            Entity second = stage.AddThing("Old Ring", PLACE);
            stage.Grab(stage.AddThing("Old Ring", PLACE), 19);
            stage.Said.Clear();

            stage.PickUp(second);
            Assert.That(stage.Said, Is.Empty);

            stage.Tick();
            stage.PickUp(second);
            Assert.That(stage.Said, Is.EqualTo(new[] { "give 1 Old Ring", "send" }));
        }

        [Test]
        public void ADialogSaysWhoTakesWhat()
        {
            stage.AddThing("Old Ring", PLACE, "sequence", "9:6");
            stage.AddThing("Red Mite", PLACE, "sequence", "9:61", "count", "3");
            stage.AddThing("Old Ring", PLACE, "sequence", "9:61");
            Entity other = stage.Add(Nature.Character, PLACE, null);
            stage.Variables.Set("other", other.Number);

            stage.Say("PICKUP_GetItem other 9:61");

            Assert.That(stage.Said, Is.EqualTo(new[] { "catch Red Mite with 3, spread 0", "send" }));
            Assert.That(stage.Walks.Who, Is.SameAs(other));
            Assert.That((other.Walk.IsKept, stage.Holds.Of(Things.Leader)), Is.EqualTo((true, Holder.Walking)));
        }

        [Test]
        public void TheNameOfTheThingCanStandInAVariable()
        {
            stage.AddThing("Old Ring", PLACE, "sequence", "9:61");
            stage.Variables.Set("wanted$", "9:61");

            stage.Say("pickup_getitem hero wanted$");

            Assert.That((stage.Said.Count, stage.Logged.Count), Is.EqualTo((2, 0)));
        }

        [Test]
        public void WhenSomebodyElseTakesItTheLeaderStaysAsHeWas()
        {
            Entity other = stage.Add(Nature.Character, PLACE, null);
            stage.Variables.Set("other", other.Number);
            stage.AddThing("Old Ring", PLACE, "sequence", "9:61");
            stage.Holds.Take(Holder.Talk, Things.Leader);

            stage.Say("pickup_getitem other 9:61");
            stage.Tick();
            stage.Walks.Arrive();
            stage.Tick(21);

            Assert.That((other.Walk.IsKept, stage.Holds.Of(Things.Leader)), Is.EqualTo((false, Holder.Talk)));
        }

        [TestCase("pickup_getitem hero 9:61")]
        [TestCase("pickup_getitem 77 9:1")]
        public void WhatIsNotThereIsLoggedOnce(string line)
        {
            stage.AddThing("Old Ring", PLACE, "sequence", "9:1");

            stage.Say(line);
            stage.Say(line);

            Assert.That((stage.Said.Count, stage.Logged.Count), Is.EqualTo((0, 1)));
        }

        [Test]
        public void TheViewGoesToTheThing()
        {
            // The view is not for the corner where he stands.
            stage.Add(null, PLACE, null, "target", "ring");

            stage.PickUp(stage.AddThing("Old Ring", new Vector3(-50.5f, 20f, 90f), "targetname", "ring"));

            Assert.That(stage.Dialogs.Others, Is.EqualTo(new[]
            {
                "cam_to -50.5 20 90", "cam_from playerchar0", "cam_set cam_lift 0", "cam_set cam_fardist 72",
                "cam_set cam_lagfactor 100", "cam_set cam_movespeed 100", "cam_set cam_pitch -30",
            }));
        }

        [Test]
        public void TheTakerIsHeldAndThePointerAndTheMenusAreAway()
        {
            stage.PickUp(stage.AddThing("Old Ring", PLACE));

            Assert.That((stage.Hero.Walk.IsKept, stage.Hero.Walk.PassesOthers), Is.EqualTo((true, true)));
            Assert.That(stage.Holds.Of(Things.Leader), Is.EqualTo(Holder.Talk));
            Assert.That(stage.Holds.Of(Things.Keys), Is.EqualTo(Holder.Walking));
            Assert.That(stage.Settings.Number("forcecursormode"), Is.EqualTo(1f));
            Assert.That(stage.Variables.Number("anox_interface_active"), Is.EqualTo(1));
        }
    }
}

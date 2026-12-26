using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Who is held, let go of, made and taken away.</summary>
    public sealed class OrderHoldTests
    {
        private OrderStage stage;

        [SetUp]
        public void Begin() => stage = new OrderStage();

        [Test]
        public void WhoeverIsGrabbedIsKeptUntilHeIsReleased()
        {
            Entity guard = stage.Add("guard", Vector3.Zero);

            stage.Say("AI_GrabEntity guard handle");
            Assert.That(stage.Numbers["handle"], Is.EqualTo(guard.Number));
            Assert.That(guard.Walk.IsKept, Is.True);
            Assert.That(stage.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));

            stage.Say("AI_ReleaseEntity handle");
            Assert.That(guard.Walk.IsKept, Is.False);
            Assert.That(stage.Said, Is.Empty);
        }

        [Test]
        public void HeKeepsWhatHeWasDoing()
        {
            Entity guard = stage.Add("guard", Vector3.Zero);
            var walk = new WalkState { Corner = guard };
            guard.Walk = walk;

            stage.Say("AI_GrabEntity guard handle");

            Assert.That(guard.Walk, Is.SameAs(walk));
        }

        [Test]
        public void TheLeaderIsTakenFromThePlayer()
        {
            stage.Say("AI_GrabEntity PlayerChar0 handle");
            Assert.That(stage.Holds.Of(Things.Leader), Is.EqualTo(Holder.Talk));
            Assert.That(stage.Hero.Walk.IsKept, Is.True);

            stage.Say("AI_ReleaseEntity handle");
            Assert.That(stage.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
            Assert.That(stage.Hero.Walk.IsKept, Is.False);
            Assert.That(stage.Said, Is.EqualTo(new[] { "1 stops" }));
        }

        [Test]
        public void WhoeverIsKeptAlreadyIsOnlyAnswered()
        {
            stage.Say("AI_GrabEntity PlayerChar0 handle");
            stage.Holds.LetGo(Holder.Talk, Things.Leader);

            stage.Say("AI_GrabEntity PlayerChar0 again");

            Assert.That(stage.Numbers["again"], Is.EqualTo(1));
            Assert.That(stage.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
        }

        [Test]
        public void ALeaderWhomNobodyGrabbedIsReleasedAllTheSame()
        {
            stage.Holds.Take(Holder.Talk, Things.Leader);

            stage.Say("AI_ReleaseEntity hero");

            Assert.That(stage.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
        }

        [Test]
        public void SomebodyIsTakenOutOfTheLevel()
        {
            Entity crate = stage.Add("crate", Vector3.Zero);

            stage.Say("AI_DestroyEntity crate").Say("AI_DestroyEntity crate").Say("AI_DestroyEntity hero");

            Assert.That(stage.Level.Find(crate.Number), Is.Null);
            Assert.That(stage.Level.Leader, Is.Not.Null);
        }

        [Test]
        public void SomebodyIsMadeAtAPlaceOnTheGroundAndKept()
        {
            Entity place = stage.Add("place", new Vector3(5f, 6f, 7f));
            place.PutAt(place.Place, new Vector3(0f, 90f, 10f));
            stage.Texts["entry$"] = "3:0100";

            stage.Say("AI_SpawnEntity handle guard guard1 entry$ PLACE");

            Entity made = stage.Level.Find((int)stage.Numbers["handle"]);
            Assert.That(made.Walk.IsKept, Is.True);
            Assert.That(stage.Makers.Asked.Words, Is.EquivalentTo(new Dictionary<string, string>
            {
                ["classname"] = "guard", ["targetname"] = "guard1", ["sequence"] = "3:0100", ["newscaling"] = "1",
            }));
            Assert.That(stage.Makers.Asked.Place, Is.EqualTo(place.Place));
            Assert.That(stage.Makers.Asked.Angles, Is.EqualTo(place.Angles));
            Assert.That(stage.Makers.Asked.Ground, Is.SameAs(stage.Level.Space));
        }

        [TestCase("AI_SpawnEntity handle guard", 2)]
        [TestCase("SpawnEntity2 handle guard name", 3)]
        [TestCase("AI_SpawnEntity handle guard name \"\"", 4)]
        public void OnlyTheWordsOfTheLineAreGiven(string line, int count)
        {
            stage.Say(line);

            Assert.That(stage.Numbers["handle"], Is.GreaterThan(1));
            Assert.That(stage.Makers.Asked.Words.Count, Is.EqualTo(count));
        }

        [Test]
        public void APlaceIsFoundByItsTargetnameAlone()
        {
            stage.Add("other", new Vector3(5f, 6f, 7f), "sequence", "place");

            stage.Say("AI_SpawnEntity handle guard name 3:0100 place");

            Assert.That(stage.Makers.Asked.Place, Is.EqualTo(Vector3.Zero));
            Assert.That(stage.Numbers["handle"], Is.GreaterThan(1));
            Assert.That(stage.Logged, Has.Count.EqualTo(1));
        }

        [Test]
        public void AClassOfWhichNobodyIsMadeAnswersNothing()
        {
            stage.Numbers["handle"] = 77;

            stage.Say("AI_SpawnEntity handle nobody").Say("AI_SpawnEntity handle");

            Assert.That(stage.Numbers["handle"], Is.EqualTo(77));
        }

        [Test]
        public void AHandleOfNobodyDoesNothing()
        {
            stage.Numbers["wrong"] = -1;
            foreach (string handle in new[] { "wrong", "0", "neverset", "500" })
            {
                foreach (string line in new[]
                {
                    "AI_ReleaseEntity {0}", "AI_DestroyEntity {0}", "AI_SetXYZ {0} 1 2 3", "AI_GetXYZ {0} x y z",
                    "entkey {0} message hello", "AI_WaitAndFace {0} 1 guard", "AI_SetCompletionCallback {0} 1:1",
                    "ANIM_PlayAnim {0} talk_a", "AI_Distance3d x hero {0}", "AI_GetClosestEntity {0} worldspawn 99 x",
                })
                {
                    stage.Say(string.Format(line, handle));
                }
            }

            Entity world = stage.Level.Find(0);
            Assert.That(world, Is.Not.Null);
            Assert.That(world.Place, Is.EqualTo(Vector3.Zero));
            Assert.That(world.Words.ContainsKey("message"), Is.False);
            Assert.That(world.Animation.IsAsked, Is.False);
            Assert.That(stage.Numbers.ContainsKey("x"), Is.False);
            Assert.That(stage.Said, Is.Empty);
        }

        [Test]
        public void WithoutALevelThereIsNobody()
        {
            stage.Leave();

            stage.Say("AI_GetEdictNumber PlayerChar0 found").Say("AI_GrabEntity PlayerChar0 handle")
                .Say("AI_SetXYZ hero 1 2 3").Say("target door").Say("light_setambientcolor 1 1 1")
                .Tell("goto 1 2 3").Say("AI_SpawnEntity made guard");

            Assert.That(stage.Numbers["found"], Is.EqualTo(-1));
            Assert.That(stage.Numbers["handle"], Is.EqualTo(-1));
            Assert.That(stage.Numbers.ContainsKey("made"), Is.False);
            Assert.That(stage.Hero.Place, Is.EqualTo(OrderStage.HOME));
            Assert.That(stage.Said, Is.Empty);
        }

        [Test]
        public void CommandsGoToTheLevelThatWasEnteredLast()
        {
            Entity before = stage.Hero;

            stage.Enter();
            stage.Say("AI_SetXYZ hero 1 2 3");

            Assert.That(before.Place, Is.EqualTo(OrderStage.HOME));
            Assert.That(stage.Hero.Place, Is.EqualTo(new Vector3(1f, 2f, 3f)));
        }

        [Test]
        public void ANameThatFindsNobodyIsLoggedOnceALevel()
        {
            stage.Say("AI_GrabEntity guard h").Say("AI_GrabEntity guard h").Say("AI_GetEdictNumber guard h")
                .Say("AI_SetXYZ h 1 2 3");
            Assert.That(stage.Logged, Has.Count.EqualTo(1));
            Assert.That(stage.Logged[0], Does.Contain("AI_GrabEntity").And.Contain("guard"));

            stage.Enter();
            stage.Say("AI_GrabEntity guard h");
            Assert.That(stage.Logged, Has.Count.EqualTo(2));
        }

        [Test]
        public void EachCommandIsLoggedForItself()
        {
            stage.Add("guard", Vector3.Zero);

            stage.Say("AI_GrabEntity nowhere found").Say("AI_Path guard nowhere").Say("AI_SpawnEntity found nobody");

            Assert.That(stage.Logged, Has.Count.EqualTo(3));
            Assert.That(stage.Logged[1], Does.Contain("AI_Path").And.Contain("nowhere"));
            Assert.That(stage.Logged[2], Does.Contain("AI_SpawnEntity").And.Contain("nobody"));
        }
    }
}

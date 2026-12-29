using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>Whom an actor gets by a command.</summary>
    public sealed class SceneWhomTests
    {
        private static readonly Vector3 HERE = new Vector3(100f, 200f, 50f);
        private static readonly Vector3 THERE = new Vector3(-300f, 40f, 0f);

        /// <summary>Actor 1 stands at <see cref="HERE"/> and gets somebody at once.</summary>
        private static SceneStage Stage(string order) => new SceneStage()
            .Write("first", new ScriptText().Stands(1, HERE).Orders(1, (0f, order)).Lasts(1f)).Enter();

        [Test]
        public void LinkentFindsTheFirstWithTheEntry()
        {
            SceneStage stage = Stage("linkent=9:1a,2");
            Entity other = stage.Add("9:1", "clerk", THERE);
            Entity first = stage.Add("9:1A", "clerk", THERE);
            Entity second = stage.Add("9:1a", "clerk", THERE);
            stage.PlayBeside("first");

            Assert.That(
                (other.Driver, first.Driver, second.Driver),
                Is.EqualTo((Driver.Nobody, Driver.Scene, Driver.Nobody)));
            SceneStage.AreNear(first.Place, HERE);
        }

        [Test]
        public void LinkentGoesByTheKindsEntryWhenThereIsNoneOfHisOwn()
        {
            SceneStage stage = Stage("linkent=5000:1,2");
            var kind = new EntityKind("character_fourth", Nature.Member, sequence: "5000:1");
            Entity member = stage.Level.Add(null, kind);
            stage.PlayBeside("first");

            Assert.That(member.Driver, Is.EqualTo(Driver.Scene));
        }

        [Test]
        public void ANameOfTheMapIsNoEntry()
        {
            SceneStage stage = Stage("linkent=gate,2");
            Entity gate = stage.Level.Add(
                new System.Collections.Generic.Dictionary<string, string> { ["targetname"] = "gate" });
            stage.PlayBeside("first");

            Assert.That(gate.Driver, Is.EqualTo(Driver.Nobody));
            Assert.That(stage.Log, Is.Not.Empty);
        }

        [TestCase("PlayerChar0", 0)]
        [TestCase("playerchar1", 1)]
        [TestCase("PlayerChar2", 2)]
        [TestCase("PlayerChar3", -1)]
        [TestCase("PlayerCharX", 0)]
        public void ThePartyIsFoundByItsPlaces(string name, int expected)
        {
            SceneStage stage = Stage($"linkent={name},2");
            Entity[] party = AddParty(stage);
            stage.PlayBeside("first");

            for (int place = 0; place < party.Length; place++)
            {
                Assert.That(party[place].Driver == Driver.Scene, Is.EqualTo(place == expected), $"{place}");
            }
        }

        [Test]
        public void PlayerCharXIsTheFirstWhomNoScriptHas()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText()
                .Stands(1, HERE).Stands(2, HERE * 2f).Stands(3, HERE * 3f).Stands(4, HERE * 4f)
                .Orders(1, (0f, "linkent=PlayerCharX,2")).Orders(2, (0f, "linkent=PlayerCharX,2"))
                .Orders(3, (0f, "linkent=PlayerCharX,2")).Orders(4, (0f, "linkent=PlayerCharX,2")).Lasts(1f)).Enter();
            Entity[] party = AddParty(stage);
            stage.PlayBeside("first");

            SceneStage.AreNear(party[0].Place, HERE);
            SceneStage.AreNear(party[1].Place, HERE * 2f);
            SceneStage.AreNear(party[2].Place, HERE * 3f);
        }

        [Test]
        public void ACompanionWhoIsNotThereIsNotFound()
        {
            SceneStage stage = Stage("linkent=PlayerChar1,2");
            stage.PlayBeside("first");

            Assert.That(stage.Log, Is.Not.Empty);
        }

        [Test]
        public void LinkclassFindsTheFirstOfTheClass()
        {
            SceneStage stage = Stage("linkclass=Clerk");
            stage.Add("9:1", "cat", THERE);
            Entity first = stage.Add("9:2", "clerk", THERE);
            Entity second = stage.Add("9:3", "clerk", THERE);
            stage.PlayBeside("first");

            Assert.That((first.Driver, second.Driver), Is.EqualTo((Driver.Scene, Driver.Nobody)));
        }

        [Test]
        public void LinkclassFindsTheLeaderByHisClass()
        {
            SceneStage stage = Stage($"linkclass={SceneStage.LEADER}");
            stage.PlayBeside("first");

            Assert.That(stage.Leader.Driver, Is.EqualTo(Driver.Scene));
        }

        [TestCase("source", 0)]
        [TestCase("Target", 1)]
        public void RelentTakesOneOfTheTwo(string which, int expected)
        {
            SceneStage stage = Stage($"relent={which}");
            Entity[] both = { stage.Add("9:1", "clerk", THERE), stage.Add("9:2", "clerk", THERE) };
            stage.Scenes.Play(new SceneOrder("first") { IsAmbient = true, Source = both[0], Target = both[1] });

            Assert.That(both[expected].Driver, Is.EqualTo(Driver.Scene));
            Assert.That(both[1 - expected].Driver, Is.EqualTo(Driver.Nobody));
        }

        [Test]
        public void ForAStandInTheSourceItselfIsTakenAsWhenAskedFor()
        {
            (Entity clerk, SceneStage stage) = PlayedBetween("relent=source,1,2", null);
            Vector3 at = stage.Eye.Place;
            Assert.That(clerk.Driver, Is.EqualTo(Driver.Scene));
            int count = stage.Level.Entities.Count;

            (clerk, stage) = PlayedBetween("newent=clerk_two", "Clerk_two");
            Assert.That(clerk.Driver, Is.EqualTo(Driver.Scene));
            Assert.That(stage.Level.Entities.Count, Is.EqualTo(count), "Nobody is made.");
            Assert.That(stage.Eye.Place, Is.EqualTo(at));

            (clerk, stage) = PlayedBetween("newent=clerk_two", null);
            Assert.That(clerk.Driver, Is.EqualTo(Driver.Nobody));
            Assert.That(stage.Level.Entities.Count, Is.EqualTo(count + 1));

            (clerk, stage) = PlayedBetween("newent=clerk_three", "clerk_two");
            Assert.That(clerk.Driver, Is.EqualTo(Driver.Nobody), "Another one is meant as he is.");
        }

        private static (Entity Source, SceneStage Stage) PlayedBetween(string order, string standIn)
        {
            SceneStage stage = Stage(order);
            Entity clerk = stage.Add("9:1", "clerk", THERE);
            stage.Scenes.Play(new SceneOrder("first") { IsAmbient = true, Source = clerk, StandIn = standIn });
            return (clerk, stage);
        }

        [TestCase("source", true)]
        [TestCase("target", false)]
        public void OneOfTheTwoAloneIsFoundToo(string which, bool isFound)
        {
            SceneStage stage = Stage("relent=" + which);
            Entity clerk = stage.Add("9:1", "clerk", THERE);
            stage.Scenes.Play(new SceneOrder("first") { IsAmbient = true, Source = clerk });

            Assert.That(clerk.Driver, Is.EqualTo(isFound ? Driver.Scene : Driver.Nobody));
        }

        [Test]
        public void RelentWithoutTheTwoFindsNobody()
        {
            SceneStage stage = Stage("relent=source");
            Assert.DoesNotThrow(() => stage.PlayBeside("first"));
            Assert.That(stage.Log, Is.Not.Empty);
        }

        [Test]
        public void RelentDoesNotFindOneWhoIsGone()
        {
            SceneStage stage = Stage("relent=target");
            Entity gone = stage.Add("9:1", "clerk", THERE);
            var order = new SceneOrder("first") { IsAmbient = true, Source = stage.Leader, Target = gone };
            stage.Level.Remove(gone);

            Assert.DoesNotThrow(() => stage.Scenes.Play(order));
            Assert.That(stage.Log, Is.Not.Empty);
            Assert.That(gone.Driver, Is.EqualTo(Driver.Nobody));
        }

        // The way of the actor: he goes from HERE a long way off, or comes to HERE after half a second.
        [TestCase("linkent=9:1", false, 0)]
        [TestCase("linkent=9:1,0", false, 0)]
        [TestCase("linkent=9:1,1", false, 1)]
        [TestCase("linkent=9:1,2", false, 0)]
        [TestCase("linkent=9:1", true, 1)]
        [TestCase("linkent=9:1,1", true, 1)]
        [TestCase("linkent=9:1,2", true, 2)]
        [TestCase("linkclass=clerk", false, 0)]
        [TestCase("linkclass=clerk,2", false, 1)]
        [TestCase("linkclass=clerk", true, 1)]
        [TestCase("linkclass=clerk,0", true, 1)]
        [TestCase("relent=target", false, 0)]
        [TestCase("relent=target,1", false, 1)]
        [TestCase("relent=target", true, 1)]
        public void WhetherHisWayBeginsWhereHeStands(string order, bool isOnHisWay, int expected)
        {
            ScriptText script = isOnHisWay
                ? new ScriptText().Goes(1, (0.5f, HERE, Vector3.Zero))
                : new ScriptText().Goes(1, (0f, HERE, Vector3.Zero), (1f, HERE * 9f, Vector3.Zero));
            SceneStage stage = new SceneStage().Write("first", script.Orders(1, (0f, order)).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", THERE);
            stage.Scenes.Play(
                new SceneOrder("first") { IsAmbient = true, Source = stage.Leader, Target = clerk });

            SceneStage.AreNear(
                clerk.Place, expected == 0 ? HERE : expected == 1 ? THERE : Vector3.Zero);
        }

        [Test]
        public void WhoHasOnlyOnePlaceInTheScriptIsPutThereAtOnceWhereverHeStands()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Stands(1, HERE)
                .Orders(1, (0f, "linkent=9:1,1")).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", THERE);
            stage.PlayBeside("first");

            SceneStage.AreNear(clerk.Place, HERE);
            SceneStage.AreNear(clerk.PlaceBefore, HERE);
        }

        [TestCase("linkent=9:1,1,3", 100f)]
        [TestCase("linkent=9:1,0,3,250", 250f)]
        [TestCase("linkent=9:1,0,3,-5", 100f)]
        [TestCase("linkclass=clerk,1,3,250", 250f)]
        [TestCase("linkent=9:1,2,3,250", 0f)]
        [TestCase("linkent=9:1,1,71,250", 0f)]
        [TestCase("linkent=9:1,1,0,250", 0f)]
        public void AnotherActorIsPutAheadOfHim(string order, float distance)
        {
            // Actor 2 is on his way, and is seen as he has somebody too. The clerk faces along +Y.
            SceneStage stage = new SceneStage().Write("first", new ScriptText()
                .Stands(1, HERE).Goes(2, (5f, HERE, Vector3.Zero)).Orders(1, (0f, order))
                .Orders(2, (0f, "linkent=9:2,2")).Lasts(1f)).Enter();
            stage.Add("9:1", "clerk", THERE, 90f);
            Entity seen = stage.Add("9:2", "cat", HERE);
            stage.PlayBeside("first");

            SceneStage.AreNear(
                seen.Place, distance == 0f ? Vector3.Zero : THERE + new Vector3(0f, distance, 0f), 0.5f);
        }

        [Test]
        public void NewentMakesOneAtTheActorsPlaceAndRemovesHim()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText()
                .Walks(1, HERE, HERE + new Vector3(0f, 100f, 0f), 1f).Orders(1, (0.2f, "newent=bird"))).Enter();
            stage.PlayBeside("first");
            stage.Tick();
            Assert.That(stage.Level.Entities.Count, Is.EqualTo(1));

            stage.Tick();
            Entity bird = stage.Level.Entities[1];
            Assert.That((bird.Kind.Name, bird.Driver), Is.EqualTo(("bird", Driver.Scene)));
            Assert.That(bird.Words.ContainsKey("newscaling"), Is.False);
            SceneStage.AreNear(bird.Place, HERE + new Vector3(0f, 20f, 0f));
            Assert.That(bird.Angles.Y, Is.EqualTo(90f).Within(0.5f));

            stage.Tick(8);
            Assert.That(stage.Level.Entities.Count, Is.EqualTo(1));
        }

        [Test]
        public void OneThatIsMadeForAnActorWithASizeIsToldSo()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText()
                .Stands(1, HERE).Sized(1, new Vector3(2f)).Orders(1, (0f, "newent=bird")).Lasts(1f)).Enter();
            stage.PlayBeside("first");

            Assert.That(stage.Level.Entities[1].Words["newscaling"], Is.EqualTo("1"));
            Assert.That(stage.Level.Entities[1].Look.Scale, Is.EqualTo(new Vector3(2f)));
        }

        [Test]
        public void WhatCannotBeMadeIsLeftOut()
        {
            SceneStage stage = Stage("linkent=9:1;newent=nobody;hidden=1");
            Entity clerk = stage.Add("9:1", "clerk", THERE);
            stage.PlayBeside("first");

            Assert.That((clerk.Driver, clerk.Look.IsHidden), Is.EqualTo((Driver.Nobody, false)));
            Assert.That(stage.Log, Is.Not.Empty);
        }

        [Test]
        public void DupentMakesOneOfTheSameClass()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText()
                .Stands(1, HERE).Stands(2, THERE).Orders(1, (0f, "linkent=9:1")).Orders(2, (0f, "dupent=2"))
                .Lasts(1f)).Enter();
            stage.Add("9:1", "clerk", THERE);
            stage.PlayBeside("first");

            Assert.That(stage.Level.Entities[2].Kind.Name, Is.EqualTo("clerk"));
            SceneStage.AreNear(stage.Level.Entities[2].Place, THERE);
        }

        [Test]
        public void DupentOfTheLeaderMakesOneOfHisClass()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText()
                .Stands(1, HERE).Stands(2, THERE).Orders(1, (0f, "linkent=PlayerChar0")).Orders(2, (0f, "dupent=2"))
                .Lasts(1f)).Enter();
            stage.PlayBeside("first");

            Assert.That(stage.Level.Entities[1].Kind.Name, Is.EqualTo(SceneStage.LEADER));
        }

        [TestCase("dupent=9")]
        [TestCase("dupent=0")]
        [TestCase("dupent=99")]
        public void DupentOfNobodyMakesNobody(string order)
        {
            SceneStage stage = Stage(order);
            stage.PlayBeside("first");

            Assert.That(stage.Level.Entities.Count, Is.EqualTo(1));
        }

        [Test]
        public void WhenNobodyIsFoundTheActorKeepsWhomHeHas()
        {
            SceneStage stage = Stage("linkent=9:1;linkent=9:7;linkclass=dog");
            Entity clerk = stage.Add("9:1", "clerk", THERE);
            stage.PlayBeside("first");

            Assert.That(clerk.Driver, Is.EqualTo(Driver.Scene));
        }

        private static Entity[] AddParty(SceneStage stage)
        {
            Entity second = stage.Add("5001:1", "character_second", THERE);
            Entity third = stage.Add("5002:1", "character_third", THERE);
            stage.Level.Companions[0] = second;
            stage.Level.Companions[1] = third;
            return new[] { stage.Leader, second, third };
        }
    }
}

using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>Scripts that play while a battle goes on.</summary>
    public sealed class SceneFightTests
    {
        private const string STANCE = "fight_a";

        private static readonly Vector3 HERE = new Vector3(100f, 200f, 50f);
        private static readonly Vector3 AWAY = new Vector3(100f, 700f, 50f);
        private static readonly Vector3 THERE = new Vector3(-300f, 40f, 0f);

        private SceneStage stage;
        private SceneFight fight;
        private Entity rat;
        private Entity spot;

        /// <summary>A battle in which a rat has the number 7. It stands at a spot with the number 3.</summary>
        [SetUp]
        public void Begin()
        {
            stage = new SceneStage();
            fight = new SceneFight(stage.Said);
            rat = stage.Add("9:1", "rat", THERE, 30f);
            rat.Animation.Own = STANCE;
            spot = stage.Add("9:2", "spot", THERE * 2f);
            fight.Known[(3, false)] = spot;
            fight.Known[(3, true)] = rat;
            fight.Known[(7, false)] = rat;
            stage.Scenes.Fight = fight;
        }

        /// <summary>Actor 1 goes from <see cref="HERE"/> to <see cref="AWAY"/> in a second. This comes first.</summary>
        private IScene Walk(string order, Entity target = null)
        {
            stage.Write("first", new ScriptText().Walks(1, HERE, AWAY, 1f).Stands(2, HERE).Orders(1, (0f, order))
                .Lasts(3f)).Enter();
            return stage.Scenes.Play(new SceneOrder("first") { IsAmbient = true, Target = target });
        }

        [TestCase("linkbattle=3,1", true)]
        [TestCase("linkbattle=3,0", false)]
        [TestCase("linkbattle=7,0", true)]
        public void AnActorGetsSomebodyByHisNumber(string order, bool isRat)
        {
            Walk(order);
            stage.Tick(20);
            Assert.That((rat.Driver, spot.Driver),
                Is.EqualTo(isRat ? (Driver.Scene, Driver.Nobody) : (Driver.Nobody, Driver.Scene)));
            SceneStage.AreNear(isRat ? rat.Place : spot.Place, AWAY);
        }

        [TestCase("linkbattle=3,1", false)]
        [TestCase("linkbattle=3,1,0", false)]
        [TestCase("linkbattle=3,1,1", true)]
        public void HisWayCanBeginWhereHeStands(string order, bool beginsThere)
        {
            stage.Write("first", new ScriptText().Goes(
                1, (0f, HERE, Vector3.Zero), (1f, HERE, Vector3.Zero), (2f, AWAY, Vector3.Zero))
                .Orders(1, (1.5f, order)).Lasts(3f)).Enter().PlayBeside("first");
            stage.Tick(15);
            Assert.That(Vector3.Distance(rat.Place, THERE) < 60f, Is.EqualTo(beginsThere), $"{rat.Place}");
        }

        [TestCase("linkbattle=3,1,0,3", 100f)]
        [TestCase("linkbattle=3,1,0,3,40", 40f)]
        [TestCase("linkbattle=3,1,0,3,-5", 100f)]
        public void AnotherActorIsPutBeforeHim(string order, float distance)
        {
            rat.PutAt(THERE, new Vector3(0f, 90f, 0f));
            Entity clerk = stage.Add("9:3", "clerk", Vector3.Zero);
            stage.Write("first", new ScriptText().Stands(1, HERE).Goes(2, (5f, HERE, Vector3.Zero))
                .Orders(1, (0f, order)).Orders(2, (0f, "linkent=9:3,2")).Lasts(1f)).Enter().PlayBeside("first");
            SceneStage.AreNear(clerk.Place, THERE + Vector3.UnitY * distance, 0.5f);
        }

        [Test]
        public void WithANumberOfNobodyHeKeepsWhomHeHad()
        {
            Walk("linkbattle=3,1;linkbattle=44,1");
            stage.Tick();
            Assert.That(rat.Driver, Is.EqualTo(Driver.Scene));
            Assert.That(stage.Log.Single(), Does.Contain("44"));
        }

        [Test]
        public void WhomHeGotByNumberFitsTheOtherLinksToo()
        {
            stage.Write("first", new ScriptText().Stands(1, HERE)
                .Orders(1, (0f, "linkbattle=3,1;hidden=1"), (0.2f, "linkent=9:1,1;linkclass=rat,1"))
                .Lasts(1f)).Enter().PlayBeside("first");
            stage.Tick(3);
            Assert.That(rat.Look.IsHidden, Is.True, "so nothing was given back");
        }

        [Test]
        public void OneWhomAnotherScriptHasIsNotGiven()
        {
            stage.Write("second", new ScriptText().Stands(1, HERE).Orders(1, (0f, "linkbattle=3,1")).Lasts(3f));
            Walk("linkbattle=3,1");
            stage.PlayBeside("second");
            stage.Tick(20);
            SceneStage.AreNear(rat.Place, AWAY);
            Assert.That(stage.Log, Is.Not.Empty);
        }

        [Test]
        public void TheBattleIsToldWhenToShowTheDamageAndWhatSpreads()
        {
            stage.Write("first", new ScriptText().Stands(1, HERE).Stands(2, HERE)
                .Orders(1, (0f, "linkbattle=3,1"), (1f, "radius_attack=300,1")).Orders(2, (1f, "radius_attack=900,1"))
                .Orders((2f, "displaydamage")).Lasts(3f)).Enter().PlayBeside("first");
            stage.Tick(9);
            Assert.That(stage.Hear(), Is.Empty);
            stage.Tick(3);
            Assert.That(stage.Hear(), Is.EqualTo("spread 300"), "actor 2 has nobody");
            stage.Tick(12);
            Assert.That(stage.Hear(), Is.EqualTo("damage"));
        }

        [Test]
        public void AMarkedOneIsHandedOverAndStays()
        {
            IScene scene = Walk("newent=bird;markmonster");
            Entity bird = fight.Marked.Single();
            scene.Stop();
            Assert.That(bird.Words["classname"], Is.EqualTo("bird"));
            Assert.That(stage.Level.Find(bird.Number), Is.SameAs(bird));
        }

        [Test]
        public void WhoeverTheActorHasIsMarked()
        {
            Walk("linkbattle=3,1;markmonster");
            Assert.That(fight.Marked, Is.EqualTo(new[] { rat }));
        }

        [Test]
        public void OneWhoMayNotBeMovedIsOnlyTurned()
        {
            fight.Rooted.Add(rat);
            Walk("linkbattle=3,1");
            stage.Tick(5);
            SceneStage.AreNear(rat.Place, THERE, 0.001f);
            Assert.That(rat.Angles.Y, Is.Not.EqualTo(30f).Within(1f));
        }

        [Test]
        public void OneWhoMayNotBeMovedDoesNotComeDownToTheFloorEither()
        {
            fight.Rooted.Add(rat);
            rat.PutAt(THERE + Vector3.UnitZ * 80f, Vector3.Zero);
            Walk("linkbattle=3,1;floor=1");
            stage.Tick(5);
            SceneStage.AreNear(rat.Place, THERE + Vector3.UnitZ * 80f, 0.001f);
        }

        [TestCase(true, 30f)]
        [TestCase(false, 90f)]
        public void OneWhoMayNotBeTurnedIsNotWhenTheScriptIsAimedAtHim(bool isAimedAt, float yaw)
        {
            fight.Stiff.Add(rat);
            Walk("linkbattle=3,1", isAimedAt ? rat : spot);
            stage.Tick(20);
            Assert.That(rat.Angles.Y, Is.EqualTo(yaw).Within(0.01f));
            SceneStage.AreNear(rat.Place, AWAY);
        }

        [Test]
        public void ASpinTurnsHimAllTheSameAndEverFaster()
        {
            fight.Stiff.Add(rat);
            Walk("linkbattle=3,1;rotv=0,10,0", rat);
            foreach (float yaw in new[] { 31f, 33f, 36f, 40f })
            {
                stage.Tick();
                Assert.That(rat.Angles.Y, Is.EqualTo(yaw).Within(0.01f));
            }
        }

        [Test]
        public void HowTheyStandInABattleIsLeftAlone()
        {
            IScene scene = Walk("linkbattle=3,1");
            Assert.That(rat.Animation.Own, Is.EqualTo(STANCE));
            rat.Animation.Own = "dizzy_a";
            scene.Stop();
            Assert.That(rat.Animation.Own, Is.EqualTo("dizzy_a"));
        }

        [Test]
        public void WhomAScriptGotInABattleStandsAfterItAsHeDid()
        {
            IScene scene = Walk("linkbattle=3,1");
            rat.Animation.Own = "dizzy_a";
            stage.Scenes.Fight = null;
            scene.Stop();
            Assert.That(rat.Animation.Own, Is.EqualTo(STANCE));
        }

        [Test]
        public void WithoutABattleTheyStandAsEver()
        {
            stage.Scenes.Fight = null;
            IScene scene = Walk("linkent=9:1");
            Assert.That(rat.Animation.Own, Is.EqualTo("amb_a"));
            scene.Stop();
            Assert.That(rat.Animation.Own, Is.EqualTo(STANCE));
        }

        [Test]
        public void AllScenesAreStoppedButNotWhatPlaysBesideTheGame()
        {
            var script = new ScriptText().Orders((1f, "sequence=1:1")).Lasts(5f);
            stage.Write("first", script).Write("second", script).Write("third", script).Enter();
            IScene[] scenes = { stage.Play("first", () => stage.Said.Add("then")), stage.Play("second") };
            IScene beside = stage.PlayBeside("third");
            stage.Tick(3);
            stage.Hear();
            stage.Scenes.StopAll();

            Assert.That(scenes.Any(one => one.IsPlaying), Is.False);
            Assert.That(beside.IsPlaying, Is.True);
            Assert.That(stage.Held, Is.EqualTo(Things.None));
            Assert.That(stage.Hear(), Does.Not.Contain("then"));
            stage.Tick(10);
            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1"));
        }

        [Test]
        public void WithoutALevelNothingIsStopped() => Assert.DoesNotThrow(() => stage.Scenes.StopAll());
    }
}

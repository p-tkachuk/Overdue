using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>Who has somebody when several want him, and what he is again when he is let go of.</summary>
    public sealed class SceneKeepTests
    {
        private static readonly Vector3 HERE = new Vector3(100f, 200f, 50f);
        private static readonly Vector3 THERE = new Vector3(-300f, 40f, 0f);

        [Test]
        public void WhoeverIsLetGoGetsBackWhatHeHad()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Stands(1, HERE)
                .Orders(1, (0f, "linkent=9:1,2;hidden=1;swapmdl=models/other.mda;animloop=5,b,1"), (1f, "unlink"))
                .Lasts(2f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", THERE);
            clerk.Animation.Own = "nod_a";
            stage.PlayBeside("first");
            Assert.That(
                (clerk.Look.IsHidden, clerk.Stops, clerk.Look.Model, clerk.Animation.Own, clerk.Driver),
                Is.EqualTo((true, Stops.Nothing, "models/other.mda", "amb_a", Driver.Scene)));

            stage.Tick(10);
            Assert.That(
                (clerk.Look.IsHidden, clerk.Stops, clerk.Look.Model, clerk.Animation.Own, clerk.Driver),
                Is.EqualTo((false, Stops.Box, "models/clerk.mda", "nod_a", Driver.Nobody)));
            Assert.That(clerk.Animation.Asked[0].Sequence, Is.EqualTo("five_b"));
            SceneStage.AreNear(clerk.Place, HERE);
        }

        [Test]
        public void OneWhoWasHiddenIsHiddenAgain()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Stands(1, HERE)
                .Orders(1, (0f, "linkent=9:1;hidden=0")).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", THERE);
            clerk.Look.IsHidden = true;
            clerk.Stops = Stops.Zone;
            IScene scene = stage.PlayBeside("first");
            Assert.That((clerk.Look.IsHidden, clerk.Stops), Is.EqualTo((false, Stops.Box)));

            scene.Stop();
            Assert.That((clerk.Look.IsHidden, clerk.Stops), Is.EqualTo((true, Stops.Zone)));
        }

        [Test]
        public void HeStandsUprightAndFacesAsHeDid()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText()
                .Stands(1, HERE).Stands(2, HERE + new Vector3(0f, 100f, 100f)).LooksAt(1, 2).Rolls(1, 20f)
                .Orders(1, (0f, "linkent=9:1")).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", THERE);
            IScene scene = stage.PlayBeside("first");
            stage.Tick();
            Assert.That(clerk.Angles.X, Is.EqualTo(-45f).Within(0.5f));

            scene.Stop();
            SceneStage.AreNear(clerk.Angles, new Vector3(0f, 90f, 0f), 0.5f);
        }

        [TestCase("swapmdl=models/other.mda", "models/clerk.mda")]
        [TestCase("swapmdl=models/other.mda;swapmdl=models/third.mda", "models/clerk.mda")]
        [TestCase("swapmdl=models/other.mda,permanent", "models/other.mda")]
        [TestCase("swapmdl=models/other.mda,Permanent;swapmdl=models/third.mda", "models/third.mda")]
        public void AModelCanBeForGood(string order, string expected)
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Stands(1, HERE)
                .Orders(1, (0f, "linkent=9:1;" + order)).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", THERE);
            stage.PlayBeside("first").Stop();

            Assert.That(clerk.Look.Model, Is.EqualTo(expected));
        }

        [Test]
        public void HowFastHeGoesByHimselfIsNotTouched()
        {
            var speed = new Vector3(1f, 2f, 3f);
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Walks(1, HERE, THERE, 1f)
                .Orders(1, (0f, "linkent=9:1")).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", HERE);
            clerk.Velocity = speed;
            IScene scene = stage.PlayBeside("first");
            stage.Tick(3);
            Assert.That(clerk.Velocity, Is.EqualTo(speed));

            scene.Stop();
            Assert.That(clerk.Velocity, Is.EqualTo(speed));
        }

        [Test]
        public void OneThatWasMadeStaysWhenHeIsMarked()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Stands(1, HERE).Stands(2, THERE)
                .Orders(1, (0f, "newent=bird;hidden=1;markmonster")).Orders(2, (0f, "newent=bird")).Lasts(1f)).Enter();
            stage.PlayBeside("first");
            Assert.That(stage.Level.Entities.Count, Is.EqualTo(3));
            stage.Tick(12);

            Assert.That(stage.Level.Entities.Count, Is.EqualTo(2));
            Entity bird = stage.Level.Entities[1];
            Assert.That((bird.Driver, bird.Look.IsHidden), Is.EqualTo((Driver.Nobody, true)));
            SceneStage.AreNear(bird.Place, HERE);
        }

        [Test]
        public void WhoWasMadeIsOfAScriptAlsoWhenHeStays()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText()
                .Stands(1, HERE).Stands(2, THERE).Stands(3, HERE)
                .Orders(1, (0f, "newent=bird"), (0.3f, "markmonster")).Orders(2, (0f, "newent=cat"))
                .Orders(3, (0f, "linkent=9:1")).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", THERE);
            stage.PlayBeside("first");
            Entity bird = stage.Level.Entities[2], cat = stage.Level.Entities[3];
            Assert.That((bird.IsOfScript, cat.IsOfScript, clerk.IsOfScript), Is.EqualTo((true, true, false)));

            stage.Tick(12);
            Assert.That(stage.Level.Entities, Has.Member(bird).And.No.Member(cat));
            Assert.That((bird.IsOfScript, clerk.IsOfScript), Is.EqualTo((true, false)));
        }

        [Test]
        public void AnotherScriptIsRefused()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(1, HERE).Orders(1, (0f, "linkent=9:1,2")).Lasts(1f))
                .Write("second", new ScriptText().Stands(1, THERE).Stands(2, THERE)
                    .Orders(1, (0f, "linkent=9:1,2")).Orders(2, (0f, "linkent=9:2,2;linkclass=clerk")).Lasts(2f))
                .Enter();
            Entity clerk = stage.Add("9:1", "clerk", Vector3.Zero);
            Entity cat = stage.Add("9:2", "cat", Vector3.Zero);
            stage.PlayBeside("first");
            stage.PlayBeside("second");
            Assert.That(stage.Log, Is.Not.Empty);
            Assert.That(cat.Driver, Is.EqualTo(Driver.Nobody), "Its actor has asked for another since.");
            stage.Tick(5);
            SceneStage.AreNear(clerk.Place, HERE);

            stage.Tick(10);
            Assert.That(clerk.Driver, Is.EqualTo(Driver.Nobody), "The second script has nobody.");
            SceneStage.AreNear(clerk.Place, HERE);
        }

        [Test]
        public void AnotherActorOfTheSameScriptTakesHimOver()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Stands(1, HERE).Stands(2, THERE)
                .Orders(1, (0f, "linkent=9:1,2;hidden=1"), (0.4f, "hidden=0"))
                .Orders(2, (0.2f, "linkent=9:1,2")).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", Vector3.Zero);
            stage.PlayBeside("first");
            stage.Tick(2);
            SceneStage.AreNear(clerk.Place, THERE);
            SceneStage.AreNear(clerk.PlaceBefore, THERE);

            stage.Tick(3);
            Assert.That(clerk.Look.IsHidden, Is.True, "The first actor has nobody any more.");
            stage.Tick(5);
            Assert.That((clerk.Look.IsHidden, clerk.Stops, clerk.Driver),
                Is.EqualTo((false, Stops.Box, Driver.Nobody)), "He gets back what he had before both.");
        }

        [Test]
        public void WhomScriptsGotByRelentSeveralHave()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(1, HERE).Orders(1, (0f, "relent=target")).Lasts(1f))
                .Write("second", new ScriptText().Stands(1, THERE).Orders(1, (0f, "relent=target")).Lasts(0.5f))
                .Enter();
            Entity clerk = stage.Add("9:1", "clerk", Vector3.Zero);
            SceneOrder With(string name) =>
                new SceneOrder(name) { IsAmbient = true, Source = stage.Leader, Target = clerk };
            stage.Scenes.Play(With("first"));
            stage.Scenes.Play(With("second"));
            stage.Tick(3);
            SceneStage.AreNear(clerk.Place, THERE);

            stage.Tick(4);
            SceneStage.AreNear(clerk.Place, HERE);
            Assert.That(clerk.Driver, Is.EqualTo(Driver.Scene));
            stage.Tick(4);
            Assert.That(clerk.Driver, Is.EqualTo(Driver.Nobody));
        }

        [Test]
        public void OneWhoWasMadeForTheActorCanBeWhomItFinds()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Stands(1, HERE)
                .Orders(1, (0f, "newent=bird"), (0.2f, "linkclass=bird")).Lasts(0.5f)).Enter();
            stage.PlayBeside("first");
            Entity bird = stage.Level.Entities[1];
            stage.Tick(3);
            Assert.That(stage.Level.Entities, Has.Member(bird));
            SceneStage.AreNear(bird.Place, HERE);

            stage.Tick(3);
            Assert.That(stage.Level.Entities, Has.No.Member(bird), "He goes with the script all the same.");
        }

        [Test]
        public void TwoActorsOfAScriptCanHaveHimByRelent()
        {
            // As when somebody does something to himself: he is the source and the target.
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Stands(1, HERE).Stands(2, THERE)
                .Orders(1, (0f, "relent=source"), (0.3f, "hidden=1")).Orders(2, (0f, "relent=target"))
                .Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", Vector3.Zero);
            stage.Scenes.Play(new SceneOrder("first") { IsAmbient = true, Source = clerk, Target = clerk });
            stage.Tick(5);

            Assert.That(clerk.Look.IsHidden, Is.True, "The first actor has him too.");
            SceneStage.AreNear(clerk.Place, THERE);
        }

        [Test]
        public void WhomAScriptHasForItselfItHasAlsoAfterRelent()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(1, HERE).Stands(2, THERE)
                    .Orders(1, (0f, "linkent=9:1"), (0.2f, "hidden=1")).Orders(2, (0f, "relent=source")).Lasts(1f))
                .Write("second", new ScriptText().Stands(1, Vector3.Zero).Orders(1, (0f, "linkent=9:1")).Lasts(1f))
                .Enter();
            Entity clerk = stage.Add("9:1", "clerk", Vector3.Zero);
            stage.Scenes.Play(new SceneOrder("first") { IsAmbient = true, Source = clerk });
            stage.PlayBeside("second");
            stage.Tick(3);

            Assert.That(clerk.Look.IsHidden, Is.False, "The first actor has nobody any more.");
            SceneStage.AreNear(clerk.Place, THERE);
        }

        [TestCase("hidden=1", 0)]
        [TestCase("swapmdl=models/other.mda", 2)]
        [TestCase("swapmdl=models/other.mda,permanent", 1)]
        public void AModelIsGivenBackOnlyWhenHeHasAnother(string order, int expected)
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Stands(1, HERE)
                .Orders(1, (0f, "linkent=9:1;" + order)).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", THERE);
            int before = clerk.Look.ModelsGiven;
            stage.PlayBeside("first").Stop();

            Assert.That(clerk.Look.ModelsGiven - before, Is.EqualTo(expected));
        }

        [Test]
        public void AModelForGoodIsWhatALaterScriptGivesBack()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(1, HERE)
                    .Orders(1, (0f, "linkent=9:1;swapmdl=models/other.mda,permanent")).Lasts(1f))
                .Write("second", new ScriptText().Stands(1, HERE)
                    .Orders(1, (0f, "linkent=9:1;swapmdl=models/third.mda")).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", THERE);
            stage.PlayBeside("first").Stop();
            stage.PlayBeside("second").Stop();

            Assert.That(clerk.Look.Model, Is.EqualTo("models/other.mda"));
        }

        [Test]
        public void OneWhoFitsAlreadyIsKeptAsHeIs()
        {
            // The second and third commands change nothing: he is not anchored, and stays hidden.
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Stands(1, HERE)
                .Orders(1, (0f, "linkent=9:1,2;hidden=1"), (0.2f, "linkent=9:1,1;linkclass=clerk,1"))
                .Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", THERE);
            stage.PlayBeside("first");
            clerk.PutAt(THERE, Vector3.Zero);
            stage.Tick(2);

            Assert.That(clerk.Look.IsHidden, Is.True);
            SceneStage.AreNear(clerk.Place, HERE);
        }

        [Test]
        public void OneThatWasMadeIsKeptWhenHeFits()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Stands(1, HERE)
                .Orders(1, (0f, "newent=bird"), (0.2f, "newent=Bird"), (0.4f, "newent=cat")).Lasts(1f)).Enter();
            stage.PlayBeside("first");
            Entity bird = stage.Level.Entities[1];
            stage.Tick(3);
            Assert.That(stage.Level.Entities, Has.Member(bird));

            stage.Tick();
            Assert.That(stage.Level.Entities.Count, Is.EqualTo(2));
            Assert.That(stage.Level.Entities[1].Kind.Name, Is.EqualTo("cat"));
        }

        [Test]
        public void ThePartysNamesTakeHimAnew()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Stands(1, HERE)
                .Orders(1, (0f, "linkent=PlayerChar0,2;hidden=1"), (0.2f, "linkent=PlayerChar0,2")).Lasts(1f)).Enter();
            stage.PlayBeside("first");
            Assert.That(stage.Leader.Look.IsHidden, Is.True);
            stage.Tick(2);

            Assert.That((stage.Leader.Look.IsHidden, stage.Leader.Driver), Is.EqualTo((false, Driver.Scene)));
        }

        [Test]
        public void AnActorWhoGetsAnotherLetsGoOfTheFirst()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Stands(1, HERE)
                .Orders(1, (0f, "linkent=9:1,2;hidden=1;floor=1"), (0.2f, "linkent=9:2,2")).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", THERE);
            Entity cat = stage.Add("9:2", "cat", THERE);
            stage.PlayBeside("first");
            stage.Tick(2);

            Assert.That((clerk.Driver, clerk.Look.IsHidden), Is.EqualTo((Driver.Nobody, false)));
            Assert.That((cat.Driver, cat.Look.IsHidden), Is.EqualTo((Driver.Scene, false)));
            Assert.That(cat.Place.Z, Is.LessThan(1f), "The actor still stands on the floor.");
        }

        [Test]
        public void WhoIsRemovedMeanwhileIsWithNobody()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Stands(1, HERE)
                .Orders(1, (0f, "linkent=9:1"), (0.3f, "hidden=0;animonce=5,a,1")).Lasts(0.5f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", THERE);
            clerk.Look.IsHidden = true;
            stage.PlayBeside("first");
            stage.Level.Remove(clerk);
            clerk.PutAt(Vector3.Zero, Vector3.Zero);
            stage.Tick(6);

            SceneStage.AreNear(clerk.Place, Vector3.Zero);
            Assert.That(clerk.Look.IsHidden, Is.True);
        }

        [Test]
        public void ACompanionWhoIsRemovedIsInThePartysPlaceNoMore()
        {
            SceneStage stage = new SceneStage().Enter();
            Entity second = stage.Add("5001:1", "character_second", THERE);
            stage.Level.Companions[1] = second;
            stage.Level.Remove(second);

            Assert.That(stage.Level.Companions, Is.EqualTo(new Entity[] { null, null }));
        }
    }
}

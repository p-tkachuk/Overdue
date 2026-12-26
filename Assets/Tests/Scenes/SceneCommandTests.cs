using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What the commands of a script do.</summary>
    public sealed class SceneCommandTests
    {
        private static readonly Vector3 HERE = new Vector3(100f, 200f, 50f);

        private static Entity PlayWithClerk(string orders, out SceneStage stage)
        {
            stage = new SceneStage().Write("first", new ScriptText().Stands(1, HERE)
                .Orders(1, (0f, "linkent=9:1;" + orders)).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", HERE);
            stage.PlayBeside("first");
            return clerk;
        }

        [TestCase("animonce=5,b,1", ActKind.Once, true, 0)]
        [TestCase("animonce=5,b,0", ActKind.Once, false, 0)]
        [TestCase("animloop=5,b,0", ActKind.Loop, false, 0)]
        [TestCase("animhold=5,b,1", ActKind.Hold, true, 0)]
        [TestCase("animframe=5,b,3", ActKind.Frame, true, 3)]
        public void AnAnimationIsAskedOfHim(string order, ActKind kind, bool isAtOnce, int frame)
        {
            Entity clerk = PlayWithClerk(order, out _);

            Act act = clerk.Animation.Asked.Single();
            Assert.That(
                (act.Sequence, act.Kind, act.IsAtOnce, act.Frame), Is.EqualTo(("five_b", kind, isAtOnce, frame)));
        }

        [Test]
        public void SeveralAnimationsWaitInTheirOrder()
        {
            Entity clerk = PlayWithClerk("animonce=5,a,1;animonce=7,c,0;animloop=5,b,0", out _);

            Assert.That(
                clerk.Animation.Asked.Select(act => act.Sequence), Is.EqualTo(new[] { "five_a", "seven_c", "five_b" }));
        }

        [Test]
        public void HisAnimationsAreForgotten()
        {
            Assert.That(PlayWithClerk("animloop=5,b,1;animclear", out _).Animation.IsAsked, Is.False);
        }

        [Test]
        public void ANumberThatStandsForNoAnimationAsksNothing()
        {
            Assert.That(PlayWithClerk("animloop=5,b,1;animonce=99,b,1", out _).Animation.Asked.Count, Is.EqualTo(1));
        }

        [Test]
        public void WhatNeedsSomebodyDoesNothingWithoutHim()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Stands(1, HERE).Orders(
                1, (0f, "hidden=1;animonce=5,a,1;animclear;swapmdl=models/other.mda;markmonster;sequence=1:1"))
                .Orders((0f, "sequence=1:2")).Lasts(1f)).Enter();
            Assert.DoesNotThrow(() => stage.PlayBeside("first"));

            Assert.That(stage.Hear(), Is.EqualTo("entry 1:2"));
        }

        [Test]
        public void TheLeaderIsLikeEverybodyElse()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Stands(1, HERE).Orders(
                1, (0f, "linkent=PlayerChar0,2;hidden=1;animloop=5,b,1;swapmdl=models/other.mda")).Lasts(1f)).Enter();
            stage.PlayBeside("first");

            SceneStage.AreNear(stage.Leader.Place, HERE);
            Assert.That(
                (stage.Leader.Look.IsHidden, stage.Leader.Look.Model, stage.Leader.Animation.Asked[0].Sequence),
                Is.EqualTo((true, "models/other.mda", "five_b")));
            stage.Tick(10);
            Assert.That(stage.Leader.Look.IsHidden, Is.False);
        }

        [TestCase("sequence=16:0100", "entry 16:0100")]
        [TestCase("sequence=00:0000", "")]
        [TestCase("sequence=0:0", "")]
        [TestCase("closewindow=9:12", "now ui_closewindow|9:12")]
        [TestCase("closewindow=0:0", "now ui_closeallwindows")]
        [TestCase("gamevar=hits,3", "now gamevar|hits|3")]
        [TestCase("target=gate", "use gate")]
        [TestCase("map=docks fromship", "line map docks fromship")]
        [TestCase("sky=space 2", "line sky space 2")]
        [TestCase("fog=.0003 .1 .2 .3", "line gl_fog .0003 .1 .2 .3")]
        [TestCase("timescale=1.5", "line timescale 1.5")]
        public void OtherPartsAreAsked(string order, string expected)
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Orders((0f, order))).Enter();
            stage.Play("first");

            Assert.That(stage.Hear(), Is.EqualTo(expected));
        }

        [Test]
        public void TheyAreAskedInTheOrderOfTheScript()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Orders(
                (0f, "closewindow=9:12;gamevar=hits,3;sequence=1:1;target=gate"), (0.1f, "sequence=1:2"))).Enter();
            stage.Play("first");
            stage.Tick();

            Assert.That(
                stage.Hear(),
                Is.EqualTo("now ui_closewindow|9:12; now gamevar|hits|3; entry 1:1; use gate; entry 1:2"));
        }

        [Test]
        public void ACornerIsCalled()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Orders((0f, "pathtarget=corner2"))).Enter();
            stage.Play("first");

            Assert.That(stage.Level.CalledCorner, Is.EqualTo("corner2"));
        }

        [Test]
        public void ACommandThatIsNotKnownIsLoggedOnce()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Orders(
                (0f, "displaydamage"), (0.1f, "displaydamage;sequence=1:1"))).Enter();
            stage.Play("first");
            stage.Tick();

            Assert.That(stage.Log.Count(line => line.Contains("displaydamage")), Is.EqualTo(1));
            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1"));
        }
    }
}

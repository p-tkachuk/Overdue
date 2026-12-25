using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>What everybody shows at first, and who shows anything at all.</summary>
    public sealed class FirstFrameTests
    {
        private MadeUpStage stage;

        [SetUp]
        public void SetUp() => stage = new MadeUpStage();

        [Test]
        public void AllBeginWithTheFirstFrameOfWhatTheyDo()
        {
            Entity standing = stage.Clerk();
            Entity asked = stage.Clerk("default_anim", "talk_b");
            stage.Pass(0f);
            Assert.That(stage.ShowsJust(standing, stage.ClerksModel["amb_a"].First), Is.True);
            Assert.That(stage.ShowsJust(asked, stage.ClerksModel["talk_b"].First), Is.True);
        }

        [TestCase("talk_b")]
        [TestCase("talk_b;amb_a;wave", Description = "Only one letter counts")]
        public void WhatTheMapAsksForIsLooped(string word)
        {
            Entity asked = stage.Clerk("default_anim", word);
            stage.Pass(5f, () => Assert.That(stage.NameOf(asked), Is.EqualTo("talk_b")));
        }

        [Test]
        public void OneWhoComesLaterBeginsThen()
        {
            stage.Clerk();
            stage.Pass(0.33f);
            Entity late = stage.Clerk("default_anim", "amb_b");
            stage.Pass(0.02f);
            Assert.That(stage.NameOf(late), Is.EqualTo("amb_b"));
            Assert.That(stage.PlaceIn(late), Is.LessThan(0.5f));
            stage.Pass(0.3f);
            Assert.That(stage.PlaceIn(late), Is.EqualTo(2.6f).Within(0.8f));
        }

        [Test]
        public void OneWhoLeavesIsForgotten()
        {
            Entity one = stage.Clerk();
            Entity other = stage.Clerk();
            stage.Pass(0.2f);
            stage.Level.Remove(one);
            Moment last = one.Look.Moment;
            stage.Pass(0.2f);
            Assert.That(one.Look.Moment, Is.EqualTo(last));
            Assert.That(stage.PlaceIn(other), Is.EqualTo(4f).Within(0.5f));
        }

        [Test]
        public void OneWhoIsHiddenGoesOn()
        {
            Entity hidden = stage.Clerk();
            hidden.Look.IsHidden = true;
            hidden.Animation.Ask(new Act("talk_b", ActKind.Once));
            stage.Pass(0.5f);
            Assert.That(hidden.Animation.Finished, Is.EqualTo(1));
        }

        [Test]
        public void ANestShowsItsFirstFrame()
        {
            (Entity nest, _) = stage.With(MadeUpStage.Kind(Nature.Nest), ("heap", 2), ("amb_a", 4));
            nest.Animation.Ask(new Act("amb_a", ActKind.Loop));
            stage.Pass(0.55f, () => Assert.That(stage.ShowsJust(nest, 0), Is.True));
        }

        [TestCase(null)]
        [TestCase("models/missing.mda")]
        public void OneWithoutAModelIsLeftAlone(string model)
        {
            Entity bare = stage.Clerk();
            bare.Look.Model = model;
            bare.Look.Moment = new Moment(3, 4, 0.5f);
            stage.Pass(0.3f);
            Assert.That(bare.Look.Moment, Is.EqualTo(new Moment(3, 4, 0.5f)));
        }

        [Test]
        public void WhatOneWithoutAModelIsToDoOnceIsOverAtOnce()
        {
            Entity bare = stage.Clerk();
            bare.Look.Model = null;
            bare.Animation.Ask(new Act("talk_a", ActKind.Once));
            bare.Animation.Ask(new Act("talk_b", ActKind.Once, false));
            bare.Animation.Ask(new Act("amb_b", ActKind.Loop, false));
            stage.Pass(0.1f);
            Assert.That(bare.Animation.Finished, Is.EqualTo(2));
            Assert.That(bare.Animation.Asked, Has.Count.EqualTo(1));
        }

        [Test]
        public void OneWithoutAKindIsNoTrouble()
        {
            stage.Level.Add(new System.Collections.Generic.Dictionary<string, string>());
            Assert.DoesNotThrow(() => stage.Pass(0.3f));
        }

        [Test]
        public void AnotherModelDoesTheSameFromItsFirstFrame()
        {
            Entity clerk = stage.Clerk();
            stage.Models.Add("models/robe.mda", new MadeUpSequences(("walk_a", 4), ("talk_a", 12), ("amb_a", 8)));
            clerk.Animation.Ask(new Act("talk_a", ActKind.Loop));
            stage.Pass(0.55f);
            clerk.Look.Model = "models/robe.mda!RED";
            stage.Pass(0.04f);
            Assert.That(stage.NameOf(clerk), Is.EqualTo("talk_a"));
            Assert.That(stage.PlaceIn(clerk), Is.LessThan(1f).Or.GreaterThan(11f));
            stage.Pass(0.5f);
            Assert.That(stage.PlaceIn(clerk), Is.EqualTo(4.7f).Within(1.2f));
        }

        [Test]
        public void AnotherLookOfTheSameModelChangesNothing()
        {
            Entity clerk = stage.Clerk();
            clerk.Animation.Ask(new Act("talk_a", ActKind.Loop));
            stage.Pass(0.4f);
            float before = stage.PlaceIn(clerk);
            clerk.Look.Model = MadeUpStage.CLERK + "!RED";
            stage.Pass(0.1f);
            Assert.That(stage.PlaceIn(clerk), Is.EqualTo(before + 1f).Within(0.3f));
        }

        [Test]
        public void AModelIsAskedForWhenItIsNew()
        {
            Entity clerk = stage.Clerk();
            stage.Pass(0.1f);
            int before = stage.Models.Asked;
            stage.Pass(1f);
            Assert.That(stage.Models.Asked, Is.EqualTo(before), "the model has not changed");
            clerk.Look.Model = null;
            stage.Pass(0.1f);
            clerk.Look.Model = MadeUpStage.CLERK;
            clerk.PutAt(new Vector3(1f, 0f, 0f), Vector3.Zero);
            stage.Pass(0.3f);
            Assert.That(stage.NameOf(clerk), Is.EqualTo("amb_a"));
        }
    }
}

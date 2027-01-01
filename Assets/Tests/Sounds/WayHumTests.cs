using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// What is heard of the hum of something on its way when a shut door divides it from the ear for a time. The game
    /// tells of such a hum only once, and ends it only by what the thing is heard with next.
    /// </summary>
    public sealed class WayHumTests
    {
        // On the other side of the border.
        private static readonly Vector3 BEYOND = new Vector3(1100f, 0f, 0f);

        private SoundStage stage;
        private Entity lift;

        [SetUp]
        public void SetUp()
        {
            stage = new SoundStage();
            stage.Store.Lasts("begin", 0.5f);
            stage.Store.Lasts("end", 0.5f);
            lift = stage.Add("func_train", BEYOND, "noise", "begin;hiss;end", "attenuation", "-1");
        }

        [Test]
        public void OneThatWasHeardIsNotHeardAgainOnTheSameWay()
        {
            lift.Hum = "hiss";
            stage.Tick();
            stage.Pass(0.3f, () => Assert.That(stage.Names, Is.EqualTo("hiss")));

            Shut();
            Assert.That(stage.Names, Is.Empty);
            Open();
            stage.Pass(0.5f, () => Assert.That(stage.Names, Is.Empty));

            lift.Hum = null;
            stage.Frame(0.02f);
            lift.Hum = "hiss";
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.EqualTo("hiss"), "on its next way");
        }

        [Test]
        public void OneThatWaitedBehindTheSettingOutIsNotHeardAgainEither()
        {
            stage.Sounds.Play(new SoundCue("begin", lift));
            lift.Hum = "hiss";
            stage.Tick();
            Assert.That(stage.Names, Is.EqualTo("begin"));

            Shut();
            Open();
            stage.Pass(1f, () => Assert.That(stage.Names, Is.Empty));
        }

        // As with a door that turns round: its record says the same in every frame.
        [Test]
        public void OneThatWasShutOffIsHeardAgainWhenItSetsOutAnewWithTheSame()
        {
            lift.Hum = "hiss";
            stage.Tick();
            Shut();
            Open();
            Assert.That(stage.Names, Is.Empty);

            stage.Sounds.Play(new SoundCue("begin", lift));
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.EqualTo("begin"));
            stage.Pass(0.6f);
            Assert.That(stage.Names, Is.EqualTo("hiss"));
        }

        [Test]
        public void OneThatNobodyCouldHearIsHeardWhenTheWayIsOver()
        {
            Shut();
            stage.Sounds.Play(new SoundCue("begin", lift));
            lift.Hum = "hiss";
            stage.Pass(1f);
            lift.Hum = null;
            stage.Sounds.Play(new SoundCue("end", lift));
            stage.Pass(1f, () => Assert.That(stage.Names, Is.Empty));

            Open();
            Assert.That(stage.Names, Is.EqualTo("end"), "of what it was heard with only the last is left");
            stage.Pass(0.6f);
            stage.Pass(1f, () => Assert.That(stage.Names, Is.EqualTo("hiss"), "it stands, and hums"));

            Shut();
            Open();
            stage.Pass(0.5f, () => Assert.That(stage.Names, Is.Empty));
        }

        [Test]
        public void WithTheMendOneThatNobodyCouldHearIsOverWithTheWay()
        {
            stage.Choices.MendsMissingSounds = true;
            Shut();
            stage.Sounds.Play(new SoundCue("begin", lift));
            lift.Hum = "hiss";
            stage.Pass(1f);
            lift.Hum = null;
            stage.Sounds.Play(new SoundCue("end", lift));
            stage.Pass(1f);

            Open();
            Assert.That(stage.Names, Is.EqualTo("end"));
            stage.Pass(0.6f);
            stage.Pass(1f, () => Assert.That(stage.Names, Is.Empty, "it stands"));
        }

        [Test]
        public void WithTheMendOneIsStillHeardFromTheMiddleOfTheWayOn()
        {
            stage.Choices.MendsMissingSounds = true;
            Shut();
            lift.Hum = "hiss";
            stage.Pass(1f);

            Open();
            stage.Pass(0.5f, () => Assert.That(stage.Names, Is.EqualTo("hiss")));

            lift.Hum = null;
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.Empty);
        }

        [Test]
        public void SettingOutAgainEndsOneThatIsLate()
        {
            Shut();
            lift.Hum = "hiss";
            stage.Pass(0.3f);
            lift.Hum = null;
            stage.Pass(0.3f);
            Open();
            HeardSound late = stage.Only;
            Assert.That(late.Sound.Name, Is.EqualTo("hiss"));

            stage.Sounds.Play(new SoundCue("begin", lift));
            lift.Hum = "hiss";
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.EqualTo("begin"));
            stage.Pass(0.6f);
            Assert.That(stage.Only.Sound.Name, Is.EqualTo("hiss"));
            Assert.That(stage.Only, Is.Not.SameAs(late));
        }

        [Test]
        public void WhatSomebodyIsHeardWithFromTheBeginningBeginsAgainEachTime()
        {
            Entity mutant = stage.Add("monster", BEYOND, "noise", "growl", "attenuation", "-1");
            mutant.Hum = "growl";
            stage.Tick();
            Assert.That(stage.Names, Is.EqualTo("growl"));
            Shut();
            Assert.That(stage.Names, Is.Empty);
            Open();
            Assert.That(stage.Only.At, Is.Zero);
        }

        private void Open()
        {
            stage.Level.OpenPassages.Add(TwoAreas.PASSAGE);
            stage.Tick();
        }

        private void Shut()
        {
            stage.Level.OpenPassages.Remove(TwoAreas.PASSAGE);
            stage.Tick();
        }
    }
}

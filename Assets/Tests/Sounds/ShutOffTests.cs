using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Sounds;

namespace Overdue.Tests
{
    /// <summary>What is heard of those whom a shut door divides from the ear.</summary>
    public sealed class ShutOffTests
    {
        // On the other side of the border.
        private static readonly Vector3 BEYOND = new Vector3(1100f, 0f, 0f);

        private SoundStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new SoundStage();
            stage.Store.Lasts("begin", 0.5f);
            stage.Store.Lasts("end", 0.5f);
            Shut();
        }

        [Test]
        public void AHumIsHeardOnlyWhileThePassageIsOpen()
        {
            stage.Add("target_speaker", BEYOND, "attenuation", "-1").Hum = "drip";
            stage.Pass(0.5f, () => Assert.That(stage.Names, Is.Empty));

            Open();
            stage.Tick();
            HeardSound first = stage.Only;
            Assert.That(first.At, Is.Zero, "it begins");
            stage.Pass(0.3f);

            Shut();
            stage.Tick();
            stage.Pass(0.5f, () => Assert.That(stage.Names, Is.Empty));

            Open();
            stage.Tick();
            Assert.That(stage.Only.At, Is.Zero, "it begins again");
            Assert.That(stage.Only, Is.Not.SameAs(first));
        }

        [Test]
        public void WhoGoesToTheOtherSideHearsWhatIsThere()
        {
            stage.Add("func_train", Vector3.Zero).Hum = "hiss";
            stage.Add("func_train", BEYOND).Hum = "grind";
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.EqualTo("hiss"));

            stage.Ear = BEYOND;
            stage.Tick();
            Assert.That(stage.Names, Is.EqualTo("grind"));
        }

        [Test]
        public void ASoundThatIsCutOffDoesNotComeBack()
        {
            Open();
            Entity lift = stage.Add("func_train", BEYOND);
            int begin = stage.Sounds.Play(new SoundCue("begin", lift));
            stage.Pass(0.2f);
            Assert.That(stage.Names, Is.EqualTo("begin"));

            Shut();
            stage.Tick();
            Assert.That(stage.Sounds.IsHeard(begin), Is.False);

            Open();
            stage.Tick();
            stage.Pass(0.2f, () => Assert.That(stage.Names, Is.Empty));
        }

        [Test]
        public void OfWhatWasMissedTheLastIsHeardAsThePassageOpens()
        {
            Entity lift = stage.Add("func_train", BEYOND);
            int begin = stage.Sounds.Play(new SoundCue("begin", lift));
            lift.Hum = "hiss";
            stage.Pass(2f, () => Assert.That(stage.Names, Is.Empty));
            Assert.That(stage.Sounds.IsHeard(begin), "it has not ended, though nobody hears it");
            lift.Hum = null;
            stage.Sounds.Play(new SoundCue("end", lift));
            stage.Pass(2f, () => Assert.That(stage.Names, Is.Empty));

            Open();
            stage.Tick();
            Assert.That(stage.Only.Sound.Name, Is.EqualTo("end"));
            Assert.That(stage.Only.At, Is.Zero);
            stage.Pass(0.7f);
            Assert.That(stage.Names, Is.Empty);
        }

        [Test]
        public void AnotherSoundDoesNotTakeThePlaceOfOneThatIsHeard()
        {
            Open();
            Entity actor = stage.Add("character", BEYOND);
            stage.Sounds.Play(new SoundCue("begin", actor, 1f, 0f, 1));
            stage.Frame(0.02f);
            stage.Sounds.Play(new SoundCue("end", actor, 1f, 0f, 2));
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.EqualTo("begin end"));
        }

        [Test]
        public void WhatASceneHasSomebodyDoIsShutOffToo()
        {
            Entity actor = stage.Add("character", BEYOND);
            stage.Sounds.Play(new SoundCue("motor", actor, 1f, 0f, 2, true));
            stage.Pass(0.5f, () => Assert.That(stage.Names, Is.Empty));
            Open();
            stage.Tick();
            Assert.That(stage.Names, Is.EqualTo("motor"));
        }

        // The game keeps only the last to tell of, whether that is still heard or not.
        [TestCase("motor", true, "motor")]
        [TestCase("begin", false, "")]
        [TestCase("", false, "")]
        public void OfAllThatSomebodyWasHeardWithOnlyTheLastComesBack(string last, bool isLooped, string expected)
        {
            Open();
            Entity actor = stage.Add("character", BEYOND);
            stage.Sounds.Play(new SoundCue("drip", actor, 1f, 0f, 2, true));
            stage.Pass(0.2f);
            stage.Sounds.Play(new SoundCue(last, actor, 1f, 0f, 1, isLooped));
            stage.Pass(1f);
            Assert.That(stage.CountOf("drip"), Is.EqualTo(1), "it goes on beside the other");

            Shut();
            stage.Tick();
            Open();
            stage.Tick();
            Assert.That(stage.Names, Is.EqualTo(expected));
        }

        [Test]
        public void ALoopThatWasAskedForAgainIsTheLast()
        {
            Open();
            Entity actor = stage.Add("character", BEYOND);
            var drip = new SoundCue("drip", actor, 1f, 0f, 2, true);
            stage.Sounds.Play(drip);
            stage.Tick();
            stage.Sounds.Play(new SoundCue("motor", actor, 1f, 0f, 1, true));
            stage.Tick();
            stage.Sounds.Play(drip);
            stage.Tick();
            Assert.That(stage.Names, Is.EqualTo("drip motor"));

            Shut();
            stage.Tick();
            Open();
            stage.Tick();
            Assert.That(stage.Names, Is.EqualTo("drip"));
        }

        // The game tells of it as it was asked for, and nothing can be changed of what is shut off.
        [Test]
        public void ALoopComesBackWithItsOwnVolumeAndAsHighAsItWasRecorded()
        {
            Open();
            Entity actor = stage.Add("character", BEYOND);
            int motor = stage.Sounds.Play(new SoundCue("motor", actor, 1f, 0f, 2, true));
            stage.Frame(0.02f);
            stage.Sounds.Fade(motor, 1f, 0f, 0f);
            stage.Sounds.Bend(motor, 2f, 2f, 0f);
            stage.Frame(0.02f);
            Assert.That((stage.Only.Loudness, stage.Only.Rate), Is.EqualTo((0f, 2f)));

            Shut();
            stage.Tick();
            stage.Sounds.Fade(motor, 0.5f, 0.5f, 0f);
            stage.Sounds.Bend(motor, 2f, 2f, 0f);
            Open();
            stage.Tick();
            Assert.That((stage.Only.Loudness, stage.Only.Rate), Is.EqualTo((1f, 1f)));
        }

        [Test]
        public void LettingEndWhatIsNotLoopedDoesNothing()
        {
            Entity actor = stage.Add("character", BEYOND);
            int begin = stage.Sounds.Play(new SoundCue("begin", actor, 1f, 0f, 1));
            stage.Sounds.LetEnd(begin);
            stage.Frame(0.02f);
            Assert.That(stage.Sounds.IsHeard(begin), Is.True);
        }

        // As a level comes in, the eye is still where it was in the one before.
        [Test]
        public void NothingAtAPlaceIsJudgedBeforeSomebodyHasLookedAtTheLevel()
        {
            Entity cook = stage.Add("character", BEYOND);
            stage.Sounds.Play(new SoundCue("begin", cook, 1f, 1f));
            stage.Sounds.Play(new SoundCue("motor", cook, 1f, 1f, 2, true));
            stage.Sounds.Play(SoundCue.Everywhere("click"));
            stage.Sounds.Frame(new Eye(new Vector3(-9000f, 0f, 0f), Vector3.Zero, 90f), Halt.Nothing, false);
            Assert.That(stage.Names, Is.EqualTo("click"));

            stage.Ear = BEYOND;
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.EqualTo("begin click motor"));
            Assert.That(stage.Of("begin").At, Is.Zero);
        }

        [Test]
        public void OtherSoundsAreHeardThroughAShutPassage()
        {
            Entity somebody = stage.Add("character", BEYOND);
            stage.Sounds.Play(new SoundCue("cry", somebody, 1f, 0f));
            stage.Sounds.Play(new SoundCue("bang", BEYOND, 1f, 0f));
            stage.Sounds.Play(SoundCue.Everywhere("click"));
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.EqualTo("bang click cry"));
        }

        [Test]
        public void TheLeaderIsHeardWhereverTheEarIs()
        {
            Entity leader = stage.AddLeader();
            leader.PutAt(BEYOND, Vector3.Zero);
            stage.Sounds.Play(new SoundCue("cry", leader, 1f, 0f, 1));
            stage.Frame(0.02f);
            Assert.That(stage.CountOf("cry"), Is.EqualTo(1));
        }

        [Test]
        public void WhatIsTakenAwayWhileNobodyHearsItIsNotHeardAsThePassageOpens()
        {
            Entity actor = stage.Add("character", BEYOND);
            int motor = stage.Sounds.Play(new SoundCue("motor", actor, 1f, 0f, 2, true));
            stage.Frame(0.02f);
            stage.Sounds.End(motor, 3f);
            stage.Frame(0.02f);
            Assert.That(stage.Sounds.IsHeard(motor), Is.False);

            Open();
            stage.Tick();
            Assert.That(stage.Names, Is.Empty);
        }

        // So a scene knows that the next one on the channel need not wait for this one.
        [Test]
        public void OneThatNobodyHasHeardSaysSoAndGivesWayToTheNextOnItsChannel()
        {
            Entity actor = stage.Add("character", BEYOND);
            int first = stage.Sounds.Play(new SoundCue("begin", actor, 1f, 0f, 1));
            Assert.That(stage.Sounds.IsUnheard(first), Is.True, "no frame has had it yet");
            stage.Frame(0.02f);
            Assert.That(stage.Sounds.IsUnheard(first), Is.True, "it waits for the passage");

            int second = stage.Sounds.Play(new SoundCue("end", actor, 1f, 0f, 1));
            stage.Frame(0.02f);
            Assert.That(stage.Sounds.IsHeard(first), Is.False);

            Open();
            stage.Tick();
            Assert.That(stage.Sounds.IsUnheard(second), Is.False);
            Assert.That(stage.Names, Is.EqualTo("end"));
        }

        [Test]
        public void WhoIsGoneIsNotWaitedFor()
        {
            Entity lift = stage.Add("func_train", BEYOND);
            int begin = stage.Sounds.Play(new SoundCue("begin", lift));
            stage.Frame(0.02f);
            stage.Level.Remove(lift);
            stage.Frame(0.02f);
            Assert.That(stage.Sounds.IsHeard(begin), Is.False);
        }

        [TestCase(0f, 100f, 0f, true)]
        [TestCase(-99.5f, 100f, 0f, true)]
        [TestCase(-98f, 100f, 0f, false)]
        [TestCase(-50f, 50f, 0f, false)]
        [TestCase(-50f, 50f, 45f, false)]
        [TestCase(-50f, 99.5f, 90f, true)]
        public void WhoStandsInBothAreasIsHeard(float lowest, float highest, float yaw, bool isHeard)
        {
            // A door that is turned reaches to all sides as far as to one.
            Entity door = stage.Add("func_door", BEYOND);
            door.PutAt(BEYOND, new Vector3(0f, yaw, 0f));
            door.Look.Body = 3;
            door.Lowest = new Vector3(lowest == 0f ? -101f : lowest, -10f, -10f);
            door.Highest = new Vector3(10f, highest, 10f);
            door.Hum = "hiss";
            stage.Frame(0.02f);
            Assert.That(stage.CountOf("hiss"), Is.EqualTo(isHeard ? 1 : 0));
        }

        [Test]
        public void TheMapIsOnlyAskedWhenSomethingHasChanged()
        {
            Entity train = stage.Add("func_train", BEYOND);
            train.Hum = "hiss";
            stage.Frame(0.02f);
            int before = stage.Areas.Asked;
            stage.Ear = new Vector3(50f, 0f, 0f);
            stage.Pass(1f);
            Assert.That(stage.Areas.Asked, Is.EqualTo(before), "while the ear stays on its side");

            train.PutAt(Vector3.Zero, Vector3.Zero);
            stage.Frame(0.02f);
            Assert.That(stage.Areas.Asked, Is.EqualTo(before + 1), "the train has come over");
            Assert.That(stage.Names, Is.EqualTo("hiss"));

            Open();
            stage.Tick();
            Assert.That(stage.Areas.Asked, Is.EqualTo(before + 2), "the passage was opened");
        }

        private void Open() => stage.Level.OpenPassages.Add(TwoAreas.PASSAGE);

        private void Shut() => stage.Level.OpenPassages.Remove(TwoAreas.PASSAGE);
    }
}

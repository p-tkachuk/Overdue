using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// Who is heard only while he is in sight of the ear, in a map where one side cannot be seen from the other and the
    /// passage between them is open.
    /// </summary>
    public sealed class OutOfSightTests
    {
        // On the other side of the border.
        private static readonly Vector3 BEYOND = new Vector3(1100f, 0f, 0f);

        private SoundStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new SoundStage();
            stage.Store.Lasts("bell", 0.5f);
            stage.Areas.HidesTheOtherSide = true;
        }

        // With both flags it is heard once, and nobody switches it.
        [TestCase(null, true)]
        [TestCase("0", true)]
        [TestCase("1", false)]
        [TestCase("2", false)]
        [TestCase("3", true)]
        [TestCase("5", false)]
        public void ASpeakerThatIsSwitchedIsHeardOnlyInSight(string flags, bool isHeard)
        {
            string[] words = flags == null ? new string[0] : new[] { "spawnflags", flags };
            stage.Add("target_speaker", BEYOND, words).Hum = "drip";
            stage.Frame(0.02f);
            Assert.That(stage.CountOf("drip"), Is.EqualTo(isHeard ? 1 : 0));

            stage.Ear = BEYOND;
            stage.Tick();
            Assert.That(stage.CountOf("drip"), Is.EqualTo(1), "on its side");
        }

        // The game finds out once a tick who is heard, from where the ear is then.
        [Test]
        public void WhereTheEarGoesCountsFromTheNextTickOn()
        {
            stage.Add("target_speaker", BEYOND, "spawnflags", "1").Hum = "drip";
            stage.Tick();
            stage.Ear = BEYOND;
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.Empty);
            stage.Pass(0.1f);
            Assert.That(stage.Names, Is.EqualTo("drip"));
        }

        [Test]
        public void ItBeginsAnewEachTimeItComesIntoSight()
        {
            stage.Add("target_speaker", BEYOND, "spawnflags", "1").Hum = "drip";
            stage.Pass(0.5f, () => Assert.That(stage.Names, Is.Empty));

            stage.Areas.HidesTheOtherSide = false;
            stage.Tick();
            HeardSound first = stage.Only;
            Assert.That(first.At, Is.Zero);
            stage.Pass(0.3f);

            stage.Areas.HidesTheOtherSide = true;
            stage.Tick();
            stage.Pass(0.5f, () => Assert.That(stage.Names, Is.Empty));

            stage.Areas.HidesTheOtherSide = false;
            stage.Tick();
            Assert.That(stage.Only.At, Is.Zero);
            Assert.That(stage.Only, Is.Not.SameAs(first));
        }

        [Test]
        public void OfWhatItWasToBeHeardWithUnseenTheLastIsHeardThen()
        {
            Entity speaker = stage.Add("target_speaker", BEYOND, "spawnflags", "1");
            stage.Sounds.Play(new SoundCue("bang", speaker));
            stage.Pass(1f, () => Assert.That(stage.Names, Is.Empty));
            stage.Sounds.Play(new SoundCue("bell", speaker));
            stage.Pass(1f, () => Assert.That(stage.Names, Is.Empty));

            stage.Areas.HidesTheOtherSide = false;
            stage.Tick();
            Assert.That(stage.Names, Is.EqualTo("bell"));
        }

        [TestCase(false, "attenuation", "1")]
        [TestCase(true, "attenuation", "-1")]
        [TestCase(true, "attenuation", "0.005")]
        [TestCase(false, "min", "1000", "max", "3999")]
        [TestCase(true, "min", "1000", "max", "4000")]
        [TestCase(true, "min", "1000", "max", "4000", "force_2d", "1")]
        [TestCase(false, "min", "1000", "max", "2000", "force_2d", "1")]
        public void WhatIsTheSameEverywhereOrGoesVeryFarIsHeardUnseen(bool isHeard, params string[] words)
        {
            stage.Add("target_speaker", BEYOND, words.Append("spawnflags").Append("1").ToArray()).Hum = "drip";
            stage.Frame(0.02f);
            Assert.That(stage.CountOf("drip"), Is.EqualTo(isHeard ? 1 : 0));
        }

        // The game gives it the first flag as it sets out, and takes it away as it halts.
        [TestCase("0", false, true)]
        [TestCase("0", true, false)]
        [TestCase("1", false, true)]
        [TestCase("1", true, false)]
        [TestCase("2", false, false)]
        [TestCase("2", true, false)]
        public void ATrainIsHeardOnlyInSightWhileItIsOn(string flags, bool isOn, bool isHeard)
        {
            Entity train = stage.Add("func_train", BEYOND, "spawnflags", flags, "attenuation", "1");
            train.Mover = new Motion { IsOn = isOn };
            train.Hum = "hiss";
            stage.Frame(0.02f);
            Assert.That(stage.CountOf("hiss"), Is.EqualTo(isHeard ? 1 : 0));

            train.Mover.IsOn = !isOn;
            stage.Tick();
            Assert.That(stage.CountOf("hiss"), Is.EqualTo(flags != "2" && isOn ? 1 : 0), "it was switched");
        }

        [Test]
        public void ALiftThatWasCalledIsHeardArrivingOnlyInSight()
        {
            Entity lift = stage.Add("func_train", BEYOND, "noise", "begin;hiss;bell", "attenuation", "1");
            lift.Mover = new Motion { StaysOn = true };
            stage.Sounds.Play(new SoundCue("bell", lift));
            stage.Pass(1f, () => Assert.That(stage.Names, Is.Empty));

            stage.Areas.HidesTheOtherSide = false;
            stage.Tick();
            Assert.That(stage.Names, Is.EqualTo("bell"));
        }

        [Test]
        public void ATrainWithoutWordsIsTheSameEverywhereAndSoHeardUnseen()
        {
            Entity train = stage.Add("func_train", BEYOND);
            train.Mover = new Motion { IsOn = true };
            train.Hum = "hiss";
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.EqualTo("hiss"));
        }

        [TestCase("func_door_rotating", "0", true)]
        [TestCase("func_door_rotating", "1", false)]
        [TestCase("func_door_rotating", "2", false)]
        [TestCase("func_door_rotating", "4", true)]
        [TestCase("character", "2", false)]
        public void EverybodyElseGoesByWhatTheMapGaveHim(string name, string flags, bool isHeard)
        {
            Entity door = stage.Add(name, BEYOND, "spawnflags", flags, "attenuation", "1", "noise", "bell;hiss;end");
            door.Mover = new Motion { IsOn = !isHeard };
            door.Hum = "hiss";
            stage.Sounds.Play(new SoundCue("bell", door));
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.EqualTo(isHeard ? "bell" : string.Empty));
        }

        [TestCase(1f, false)]
        [TestCase(0f, true)]
        public void WhatASceneHasSomebodyDoGoesByItsOwnReach(float reach, bool isHeard)
        {
            Entity actor = stage.Add("character", BEYOND, "spawnflags", "1");
            stage.Sounds.Play(new SoundCue("bell", actor, 1f, reach, 1));
            stage.Frame(0.02f);
            Assert.That(stage.CountOf("bell"), Is.EqualTo(isHeard ? 1 : 0));
        }

        [Test]
        public void OtherSoundsAndTheLeaderAreHeardUnseen()
        {
            Entity speaker = stage.Add("target_speaker", BEYOND, "spawnflags", "1");
            stage.Sounds.Play(new SoundCue("cry", speaker, 1f, 1f));
            stage.Sounds.Play(new SoundCue("bang", BEYOND, 1f, 1f));
            var kind = new EntityKind("clerk", Nature.Member);
            Entity leader = stage.Add("character_clerk", kind, BEYOND, "spawnflags", "1");
            stage.Level.Leader = leader;
            stage.Sounds.Play(new SoundCue("bell", leader, 1f, 1f, 1));
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.EqualTo("bang bell cry"));
        }

        [Test]
        public void AShutPassageShutsOffWhoIsInSightToo()
        {
            stage.Areas.HidesTheOtherSide = false;
            stage.Level.OpenPassages.Remove(TwoAreas.PASSAGE);
            stage.Tick();
            stage.Add("target_speaker", BEYOND, "spawnflags", "1").Hum = "drip";
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.Empty);
        }
    }
}

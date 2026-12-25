using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>How the leader is heard walking.</summary>
    public sealed class SoundStepTests
    {
        private const string FOLDER = "player/footsteps/wk_";

        private SoundStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new SoundStage();
            stage.Settings.Set("cl_footsteps", "1");
            stage.WriteFloors(
                "#alphatest", "yard/gravel", "#snow", "yard\\both", "yard/white", "#wood", "house/Plank", "yard/both",
                "#water", "yard/pond", "yard/both", "#alphabanner", "yard/odd");
        }

        [Test]
        public void EachFootIsHeardOnceInARound()
        {
            stage.AddLeader();
            Assert.That(Begun(0.1f), Is.EqualTo(1), "one foot");
            Assert.That(Begun(0.3f), Is.Zero);
            Assert.That(Begun(0.49f), Is.Zero);
            Assert.That(Begun(0.51f), Is.EqualTo(1), "the other foot");
            Assert.That(Begun(0.9f), Is.Zero);
            Assert.That(Begun(0.05f), Is.EqualTo(1), "the first one again");
        }

        [Test]
        public void ATapIsNotAStepEachTime()
        {
            stage.AddLeader();
            Assert.That(Begun(0.1f), Is.EqualTo(1));
            Assert.That(Begun(null), Is.Zero);
            Assert.That(Begun(0f), Is.Zero, "it is the other foot's turn");
            Assert.That(Begun(null), Is.Zero);
            Assert.That(Begun(0.2f), Is.Zero);
            Assert.That(Begun(0.6f), Is.EqualTo(1));
            Assert.That(Begun(null), Is.Zero);
            Assert.That(Begun(0f), Is.EqualTo(1));
        }

        [Test]
        public void WhoTakesTheLeadGoesOnWithTheOtherFoot()
        {
            stage.AddLeader();
            Assert.That(Begun(0.1f), Is.EqualTo(1));
            stage.AddLeader("character_rho");
            Assert.That(Begun(0.2f), Is.Zero);
            Assert.That(Begun(0.6f), Is.EqualTo(1));
        }

        [TestCase("textures/house/plank", "wood")]
        [TestCase("textures/yard/white", "snow")]
        [TestCase("textures/yard/both", "wood")]
        [TestCase("textures/yard/pond", "water")]
        [TestCase("textures/yard/gravel", "default")]
        [TestCase("textures/yard/odd", "default")]
        [TestCase("textures/yard/unknown", "default")]
        public void TheFloorIsHeard(string picture, string kind)
        {
            stage.AddLeader();
            stage.Space.AddFloor(0f, picture);
            Assert.That(KindOfAStep(), Is.EqualTo(kind));
        }

        [Test]
        public void OfSeveralSectionsTheFirstInTheOrderCounts()
        {
            string[] kinds =
                "wood metal stone carpet ice snow hollow puddle gravel leaves grass sand water".Split();
            for (int first = 0; first < kinds.Length; first++)
            {
                // The table has them the other way round.
                stage = new SoundStage();
                stage.Settings.Set("cl_footsteps", "1");
                stage.WriteFloors(
                    kinds.Skip(first).Reverse().SelectMany(kind => new[] { "#" + kind, "a/b" }).ToArray());
                stage.AddLeader();
                stage.Space.AddFloor(0f, "textures/a/b");
                Assert.That(KindOfAStep(), Is.EqualTo(kinds[first]));
            }
        }

        [TestCase(-7.5f, "wood")]
        [TestCase(-8.5f, "default")]
        public void TheFloorIsCloseBelow(float height, string kind)
        {
            stage.AddLeader();
            stage.Space.AddFloor(height, "textures/house/plank");
            Assert.That(KindOfAStep(), Is.EqualTo(kind));
        }

        [Test]
        public void HisBoxStandsOnIt()
        {
            Entity leader = stage.AddLeader();
            stage.Space.AddFloor(0f, "textures/house/plank", 10f);
            Assert.That(KindOfAStep(), Is.EqualTo("wood"), "he stands over its edge");
            leader.PutAt(new Vector3(-10f, 0f, 0f), Vector3.Zero);
            stage.Space.AddFloor(-2f, "textures/yard/white");
            Assert.That(KindOfAStep(), Is.EqualTo("snow"), "beside it");
        }

        [TestCase(Matter.Solid, "wood")]
        [TestCase(Matter.Window, "wood")]
        [TestCase(Matter.PlayerFence, "wood")]
        [TestCase(Matter.CharacterFence, "default")]
        [TestCase(Matter.Water, "default")]
        public void OnlySomeMatterHoldsHim(Matter matter, string kind)
        {
            stage.AddLeader();
            stage.Space.AddFloor(0f, "textures/house/plank", matter: matter);
            Assert.That(KindOfAStep(), Is.EqualTo(kind));
        }

        [Test]
        public void ALiftIsAFloorAndHeHimselfIsNone()
        {
            Entity leader = stage.AddLeader();
            Entity lift = stage.Add("func_plat", Vector3.Zero);
            stage.Space.AddFloor(-1f, "textures/yard/white");
            stage.Space.AddFloor(0f, "textures/house/plank", owner: lift);
            stage.Space.AddFloor(-0.5f, "textures/yard/pond", owner: leader);
            Assert.That(KindOfAStep(), Is.EqualTo("wood"));
        }

        [Test]
        public void AnInvisibleFloorSoundsAsTheOneBefore()
        {
            Entity leader = stage.AddLeader();
            stage.Space.AddFloor(0f, "textures/house/plank", -1000f, 0f);
            stage.Space.AddFloor(0f, null, 0f, 1000f, Matter.PlayerFence);
            leader.PutAt(new Vector3(-100f, 0f, 0f), Vector3.Zero);
            Begun(null);
            leader.PutAt(new Vector3(100f, 0f, 0f), Vector3.Zero);
            Assert.That(KindOfAStep(), Is.EqualTo("wood"), "he was on it, though no foot came down there");
            stage.Space.Clear();
            Assert.That(KindOfAStep(), Is.EqualTo("wood"), "without any ground");
            stage.Space.AddFloor(0f, "textures/yard/unknown");
            Assert.That(KindOfAStep(), Is.EqualTo("default"));
        }

        [Test]
        public void AnotherLevelBeginsWithoutAFloor()
        {
            stage.AddLeader();
            stage.Space.AddFloor(0f, "textures/house/plank");
            Assert.That(KindOfAStep(), Is.EqualTo("wood"));
            stage.Sounds.Leave();
            stage.BeginLevel();
            stage.AddLeader();
            Assert.That(KindOfAStep(), Is.EqualTo("default"));
        }

        [TestCase("character_grumpos", "grumpos")]
        [TestCase("character_paco", "paco")]
        [TestCase("Character_Stiletto_Anyos", "stiletto")]
        [TestCase("character_rho", "rho")]
        [TestCase("character_boots", "default")]
        [TestCase("monster_paco", "default")]
        public void SomeHaveStepsOfTheirOwn(string name, string kind)
        {
            stage.AddLeader(name);
            Assert.That(KindOfAStep(), Is.EqualTo(kind));
            stage.Space.AddFloor(0f, "textures/house/plank");
            Assert.That(KindOfAStep(), Is.EqualTo("wood"), "a floor counts more");
        }

        [Test]
        public void OneRecordingIsRare()
        {
            stage.AddLeader();
            var counts = new int[4];
            for (int step = 0; step < 3000; step++)
            {
                counts[NumberOfAStep()]++;
            }

            Assert.That(counts[0], Is.Zero);
            Assert.That(counts[3], Is.InRange(230, 370), "one in ten");
            Assert.That(counts[1], Is.InRange(1230, 1470));
            Assert.That(counts[2], Is.InRange(1230, 1470));
        }

        [Test]
        public void AStepIsHeardFromTheLeader()
        {
            Entity leader = stage.AddLeader();
            leader.PutAt(new Vector3(343.75f, 0f, -32f), Vector3.Zero);
            Begun(0.1f);
            SoundStage.AssertNear(stage.Only.Place, new Vector3(343.75f, 0f, 0f));
            Assert.That(stage.Only.Loudness, Is.EqualTo(0.2f).Within(SoundStage.NEARLY));
            Assert.That(stage.Only.IsLooped, Is.False);
            stage.Settings.Set("msound_ambientvolume", "0.5");
            stage.Frame(0.1f);
            Assert.That(stage.Only.Loudness, Is.EqualTo(0.1f).Within(SoundStage.NEARLY));
        }

        [Test]
        public void WhoIsOnlyNamedLikeThemSteps()
        {
            stage.AddLeader("character_pal_old");
            stage.Space.AddFloor(0f, "textures/house/bare");
            stage.Walk.Share = 0.1f;
            stage.Frame(0.1f);
            Assert.That(stage.Only.IsLooped, Is.False);
            Assert.That(stage.Only.Sound.Name, Does.StartWith($"{FOLDER}pal_0"));
        }

        [TestCase("character_pal", "pal")]
        [TestCase("character_democratus", "democratus")]
        public void SomeRollAlong(string name, string kind)
        {
            stage.AddLeader(name);
            stage.Space.AddFloor(0f, "textures/house/plank");
            stage.Walk.Share = 0.1f;
            stage.Frame(0.1f);
            HeardSound roll = stage.Only;
            Assert.That(roll.Sound.Name, Is.EqualTo($"{FOLDER}{kind}_01.wav"));
            Assert.That(roll.IsLooped);
            Assert.That(roll.Loudness, Is.EqualTo(0.4f).Within(SoundStage.NEARLY));
            stage.Walk.Share = 0.7f;
            stage.Pass(2f);
            Assert.That(stage.Only, Is.SameAs(roll));
            stage.Walk.Share = null;
            stage.Frame(0.1f);
            Assert.That(stage.Names, Is.Empty);
            stage.Walk.Share = 0.2f;
            stage.Frame(0.1f);
            Assert.That(stage.CountOf($"{FOLDER}{kind}_01.wav"), Is.EqualTo(1));
            stage.AddLeader();
            stage.Frame(0.1f);
            Assert.That(stage.CountOf($"{FOLDER}{kind}_01.wav"), Is.Zero, "another one leads");
        }

        [Test]
        public void StepsCanBeSwitchedOff()
        {
            stage.AddLeader();
            stage.Settings.Set("cl_footsteps", "0");
            Assert.That(Begun(0.1f), Is.Zero);
            Assert.That(Begun(0.6f), Is.Zero);
            stage.AddLeader("character_pal");
            Assert.That(Begun(0.1f), Is.Zero);
            stage.Settings.Set("cl_footsteps", "1");
            Assert.That(Begun(0.6f), Is.EqualTo(1));
            stage.Settings.Set("cl_footsteps", "0");
            stage.Frame(0.1f);
            Assert.That(stage.Names, Is.Empty);
        }

        [Test]
        public void WithoutALeaderOrATableNothingBreaks()
        {
            stage.Walk.Share = 0.1f;
            stage.Frame(0.1f);
            Assert.That(stage.Names, Is.Empty);
            stage.Disk.Files.Clear();
            stage = new SoundStage();
            stage.Settings.Set("cl_footsteps", "1");
            stage.AddLeader();
            stage.Space.AddFloor(0f, "textures/house/plank");
            Assert.That(KindOfAStep(), Is.EqualTo("default"));
        }

        // How many sounds a frame of a tick begins with the leader so far in his round; null when he stands.
        private int Begun(float? share)
        {
            stage.Walk.Share = share;
            stage.Frame(0.1f);
            return stage.Heard.Sounds.Count(sound => sound.At == 0f);
        }

        private string KindOfAStep() => Step().Kind;

        private int NumberOfAStep() => Step().Number;

        // The next step that is heard, whichever foot it is, when nothing else is.
        private (string Kind, int Number) Step()
        {
            stage.Sounds.EndAll();
            var names = new List<string>();
            foreach (float share in new[] { 0.1f, 0.6f })
            {
                stage.Walk.Share = share;
                stage.Frame(0.1f);
                names.AddRange(stage.Heard.Sounds.Select(sound => sound.Sound.Name));
                if (names.Count > 0)
                {
                    break;
                }
            }

            stage.Sounds.EndAll();
            Assert.That(names, Has.Count.EqualTo(1), "steps");
            Assert.That(names[0], Does.StartWith(FOLDER).And.EndWith(".wav"));
            string[] parts = names[0].Substring(FOLDER.Length, names[0].Length - FOLDER.Length - 4).Split('_');
            return (parts[0], int.Parse(parts[1]));
        }
    }
}

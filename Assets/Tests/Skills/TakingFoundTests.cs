using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Parties;

namespace Overdue.Tests
{
    /// <summary>Section 4: what the party gets, and what is seen and heard of it.</summary>
    public class TakingFoundTests
    {
        private const string SOUND = "sound player/player_getitem.wav";

        private static readonly Vector3 PLACE = new Vector3(10f, 60f, 90f);

        private SkillStage stage;

        [SetUp]
        public void SetUp() => stage = new SkillStage();

        [Test]
        public void AThingIsNamedInTheMiddleOfTheScreen()
        {
            stage.Grab(stage.AddThing("old ring", PLACE), 6);
            Assert.That((stage.Screen, stage.Said.Contains(SOUND)), Is.EqualTo(("", false)));

            stage.Tick(3);
            Assert.That(stage.Screen, Is.EqualTo("Found Old Ring at 271 452"));
            Assert.That(stage.Said.Count(line => line == SOUND), Is.EqualTo(1));
        }

        [Test]
        public void AChestGivesOneDrawingAndShowsTheOther()
        {
            stage.Variables.Set("anox_game_difficulty", 3);
            stage.Drops.Next.Enqueue(new Drop(30, new[] { new DroppedThings("Salve") }));
            stage.Drops.Next.Enqueue(new Drop(5, new[] { new DroppedThings("Cell", 3), new DroppedThings("Bangle") }));

            stage.Grab(stage.AddChest(PLACE), 7);

            Assert.That(stage.Drops.Asked, Is.EqualTo(("Iron Box", 3.0)));
            Assert.That(stage.Said, Is.EquivalentTo(new[] { "give 35 of money", "give 1 Salve", "send", SOUND }));
            Assert.That(stage.Screen.Split(", "), Is.EquivalentTo(new[]
            {
                "35 bucks at 292 452", "3 x Cell at 292 438", "Bangle at 299 424", "Found: at 299 410",
            }));
        }

        [Test]
        public void AChestWithMoneyAloneSaysNoMoreThanThat()
        {
            stage.Drops.Next.Enqueue(new Drop(0));
            stage.Drops.Next.Enqueue(new Drop(5));

            stage.Grab(stage.AddChest(PLACE), 7);

            Assert.That(stage.Screen, Is.EqualTo("5 bucks at 296 452"));
        }

        [Test]
        public void AnEmptyChestOpensInSilence()
        {
            Entity chest = stage.AddChest(PLACE);
            stage.Grab(chest, 7);

            Assert.That((chest.IsEmpty, stage.Screen, stage.Said.Contains(SOUND)), Is.EqualTo((true, "", false)));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ABugGoesIntoTheBoxAsItIs(bool isCaught)
        {
            stage.Bugs.AreCaught = isCaught;
            stage.Grab(stage.AddThing("red mite", PLACE, "count", "7.0000"), 7);

            Assert.That(stage.Said, Is.EqualTo(new[] { "catch Red Mite with 7, spread 0", "send", SOUND }));
            Assert.That(stage.Screen, Does.StartWith("Found Red Mite at "));
        }

        [Test]
        public void TheLinesStayForFiveSecondsOfTheGame()
        {
            stage.Grab(stage.AddThing("Old Ring", PLACE), 7);
            stage.Frames(4.8f);
            stage.StillFrame(60f);
            Assert.That(stage.Screen, Is.Not.Empty);

            stage.Frames(0.4f);
            Assert.That(stage.Screen, Is.Empty);
        }

        [Test]
        public void NewLinesTakeThePlaceOfThoseBefore()
        {
            stage.Grab(stage.AddThing("Old Ring", PLACE), 20);
            stage.Frames(3f);
            stage.Grab(stage.AddThing("Red Mite", PLACE), 7);
            Assert.That(stage.Screen, Is.EqualTo("Found Red Mite at 271 452"));

            stage.Frames(4f);
            Assert.That(stage.Screen, Is.Not.Empty);
        }

        [Test]
        public void WithoutTheFontNothingIsWritten()
        {
            stage.Painter.HasFont = false;
            stage.Grab(stage.AddThing("Old Ring", PLACE), 7);

            Assert.That(stage.Screen, Is.Empty);
        }
    }
}

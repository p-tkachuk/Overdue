using System.Linq;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>The line of help. What passes is written on top of it, in "_anox10" at 6, 464.</summary>
    [TestFixture]
    public sealed class BattleNewsTests
    {
        private const string STANDS = "line _anox10 FFFFFF ";
        private const string HELPS = "line _anox10 FFFF00 ";
        private const string PASSES = "line; _anox10 6,464 FFFFFF ";
        private PlaqueStage stage;

        [SetUp]
        public void SetUp() => stage = new PlaqueStage();

        [Test]
        public void WithoutAnythingTheLineIsEmpty() => Assert.That(Line(), Is.EqualTo("line"));

        [Test]
        public void ThePlaceOfWhatPassesGoesByTheFont()
        {
            Tell("Hit", "Missed");

            Assert.That(stage.Paint().Last(), Is.EqualTo("_anox10 6,464 FFFFFF Hit"));
        }

        [Test]
        public void EachOnePassesInASecondAndTheLastStays()
        {
            Tell("Hit", "Missed", "Fallen");
            Assert.That(Line(), Is.EqualTo(PASSES + "Hit"));

            Wait(0.9f);
            Assert.That(Line(), Is.EqualTo(PASSES + "Hit"));
            Wait(0.2f);
            Assert.That(Line(), Is.EqualTo(PASSES + "Missed"));
            Wait(0.9f);
            Assert.That(Line(), Is.EqualTo(PASSES + "Missed"));
            Wait(0.2f);
            Assert.That(Line(), Is.EqualTo(STANDS + "Fallen"));
            Wait(30f);
            Assert.That(Line(), Is.EqualTo(STANDS + "Fallen"));
        }

        [Test]
        public void WhatStandsPassesWhenAnotherComes()
        {
            Tell("Hit");
            Wait(5f);
            Tell("Missed");

            Assert.That(Line(), Is.EqualTo(PASSES + "Hit"));
            Wait(1.1f);
            Assert.That(Line(), Is.EqualTo(STANDS + "Missed"));
        }

        [Test]
        public void WhatStandsIsNotSaidAgain()
        {
            Tell("Hit");
            Tell("Hit");
            Wait(1.1f);
            Tell("Hit");

            Assert.That(Line(), Is.EqualTo(STANDS + "Hit"));
        }

        [Test]
        public void BehindOneThatPassesTheSameIsSaidTwice()
        {
            Tell("Hit", "Missed");
            Tell("Missed");
            Wait(1.1f);
            Assert.That(Line(), Is.EqualTo(PASSES + "Missed"));

            Wait(1.1f);
            Assert.That(Line(), Is.EqualTo(STANDS + "Missed"));
        }

        [Test]
        public void OnlyTheNextOneIsLookedAtForTheSame()
        {
            Tell("Hit", "Missed", "Missed", "Hit");
            Assert.That(Line(), Is.EqualTo(PASSES + "Hit"));
            Wait(1.1f);
            Assert.That(Line(), Is.EqualTo(PASSES + "Missed"));
            Wait(1.1f);
            Assert.That(Line(), Is.EqualTo(STANDS + "Missed"));
        }

        [Test]
        public void HelpHoldsTheNewsBack()
        {
            Tell("Hit");
            stage.Choice.Help = "Choose";
            Tell("Missed", "Fallen");
            Assert.That(Line(), Is.EqualTo(HELPS + "Choose"));
            Wait(9f);
            Assert.That(Line(), Is.EqualTo(HELPS + "Choose"));

            stage.Choice.Help = string.Empty;
            Wait(0f);
            Assert.That(Line(), Is.EqualTo(PASSES + "Hit"));
            Wait(1.1f);
            Assert.That(Line(), Is.EqualTo(PASSES + "Missed"));
        }

        [Test]
        public void TheSameAsTheNextOneIsDroppedBehindAHelpToo()
        {
            stage.Choice.Help = "Choose";
            Tell("Hit");
            Tell("Hit");
            stage.Choice.Help = string.Empty;
            Wait(0f);

            Assert.That(Line(), Is.EqualTo(STANDS + "Hit"));
        }

        [Test]
        public void WhatPassesAlreadyIsWrittenOverTheHelp()
        {
            Tell("Hit", "Missed");
            stage.Choice.Help = "Choose";
            Wait(0.5f);
            Assert.That(Line(), Is.EqualTo(HELPS + "Choose; _anox10 6,464 FFFFFF Hit"));

            Wait(0.6f);
            Assert.That(Line(), Is.EqualTo(HELPS + "Choose"));
        }

        [Test]
        public void TheRealTimeCounts()
        {
            Tell("Hit", "Missed");
            stage.Frame(1.1f, isStill: true);

            Assert.That(Line(), Is.EqualTo(STANDS + "Missed"));
        }

        [Test]
        public void ANewBeginningDropsWhatWaitsAndLetsWhatPassesGoOn()
        {
            Tell("Hit", "Missed");
            stage.Battle.News.Enqueue("Fallen");
            stage.Begin();
            Wait(0.5f);
            Assert.That(stage.Battle.News, Is.Empty);
            Assert.That(Line(), Is.EqualTo(PASSES + "Hit"));

            Tell("Missed");
            Wait(0.6f);
            Assert.That(Line(), Is.EqualTo(STANDS + "Missed"));
            stage.Begin();
            Tell("Missed", "Fled");
            Assert.That(Line(), Is.EqualTo(PASSES + "Missed"));
        }

        [Test]
        public void WhatPassesOutlivesTheBattleForTheRestOfItsSecond()
        {
            Tell("Hit", "Missed");
            stage.Battle.Phase = Phase.Closing;
            Wait(0.5f);
            Assert.That(stage.Paint(), Is.EqualTo(new[] { "_anox10 6,464 FFFFFF Hit" }));

            Wait(0.6f);
            Assert.That(stage.Paint(), Is.Empty);
        }

        [Test]
        public void ItsSecondEndsInTheClosingWithoutAFrameToo()
        {
            Tell("Hit", "Missed");
            stage.Battle.Phase = Phase.Closing;

            Assert.That(stage.PaintAlone(0.5f), Is.EqualTo(new[] { "_anox10 6,464 FFFFFF Hit" }));
            Assert.That(stage.PaintAlone(0.6f), Is.Empty);
        }

        [Test]
        public void ALongTextIsCut()
        {
            Tell(new string('a', 254) + "b");
            Assert.That(Line(), Is.EqualTo(STANDS + new string('a', 254)));

            Tell(new string('a', 254) + "b", new string('c', 253));
            Wait(1.1f);
            Assert.That(Line(), Is.EqualTo(STANDS + new string('c', 253)));
        }

        // The line and what is on it, but for the numbers of health.
        private string Line() =>
            string.Join("; ", stage.Paint().SkipWhile(one => one != "choice").Skip(1));

        private void Tell(params string[] news)
        {
            foreach (string one in news)
            {
                stage.Battle.News.Enqueue(one);
            }

            stage.Frame();
        }

        private void Wait(float seconds) => stage.Frame(seconds);
    }
}

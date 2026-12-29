using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Screens;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>The sign of a new goal, and the lines that tell of a new level.</summary>
    [TestFixture]
    public sealed class SignTests
    {
        private const float STEP = 1f / 60f;
        private const string ALERT = "alert", RISEN = "player/level_up";

        private PageOrders orders;
        private PagePainter painter;
        private PageMachine machine;
        private Clock clock;
        private Holds holds;
        private Story story;
        private bool isAnswerWanted;
        private ISigns signs;

        [SetUp]
        public void SetUp()
        {
            (orders, painter, machine) = (new PageOrders(), new PagePainter(), new PageMachine());
            (clock, holds, story, isAnswerWanted) = (new Clock(), new Holds(), new Story(), false);
            signs = new Signs(orders, painter, new PageTexts(), machine, clock, holds, () => isAnswerWanted);
            signs.Begin(story);
        }

        [Test]
        public void WithoutNewsThereIsNothing()
        {
            Pass(1);

            Assert.That(Painted, Is.Empty);
            Assert.That(machine.Heard(), Is.Empty);
        }

        [Test]
        public void ANewGoalIsAtTheRightSideOfTheWindowAndANewLevelIsNot()
        {
            orders.HasNews = true;
            Pass(1);
            var painted = new List<Cutout>();
            signs.Paint(painted);
            Assert.That(painted.Select(one => one.Sides), Is.EqualTo(new[] { WindowSides.Right }));
        }

        [Test]
        public void ANewGoalComesAndGoes()
        {
            orders.HasNews = true;
            Pass(1);
            Assert.That(Painted, Is.EqualTo("graphics/fatgoalicon 608,416 size own (255 255 255 alpha 0.04)"));
            Assert.That(machine.Heard(), Is.EqualTo(ALERT));

            Assert.That(AlphaAfter(9), Is.EqualTo("0.40"));
            Assert.That(AlphaAfter(14), Is.EqualTo("0.96"));
            Assert.That(AlphaAfter(2), Is.EqualTo("1"));
            Assert.That(AlphaAfter(26), Is.EqualTo("0.75"));
            Assert.That(AlphaAfter(70), Is.EqualTo("0.05"));
            Pass(6);
            Assert.That(Painted, Is.Empty);
            Assert.That(machine.Heard(), Is.Empty, "it was heard once");
        }

        [Test]
        public void ItGoesByTheTimeThatReallyPasses()
        {
            orders.HasNews = true;
            clock.Advance(0.5f, true, true);
            signs.Frame();

            Assert.That(Painted, Does.Contain("alpha 0.97"));
        }

        [Test]
        public void NewsWhileItIsThereChangesNothing()
        {
            orders.HasNews = true;
            Pass(52);
            orders.HasNews = true;
            Assert.That(AlphaAfter(25), Is.EqualTo("0.50"));

            Pass(60);
            Assert.That(Painted, Is.Empty);
            machine.Heard();
            orders.HasNews = true;
            Pass(1);
            Assert.That(Painted, Does.Contain("alpha 0.04"), "and then it comes anew");
            Assert.That(machine.Heard(), Is.EqualTo(ALERT));
        }

        [TestCase("an answer")]
        [TestCase("a number")]
        [TestCase("Battle")]
        [TestCase("Scene")]
        [TestCase("Menu")]
        [TestCase("Tool")]
        public void ItWaits(string why)
        {
            Hinder(why, true);
            orders.HasNews = true;
            Pass(30);
            Assert.That((Painted, machine.Heard()), Is.EqualTo((string.Empty, string.Empty)));
            Assert.That(orders.HasNews, Is.False);

            Hinder(why, false);
            Pass(10);
            Assert.That(Painted, Does.Contain("alpha 0.40"));
            Assert.That(machine.Heard(), Is.EqualTo(ALERT));

            Hinder(why, true);
            Pass(30);
            Assert.That(Painted, Is.Empty);
            Hinder(why, false);
            Pass(5);
            Assert.That(Painted, Does.Contain("alpha 0.60"), "it goes on where it was");
            Assert.That(machine.Heard(), Is.Empty);
        }

        [Test]
        public void ItDoesNotWaitForATalkNorForAnotherNumber()
        {
            holds.Take(Holder.Talk, Things.Leader);
            holds.Take(Holder.Scene, Things.View);
            story.Variables.Set("anox_interface_active", 2);
            orders.HasNews = true;

            Pass(1);

            Assert.That(Painted, Is.Not.Empty);
        }

        [Test]
        public void ANewLevelIsToldOf()
        {
            Member bo = Add("Bo", 3, 4), cy = Add("Cy", 5, 5);

            Pass(1);
            Assert.That(Painted, Is.EqualTo(
                "messagenarrow 200,440: GainedLevel(Bo) (0 255 102)\nmessagenarrow 200,440: GainedLevel(Bo)"));
            Assert.That(machine.Heard(), Is.EqualTo(RISEN));
            Assert.That((bo.ToldLevel, cy.ToldLevel), Is.EqualTo((4, 5)));

            Pass(30);
            Assert.That(Painted, Is.EqualTo(
                "messagenarrow 200,440: GainedLevel(Bo) (0 255 102 alpha 0.94)\n"
                + "messagenarrow 200,440: GainedLevel(Bo) (255 255 255 alpha 0.50)"));
            Assert.That(machine.Heard(), Is.Empty);

            Pass(31);
            Assert.That(Painted, Is.EqualTo("messagenarrow 200,440: GainedLevel(Bo) (0 255 102 alpha 0.87)"));
            Pass(7 * 60 - 3);
            Assert.That(Painted, Does.Contain("alpha 0.00"));
            Pass(3);
            Assert.That(Painted, Is.Empty);
        }

        [Test]
        public void ALineStandsAboveOneThatIsNotOld()
        {
            Member bo = Add("Bo", 1, 2), ann = Add("Ann", 1, 5);
            Pass(1);
            Assert.That(Tops, Is.EqualTo("440 440 428 428"));
            Assert.That(machine.Heard(), Is.EqualTo($"{RISEN} {RISEN}"));

            // Eight seconds are those between two of them, not those since the first.
            Pass(7 * 60);
            bo.Level = 3;
            Pass(1);
            Assert.That(Tops, Is.EqualTo("440 428 416 416"));

            Pass(7 * 60);
            ann.Level = 6;
            Pass(1);
            Assert.That(Tops, Is.EqualTo("416 404 404"));

            Pass(8 * 60 + 1);
            bo.Level = 4;
            Pass(1);
            Assert.That(Tops, Is.EqualTo("440 440"));
        }

        [Test]
        public void TheLinesGoOnWhileTheGameStandsStill()
        {
            Member bo = Add("Bo", 1, 2);
            Pass(1);
            Pass(30, isStill: true);
            Assert.That(Painted, Does.Contain("alpha 0.94").And.Contains("alpha 0.50"));

            // A menu was open: nobody asked for a frame.
            clock.Advance(8f, true, true);
            bo.Level = 3;
            Pass(1);
            Assert.That(Tops, Is.EqualTo("440 440"), "the first line is gone, and the second does not stand above it");
        }

        [Test]
        public void ALowerLevelIsOnlyHeard()
        {
            Member bo = Add("Bo", 4, 3);

            Pass(1);

            Assert.That((Painted, machine.Heard(), bo.ToldLevel), Is.EqualTo((string.Empty, RISEN, 3)));
            Add("Ann", 1, 2);
            Pass(1);
            Assert.That(Tops, Is.EqualTo("440 440"), "it was no line");
        }

        [Test]
        public void OfThoseWhoWaitNothingIsSaid()
        {
            var dan = new Member("Dan") { ToldLevel = 1, Level = 2 };
            story.Party.Others.Add(dan);

            Pass(1);

            Assert.That((Painted, machine.Heard(), dan.ToldLevel), Is.EqualTo((string.Empty, string.Empty, 2)));
        }

        [Test]
        public void InABattleNobodyIsToldOfALevel()
        {
            Member bo = Add("Bo", 1, 2);
            var dan = new Member("Dan") { ToldLevel = 1, Level = 2 };
            story.Party.Others.Add(dan);
            holds.Take(Holder.Battle, Things.Leader);
            Pass(1);
            Assert.That((Painted, machine.Heard()), Is.EqualTo((string.Empty, string.Empty)));
            Assert.That((bo.ToldLevel, dan.ToldLevel), Is.EqualTo((1, 1)));

            holds.LetGo(Holder.Battle, Things.Leader);
            holds.Take(Holder.Scene, Things.Leader);
            isAnswerWanted = true;
            Pass(1);
            Assert.That(Tops, Is.EqualTo("440 440"), "in a scene and in a dialog he is");
        }

        [Test]
        public void ALineThatIsThereGoesOnInABattle()
        {
            Add("Bo", 1, 2);
            Pass(1);

            holds.Take(Holder.Battle, Things.Leader);
            Pass(30);

            Assert.That(Painted, Does.Contain("alpha 0.94").And.Contains("alpha 0.50"));
        }

        [Test]
        public void TheGoalLiesUnderTheLines()
        {
            Add("Bo", 1, 2);
            orders.HasNews = true;

            Pass(1);

            Assert.That(Painted.Split('\n').Select(one => one.Split(' ')[0]), Is.EqualTo(new[]
            {
                "graphics/fatgoalicon", "messagenarrow", "messagenarrow",
            }));
        }

        [Test]
        public void AnotherStoryBeginsWithNothing()
        {
            Add("Bo", 1, 2);
            orders.HasNews = true;
            Pass(1);

            story = new Story();
            signs.Begin(story);
            Assert.That(Painted, Is.Empty);
            Pass(1);
            Assert.That(Painted, Is.Empty);

            Add("Ann", 1, 2);
            Pass(1);
            Assert.That(Tops, Is.EqualTo("440 440"), "the line of the story before does not count");
        }

        [Test]
        public void WithoutTheFontNothingIsWritten()
        {
            painter.HasFonts = false;
            Add("Bo", 1, 2);

            Pass(1);

            Assert.That((Painted, machine.Heard()), Is.EqualTo((string.Empty, RISEN)));
        }

        // What is painted now, a line for each thing.
        private string Painted => string.Join("\n", painter.Read(signs.Paint));

        // The tops of the lines, from the first that is painted to the last.
        private string Tops => string.Join(
            " ", painter.Read(signs.Paint).Where(one => one.StartsWith("messagenarrow 200,"))
                .Select(one => one.Substring("messagenarrow 200,".Length, 3)));

        private void Pass(int frames, bool isStill = false)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                clock.Advance(STEP, isStill, isStill);
                signs.Frame();
            }
        }

        private string AlphaAfter(int frames)
        {
            Pass(frames);
            string all = Painted;
            int at = all.IndexOf("alpha ", StringComparison.Ordinal);
            return at < 0 ? all.Length == 0 ? "gone" : "1" : all.Substring(at + 6).TrimEnd(')');
        }

        private Member Add(string name, int told, int level)
        {
            var member = new Member(name) { ToldLevel = told, Level = level };
            story.Party.Members.Add(member);
            return member;
        }

        private void Hinder(string why, bool isSo)
        {
            if (why == "an answer")
            {
                isAnswerWanted = isSo;
            }
            else if (why == "a number")
            {
                story.Variables.Set("anox_interface_active", isSo ? 1 : 0);
            }
            else if (isSo)
            {
                holds.Take((Holder)Enum.Parse(typeof(Holder), why), Things.Leader);
            }
            else
            {
                holds.LetGo((Holder)Enum.Parse(typeof(Holder), why), Things.Leader);
            }
        }
    }
}

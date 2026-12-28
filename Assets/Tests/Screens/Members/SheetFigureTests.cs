using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The box with the sixteen rows, while nothing is compared.</summary>
    [TestFixture]
    public sealed class SheetFigureTests
    {
        private const string GRADES = SheetStage.GRADES;

        private SheetStage stage;

        [SetUp]
        public void SetUp() => stage = new SheetStage();

        [Test]
        public void AllOfIt()
        {
            string[] figures = stage.Show(SheetStage.FullAda()).Figures;

            Assert.That(figures, Is.EqualTo(new[]
            {
                "fill 355,160 size 275,290 (1 1 1)",
                "panel 355,160 size 275,290 EquipLevel[Ada|4]",
                "bar 455,167: 270 of 900 mark 270 ByValue, LevelUp (160 160 160), Missing",
                "bar 455,188: 60.5 of 80 mark 60.5 ByShare, Health (160 160 160), Both",
                "bar 455,204: 35 of 80 mark 35 (0 48 0, 0 160 0, 0 255 0), Nrg (160 160 160), Both",
                "bar 455,204: 35 of 80 from 15 (0 48 0, 0 160 0, 0 255 0), no frame, lines",
                "bar 455,204: 30 of 80 mark 60 (0 32 0, 0 64 0, 0 160 0), no frame",
                "bar 455,241: 10 of 100 mark 10 ByValue, Might (255 0 0), " + GRADES,
                "bar 455,257: 21 of 100 mark 21 ByValue, Agility (128 128 255), " + GRADES,
                "bar 455,273: 42 of 100 mark 42 ByValue, Wisdom (0 255 0), " + GRADES,
                "bar 455,294: 21 of 100 mark 10 ByValue, Beefiness (255 0 0), " + GRADES,
                "bar 455,310: 17 of 100 mark 15 ByValue, Beat (255 0 255), " + GRADES,
                "bar 455,326: 22 of 100 mark 21 ByValue, Speed (128 128 255), " + GRADES,
                "bar 455,342: 18 of 100 mark 31 ByValue, BeatBlock (0 192 192), " + GRADES,
                "bar 455,358: 49 of 100 mark 42 ByValue, MysBeat (0 128 0), " + GRADES,
                "bar 455,374: 50 of 100 mark 26 ByValue, MysBlock (255 255 0), " + GRADES,
                "bar 455,395: 45 of 100 mark 45 ByValue, Weapon (160 160 160), " + GRADES,
                "bar 455,416: 45 of 100 mark 45 ByValue, MysPower (160 160 160), " + GRADES,
                "bar 455,432: 45 of 100 mark 45 ByValue, MysAffinity (160 160 160), " + GRADES,
            }));
        }

        [Test]
        public void WithNothingOn()
        {
            stage.Show(SheetStage.Ada());

            Assert.That(stage.Row("Nrg"), Is.EqualTo($"-1 of -1, Nrg {SheetStage.GREY}, Both --"));
            Assert.That(stage.OverNrg, Is.Empty);
            foreach (string title in new[] { "Weapon", "MysPower", "MysAffinity" })
            {
                Assert.That(stage.Row(title), Is.EqualTo($"-1 of 100, {title} {SheetStage.GREY}, Both --"));
            }
        }

        [TestCase(0.0, 0.0, "Beefiness Beat Speed BeatBlock MysBeat MysBlock Weapon MysPower MysAffinity")]
        [TestCase(1.0, 0.0, "MysBeat MysBlock MysPower MysAffinity")]
        [TestCase(0.0, 1.0, "Beefiness Beat Speed BeatBlock Weapon")]
        [TestCase(0.5, 0.5, "")]
        [TestCase(-1.0, -1.0, "Beefiness Beat Speed BeatBlock MysBeat MysBlock Weapon MysPower MysAffinity")]
        public void WhatThePlayerDoesNotKnowYet(double battle, double magic, string unknown)
        {
            stage.Story.Variables.Set(SheetStage.BATTLE, battle);
            stage.Story.Variables.Set(SheetStage.MAGIC, magic);

            stage.Show(SheetStage.FullAda());

            Assert.That(
                stage.Figures.Where(line => line.EndsWith(", unknown")).Select(TitleOf), Is.EqualTo(Names(unknown)));
        }

        [Test]
        public void TheBestWeaponCountsAsTheOneBelowIt()
        {
            stage.Show(SheetStage.Ada("wonder"));
            Assert.That(stage.Row("Weapon"), Does.StartWith("90 of 100 mark 90 "));
        }

        [Test]
        public void TheyFillUpInASecondThatReallyPasses()
        {
            stage.Sheets.Show(stage.Story, SheetStage.FullAda());
            AssertAllGrown(", grown 0");

            stage.Pass(0.25f);
            AssertAllGrown(", grown 0.25");

            stage.Pass(0.625f);
            AssertAllGrown(", grown 0.875");

            stage.Pass(0.125f);
            Assert.That(stage.Figures.Where(line => line.Contains("grown")), Is.Empty);
            Assert.That(stage.OverNrg, Has.Length.EqualTo(2));
        }

        [Test]
        public void TheyFillUpAnewWheneverSomebodyIsShown()
        {
            Member ada = SheetStage.FullAda();
            stage.Show(ada).Pass(5f);

            stage.Sheets.Show(stage.Story, ada);
            stage.Pass(0.5f);

            AssertAllGrown(", grown 0.5");
        }

        [Test]
        public void TheyGoWithTheRecords()
        {
            Member ada = SheetStage.FullAda();
            stage.Show(ada);

            (ada.Health, ada.Level) = (12f, 5);
            ada.Worn[1] = new Thing("spear");

            Assert.That(stage.Figures[1], Does.EndWith("EquipLevel[Ada|5]"));
            Assert.That(stage.Row("Health"), Does.StartWith("12 of 80 mark 12 "));
            Assert.That(stage.Row("Weapon"), Does.StartWith("90 of 100 mark 90 "));
        }

        [Test]
        public void AMeanIsCutOnlyBehindTheSum()
        {
            Member ada = SheetStage.FullAda();
            ada.Attributes = new Attributes(11f, 21f, 44f);
            stage.Show(ada);

            Assert.That(stage.Row("Beat"), Does.Contain(" mark 16 "));
            Assert.That(stage.Row("BeatBlock"), Does.Contain(" mark 32 "));
            Assert.That(stage.Row("MysBlock"), Does.Contain(" mark 27 "));
        }

        [Test]
        public void NobodyIsNotPainted()
        {
            Assert.That(stage.Figures, Is.Empty);

            stage.Show(SheetStage.FullAda()).Show(null);

            Assert.That(stage.Figures, Is.Empty);
        }

        private static string TitleOf(string line) => line.Split(new[] { ", " }, 0)[1].Split(' ')[0];

        private static string[] Names(string all) =>
            all.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        // The fifteen rows, and nothing over them.
        private void AssertAllGrown(string end)
        {
            string[] bars = stage.Figures.Where(line => line.StartsWith("bar ")).ToArray();
            Assert.That(bars, Has.Length.EqualTo(15));
            Assert.That(bars, Has.All.EndsWith(end));
        }
    }
}

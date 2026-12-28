using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Screens;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The page with the three sets of things that the player collects.</summary>
    [TestFixture]
    public sealed class CollectablesPageTests
    {
        private const string PHOTOS = "KNOW_TO_PHOTOGRAPH_RED_BIPIDRI", SYMBOLS = "KNOW_TO_PHOTOGRAPH_SIX_SYMBOLS";
        private const string TACOS = "KNOW_TO_COLLECT_TACOS";
        private const string CYAN = "(0 240 255)";

        private PagePainter painter;
        private PageDesk desk;
        private IMenuPage page;

        [SetUp]
        public void SetUp()
        {
            painter = new PagePainter();
            desk = new PageDesk();
            page = new CollectablesPage(painter, painter, new PageTexts());
        }

        [Test]
        public void WhatTheFrameAsks()
        {
            Open((PHOTOS, 1));

            Assert.That((page.Name, page.Help), Is.EqualTo(("Collectables", "ViewCollectableItemsYouveGathered")));
            Assert.That((page.HidesFoot, page.LetsPass, page.First, page.Last),
                Is.EqualTo((false, true, (Control)null, (Control)null)));
            Assert.That(page.MayLeave(false, () => { }), Is.True);
            Assert.That(page.Press("ENTER", HeldKeys.None), Is.False);
            Assert.That(painter.Read(page.PaintOver), Is.Empty);
        }

        [Test]
        public void ThreeAreasThatNobodySees()
        {
            Open();

            Assert.That(
                desk.Board.Controls.OrderBy(one => one.Y).Select(one => $"{one.X},{one.Y} {one.Width},{one.Height}"),
                Is.EqualTo(new[] { "170,40 470,97", "170,137 470,92", "170,229 470,138" }));
            Assert.That(desk.Board.Controls.All(one => one is PushButton && one.IsUnseen), Is.True);

            page.Hide();
            Assert.That(desk.Board.Controls, Is.Empty);
        }

        [Test]
        public void NobodyKeepsTheKeysOfAnArea()
        {
            Open();
            var other = new PushButton(10, 10);
            desk.Board.Add(other);
            desk.Board.WithKeys = other;
            page.Frame();
            Assert.That(desk.Board.WithKeys, Is.SameAs(other));

            foreach (int y in new[] { 40, 137, 229 })
            {
                desk.Board.WithKeys = desk.Board.At(170, y);
                page.Frame();
                Assert.That(desk.Board.WithKeys, Is.Null, $"the area at {y}");
            }
        }

        [TestCase(0, 0, 0, 0, "", "CollectedSoFar CollectedSoFar OldCollectiblesHelp")]
        [TestCase(1, 0, 0, 0, "photos", "RedBipidriCreditHelp CollectedSoFar OldCollectiblesHelp")]
        [TestCase(0, 1, 0, 0, "symbols", "CollectedSoFar SymbolCreditHelp OldCollectiblesHelp")]
        [TestCase(2, 0.5, 0, 0, "", "RedBipidriCreditHelp SymbolCreditHelp OldCollectiblesHelp")]
        [TestCase(0, 0, 0.5, 0, "tacos", "CollectedSoFar CollectedSoFar TacoHelp")]
        [TestCase(0, 0, 0, 1, "tacos", "CollectedSoFar CollectedSoFar OldCollectiblesHelp")]
        public void WhichSetsAreKnown(
            double photos, double symbols, double tacos, int held, string known, string help)
        {
            if (held > 0)
            {
                Carry("TACO", held);
            }

            Carry("Credit For Red Bipidri", 2);
            Carry("Credit For Anachronox Symbol", 2);
            Open((PHOTOS, photos), (SYMBOLS, symbols), (TACOS, tacos));

            string names = string.Join(" ", painter.Read(page.PaintUnder));
            var shown = new List<string>();
            shown.AddRange(names.Contains("TheRedBipidriPhotos") ? new[] { "photos" } : new string[0]);
            shown.AddRange(names.Contains("TheAnachronoxSymbols") ? new[] { "symbols" } : new string[0]);
            shown.AddRange(names.Contains("Tacos") ? new[] { "tacos" } : new string[0]);
            Assert.That(string.Join(" ", shown), Is.EqualTo(known));
            Assert.That(page.CanOpen, Is.EqualTo(known.Length > 0));
            Assert.That(
                string.Join(" ", new[] { 40, 137, 229 }.Select(y => desk.Board.At(170, y).Help)), Is.EqualTo(help));
        }

        [Test]
        public void ItIsAsTheMenuOpened()
        {
            Open((PHOTOS, 1));
            string[] before = painter.Read(page.PaintUnder);

            Carry("Credit For Red Bipidri", 3);
            desk.Story.Variables.Set(TACOS, 1);
            Assert.That(painter.Read(page.PaintUnder), Is.EqualTo(before));

            page.Hide();
            Open();
            Assert.That(painter.Read(page.PaintUnder).Count(one => one.Contains("_found")), Is.EqualTo(3));
        }

        [Test]
        public void SetsOfWhichNothingIsKnown()
        {
            Open();

            string[] painted = painter.Read(page.PaintUnder);

            Assert.That(painted.Take(3), Is.EqualTo(new[]
            {
                "fill 56,254 to 196,425 (1 1 1)", "panel 56,254 size 140,171 without title",
                $"_main12 in the middle of 59,254 size 134,171: CollectAllHint {CYAN}",
            }));
            Assert.That(painted.Skip(3).Where(one => !one.StartsWith("coll_")), Is.EqualTo(new[]
            {
                $"_main12 506,40: {new string('?', 19)} {CYAN}", "fill 280,58 to 621,60 (1 1 1 to 0 240 255)",
                $"_main12 500,137: {new string('?', 20)} {CYAN}", "fill 276,155 to 621,157 (1 1 1 to 0 240 255)",
                $"_main12 590,229: ????? {CYAN}", "fill 204,247 to 621,249 (1 1 1 to 0 240 255)",
            }));
            Assert.That(painted.Count(one => one.StartsWith("coll_")), Is.EqualTo(34));
            Assert.That(painted.Where(one => one.StartsWith("coll_")), Has.All.Contains("_notfound"));
        }

        [Test]
        public void WhatHeHasOfAnUnknownSetIsNotShown()
        {
            Carry("Credit For Red Bipidri", 3);

            Open((SYMBOLS, 1));

            Assert.That(painter.Read(page.PaintUnder), Has.None.Contains("_found"));
        }

        [Test]
        public void OnlyTheSpacesOfANameStay()
        {
            page = new CollectablesPage(painter, painter, new PageTexts { Always = "A 3-b, c" });

            Open();

            Assert.That(painter.Read(page.PaintUnder), Has.Some.EqualTo($"_main12 572,40: ? ???? ? {CYAN}"));
        }

        [Test]
        public void TheSetsAndWhatOfThemWasFound()
        {
            Carry("Credit For Red Bipidri", 7);
            Carry("Credit For Anachronox Symbol", 1);
            Carry("TACO", 12);
            Open((PHOTOS, 1), (SYMBOLS, 1));

            string[] painted = painter.Read(page.PaintUnder).Skip(3).ToArray();

            var wanted = new List<string>
            {
                $"_main12 506,40: TheRedBipidriPhotos {CYAN}", "fill 280,58 to 621,60 (1 1 1 to 0 240 255)",
            };
            wanted.AddRange(Row("bipidri", 281, 64, "38,58", 8, 7));
            wanted.Add($"_main12 500,137: TheAnachronoxSymbols {CYAN}");
            wanted.Add("fill 276,155 to 621,157 (1 1 1 to 0 240 255)");
            wanted.AddRange(Row("anox", 277, 161, "53,53", 6, 1));
            wanted.Add($"_main12 590,229: Tacos {CYAN}");
            wanted.Add("fill 204,247 to 621,249 (1 1 1 to 0 240 255)");
            wanted.AddRange(Row("taco", 205, 253, "37,47", 10, 10));
            wanted.AddRange(Row("taco", 205, 305, "37,47", 10, 2));
            Assert.That(painted, Is.EqualTo(wanted));
        }

        [Test]
        public void TheBoxTellsOfTheSetThatHePointsAt()
        {
            Carry("Credit For Red Bipidri", 3);
            Carry("TACO", 123);
            Open((PHOTOS, 1), (SYMBOLS, 1));

            Assert.That(Box(40), Is.EqualTo(new[]
            {
                $"_main12 in the middle of 56,254 size 140,48: TheRedBipidriPhotos {CYAN}",
                "coll_bipidri_found 107,324 size 38,58", $"_anox10 119,405: 3/8 {CYAN}",
            }));
            Assert.That(Box(137), Is.EqualTo(new[]
            {
                $"_main12 in the middle of 56,254 size 140,48: TheAnachronoxSymbols {CYAN}",
                "coll_anox_found 99,327 size 53,53", $"_anox10 119,405: 0/6 {CYAN}",
            }));
            Assert.That(Box(229), Is.EqualTo(new[]
            {
                $"_main12 in the middle of 56,254 size 140,48: Tacos {CYAN}",
                "coll_taco_found 107,330 size 37,47", $"_anox10 111,405: 123/20 {CYAN}",
            }));
            Assert.That(
                painter.Read(page.PaintUnder).Count(one => one.Contains("_taco_")), Is.EqualTo(1 + 20),
                "the box, and no more pictures than places");
        }

        [Test]
        public void TheBoxDoesNotTellOfAnUnknownSet()
        {
            Open((PHOTOS, 1));

            Assert.That(Box(229), Is.EqualTo(new[]
            {
                $"_main12 in the middle of 56,254 size 140,48: CollectThisThing {CYAN}",
                "coll_taco_notfound 107,330 size 37,47",
            }));
        }

        [Test]
        public void WithoutFontsOnlyThePicturesAreThere()
        {
            Open((PHOTOS, 1));
            desk.Board.PointedAt = desk.Board.At(170, 40);
            painter.HasFonts = false;

            string[] painted = painter.Read(page.PaintUnder);

            Assert.That(painted, Has.None.Contains("_main12").And.None.Contains("_anox10"));
            Assert.That(painted, Has.Length.EqualTo(2 + 1 + 3 + 34));
            Assert.That(painted, Has.Some.StartsWith("coll_bipidri_notfound 281,"));
        }

        [Test]
        public void TheBoxHasTheHintWhileHePointsAtSomethingElse()
        {
            Open((PHOTOS, 1));
            var other = new PushButton(10, 10);
            desk.Board.Add(other);
            desk.Board.PointedAt = other;

            Assert.That(painter.Read(page.PaintUnder)[2], Does.Contain("CollectAllHint"));
        }

        // What is painted in the box at the left, without its ground and its frame, while he points at an area.
        private string[] Box(int y)
        {
            desk.Board.PointedAt = desk.Board.At(170, y);
            return painter.Read(page.PaintUnder).Skip(2).TakeWhile(one => !one.StartsWith("_main12 506,40")).ToArray();
        }

        private static IEnumerable<string> Row(string set, int x, int y, string size, int count, int found)
        {
            int step = int.Parse(size.Split(',')[0]) + 5;
            return Enumerable.Range(0, count)
                .Select(at => $"coll_{set}_{(at < found ? "found" : "notfound")} {x + at * step},{y} size {size}");
        }

        private void Carry(string name, int count) => desk.Story.Party.Things.Add(new Thing(name) { Count = count });

        private void Open(params (string Variable, double Number)[] variables)
        {
            foreach ((string variable, double number) in variables)
            {
                desk.Story.Variables.Set(variable, number);
            }

            page.Open(desk);
            page.Show(0);
        }
    }
}

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Overdue.Files;

namespace Overdue.Tests
{
    /// <summary>Texts and tables of made-up programs: sections 5 to 7 of the spec.</summary>
    public sealed class GameTextsTests
    {
        // A program with something at known positions. The dots are any other bytes.
        private const string TOOL = "....Hello\0..%s has %d items\n\0.\u00C4rger\n\n\0..a\tb\nc\0.";
        private const string OTHER = "\u0001\u0002\u0003\u0004\u0005\u0006\u0007\u0008";

        private MadeUpCopy copy;

        [SetUp]
        public void MakeCopy()
        {
            copy = new MadeUpCopy();
            copy.Write("../tool.exe", TOOL);
            copy.Write("PLUGINS/Other.dll", OTHER);
        }

        [TearDown]
        public void DeleteCopy() => copy.Dispose();

        // ---- Texts

        [Test]
        public void ATextGoesFromItsPositionToTheFirstZero()
        {
            IGameTexts texts = Make("text greeting tool 4\ntext part tool 6");

            Assert.That(texts.Text("greeting"), Is.EqualTo("Hello"));
            Assert.That(texts.Text("part"), Is.EqualTo("llo"));
        }

        [Test]
        public void ItIsLatin1AndLineBreaksAtItsEndAreLeftOut()
        {
            IGameTexts texts = Make($"text anger tool {PositionOf("\u00C4")}\ntext lines tool {PositionOf("a\t")}");

            Assert.That(texts.Text("anger"), Is.EqualTo("\u00C4rger"));
            Assert.That(texts.Text("lines"), Is.EqualTo("a\tb\nc"));
        }

        [Test]
        public void ATextWithANumberOfLettersEndsAfterThemOrAtAZeroBefore()
        {
            IGameTexts texts = Make($"text piece tool 4 4\ntext whole tool 4 90\ntext name tool {PositionOf("%s")} 6");

            Assert.That(texts.Text("piece"), Is.EqualTo("Hell"));
            Assert.That(texts.Text("whole"), Is.EqualTo("Hello"));
            Assert.That(texts.Text("name", "Ann"), Is.EqualTo("Ann has"));

            copy.Write("../tool.exe", "no zero behind it");
            texts = Make("text piece tool 3 4\ntext over tool 3 90");
            Assert.That(texts.Text("piece"), Is.EqualTo("zero"));
            Assert.That(texts.Text("over"), Is.EqualTo("#over"));
        }

        [Test]
        public void ItCanBeAskedWhetherThereIsAText()
        {
            IGameTexts texts = Make("text greeting tool 4\ntext gone missing 0\ntext none tool 9\ntable numbers tool 4 4");

            Assert.That(texts.HasText("greeting"), Is.True);
            foreach (string name in new[] { "Greeting", "gone", "none", "numbers", "unknown" })
            {
                Assert.That(texts.HasText(name), Is.False, name);
            }
        }

        [Test]
        public void ValuesArePutIntoTheirPlaces()
        {
            IGameTexts texts = Make($"text items tool {PositionOf("%s")}");

            Assert.That(texts.Text("items", "Ann", 3), Is.EqualTo("Ann has 3 items"));
            Assert.That(texts.Text("items", "%d", 3), Is.EqualTo("%d has 3 items"));
            Assert.That(texts.Text("items", "Ann"), Is.EqualTo("Ann has  items"));
            Assert.That(texts.Text("items", "Ann", 3, 4), Is.EqualTo("Ann has 3 items"));
            Assert.That(texts.Text("items"), Is.EqualTo("%s has %d items"));
        }

        [TestCase("%d:%02d", "5:07")]
        [TestCase("%02d:%02d", "05:07")]
        [TestCase("%4d|%i", "   5|7")]
        [TestCase("%i%s", "57")]
        [TestCase("50% of %d", "50% of 5")]
        [TestCase("%", "%")]
        [TestCase("%x %d", "%x 5")]
        public void APlaceCanHaveALeastLengthAndOtherPercentSignsStay(string written, string expected)
        {
            copy.Write("../tool.exe", written + "\0");

            Assert.That(Make("text it tool 0").Text("it", 5, 7), Is.EqualTo(expected));
        }

        [TestCase("%s", "12.5")]
        [TestCase("%6s", "  12.5")]
        public void NumbersAreWrittenTheSameWayInEveryCountry(string written, string expected)
        {
            copy.Write("../tool.exe", written + "\0");
            CultureInfo before = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
            try
            {
                Assert.That(Make("text it tool 0").Text("it", 12.5f), Is.EqualTo(expected));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = before;
            }
        }

        [Test]
        public void ATextThatTheCopyDoesNotHaveIsAMarkWithItsName()
        {
            IGameTexts texts = Make("text gone missing 0\ntext behind tool FFFF\ntext none tool 9");

            foreach (string name in new[] { "unknown", "gone", "behind", "none" })
            {
                Assert.That(texts.Text(name), Is.EqualTo("#" + name));
                Assert.That(texts.Text(name, "Ann", 3), Is.EqualTo($"#{name}(Ann, 3)"));
            }
        }

        [TestCase("no zero behind it")]
        [TestCase("a \u0001 in it\0")]
        [TestCase("a \u001F in it\0")]
        [TestCase("\0")]
        public void WhatCannotBeATextIsAMarkToo(string written)
        {
            copy.Write("../tool.exe", written);

            Assert.That(Make("text it tool 0").Text("it"), Is.EqualTo("#it"));
        }

        [TestCase(1000, true)]
        [TestCase(1001, false)]
        public void ATextHasAtMostAThousandLetters(int length, bool isText)
        {
            string written = new string('x', length);
            copy.Write("../tool.exe", written + "\0");

            Assert.That(Make("text it tool 0").Text("it"), Is.EqualTo(isText ? written : "#it"));
        }

        // ---- Tables

        [Test]
        public void ATableIsTheBytesAtItsPosition()
        {
            IGameTexts texts = Make("table some other 2 3\ntable all other 0 8\ntable hello tool 4 5");

            Assert.That(texts.Table("some"), Is.EqualTo(new byte[] { 3, 4, 5 }));
            Assert.That(texts.Table("all"), Is.EqualTo(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }));
            Assert.That(texts.Table("hello"), Is.EqualTo(MadeUpCopy.Bytes("Hello")));
        }

        [Test]
        public void ATableThatTheCopyDoesNotHaveIsEmpty()
        {
            IGameTexts texts = Make("table gone missing 0 4\ntable over other 5 4\ntable behind other FFFFFF 4");

            foreach (string name in new[] { "unknown", "gone", "over", "behind" })
            {
                Assert.That(texts.Table(name), Is.Empty);
            }
        }

        // ---- The list

        [Test]
        public void TheListMayHaveRemarksEmptyLinesTabsAndEitherKindOfLineEnd()
        {
            string list = $"# a remark\r\n\r\nprogram\ttool  ../tool.exe {HashOf(TOOL)}\r\n  text  greeting\ttool   4  \r\n"
                + "   # another\n\ntable greeting tool 4 2";
            IGameTexts texts = new GameTexts(copy.Data, list);

            Assert.That(texts.Text("greeting"), Is.EqualTo("Hello"));
            Assert.That(texts.Table("greeting"), Is.EqualTo(MadeUpCopy.Bytes("He")));
        }

        [Test]
        public void NamesAreToldApartByCase()
        {
            IGameTexts texts = Make("text Word tool 4\ntext word tool 6");

            Assert.That((texts.Text("Word"), texts.Text("word")), Is.EqualTo(("Hello", "llo")));
            Assert.That(texts.Text("WORD"), Is.EqualTo("#WORD"));
        }

        [TestCase("word greeting tool 4")]
        [TestCase("text greeting tool")]
        [TestCase("text greeting tool 4 5 6")]
        [TestCase("text greeting tool 4 x")]
        [TestCase("text greeting tool xyz")]
        [TestCase("text greeting tool -4")]
        [TestCase("text greeting nobody 4")]
        [TestCase("text twice tool 6")]
        [TestCase("table numbers tool 4")]
        [TestCase("table numbers tool 4 1F")]
        [TestCase("table numbers tool 4 -1")]
        [TestCase("program tool ../again.exe 00")]
        [TestCase("program second ../second.exe")]
        public void AMistakeInTheListIsFoundAtOnceWithItsLine(string line)
        {
            var error = Assert.Throws<InvalidDataException>(
                () => new GameTexts(copy.Data, $"program tool ../tool.exe {HashOf(TOOL)}\n\ntext twice tool 4\n{line}"));
            Assert.That(error.Message, Does.Match(@"\b4\b"));
        }

        // ---- Other versions of the game

        [Test]
        public void TheSupportedVersionDiffersInNothing()
        {
            IGameTexts texts = new GameTexts(copy.Data,
                $"program tool ../tool.exe {HashOf(TOOL).ToUpperInvariant()}\nprogram other plugins/other.dll {HashOf(OTHER)}");

            Assert.That(texts.Differing, Is.Empty);
        }

        [Test]
        public void AnotherVersionIsNamedAndUsedAllTheSame()
        {
            IGameTexts texts = Make("text greeting tool 4");
            Assert.That(texts.Differing, Is.EqualTo(new[] { "none.dll" }));

            copy.Write("../tool.exe", TOOL.Replace("Hello", "Howdy"));
            texts = Make("text greeting tool 4");
            Assert.That(texts.Differing, Is.EqualTo(new[] { "tool.exe", "none.dll" }));
            Assert.That(texts.Text("greeting"), Is.EqualTo("Howdy"));
        }

        [Test]
        public void AFolderWithoutAnyOfThePrograms()
        {
            IGameTexts texts = new GameTexts(
                Path.Combine(copy.Data, "nowhere"), $"program tool ../../none/tool.exe {HashOf(TOOL)}\ntext greeting tool 4");

            Assert.That(texts.Differing, Is.EqualTo(new[] { "tool.exe" }));
            Assert.That(texts.Text("greeting"), Is.EqualTo("#greeting"));
        }

        [Test]
        public void ManyThreadsMayAskAtOnce()
        {
            IGameTexts texts = Make("text greeting tool 4\ntable some other 2 3");

            Parallel.For(0, 500, _ =>
            {
                Assert.That(texts.Text("greeting"), Is.EqualTo("Hello"));
                Assert.That(texts.Table("some"), Is.EqualTo(new byte[] { 3, 4, 5 }));
                Assert.That(texts.Differing.Count, Is.EqualTo(1));
            });
        }

        // ---- Helpers

        // The programs "tool" and "other", one that is missing, and these lines.
        private IGameTexts Make(string lines) => new GameTexts(copy.Data,
            $"program tool ../tool.exe {HashOf(TOOL)}\n"
            + $"program other PLUGINS/Other.dll {HashOf(OTHER)}\n"
            + $"program missing PLUGINS/none.dll {HashOf(OTHER)}\n" + lines);

        private static string PositionOf(string part) => TOOL.IndexOf(part, StringComparison.Ordinal).ToString("X");

        private static string HashOf(string content)
        {
            using SHA256 hasher = SHA256.Create();
            return string.Concat(hasher.ComputeHash(MadeUpCopy.Bytes(content)).Select(one => one.ToString("x2")));
        }
    }
}

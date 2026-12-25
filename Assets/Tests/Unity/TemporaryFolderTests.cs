using System;
using System.IO;
using NUnit.Framework;
using Overdue.App;

namespace Overdue.Tests
{
    public sealed class TemporaryFolderTests
    {
        private string place;

        [SetUp]
        public void SetUp() => place = Path.Combine(Path.GetTempPath(), "overdue-" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(place))
            {
                Directory.Delete(place, true);
            }
        }

        [Test]
        public void WhatIsLeftInItGoesUnlessSomebodyHasItOpen()
        {
            Directory.CreateDirectory(place);
            string left = Path.Combine(place, "left.mp3"), open = Path.Combine(place, "open.mp3");
            File.WriteAllBytes(left, new byte[10]);
            using (new FileStream(open, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                new TemporaryFolder(place).Empty();
                Assert.That(File.Exists(left), Is.False);
                Assert.That(File.Exists(open), Is.True);
            }

            new TemporaryFolder(place).Empty();
            Assert.That(Directory.GetFiles(place), Is.Empty);
        }

        [Test]
        public void ItNeedNotBeThere() => Assert.That(() => new TemporaryFolder(place).Empty(), Throws.Nothing);
    }
}

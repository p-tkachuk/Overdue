using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Tests
{
    public sealed class GoneTests
    {
        private const string MAP = "harbour";

        private Gone gone;

        [SetUp]
        public void Begin() => gone = new Gone();

        [Test]
        public void WhatStoodAtAPlaceIsGone()
        {
            gone.All.Add(new GoneThings(Gone.NumberOf(MAP), new Vector3(64f, 0f, 8f)));

            Assert.That(Left("64 0 8", "128 0 8"), Is.EqualTo(new[] { "128 0 8" }));
        }

        [Test]
        public void APlaceMayBeRounded()
        {
            gone.All.Add(new GoneThings(Gone.NumberOf(MAP), new Vector3(65f, 0f, 9f)));

            Assert.That(Left("64.5 0.4 8.6", "66 0 9"), Is.EqualTo(new[] { "66 0 9" }));
        }

        [Test]
        public void WhatIsGoneElsewhereIsThere()
        {
            gone.All.Add(new GoneThings(Gone.NumberOf("market"), new Vector3(64f, 0f, 8f)));

            Assert.That(Left("64 0 8"), Has.Length.EqualTo(1));
        }

        [Test]
        public void AllWithAWordInCommonAreGone()
        {
            gone.All.Add(new GoneThings(Gone.NumberOf(MAP), "battlegroupname", "Rats"));
            WrittenMap map = new WrittenMap(MAP)
                .With("classname", "clerk", "battlegroupname", "rats").With("classname", "coin")
                .With("classname", "clerk", "battlegroupname", "RATS")
                .With("classname", "clerk", "battlegroupname", "cats");

            Assert.That(
                Enter(map).Select(entity => entity.Words["classname"]),
                Is.EqualTo(new[] { "worldspawn", "coin", "clerk" }));
        }

        [Test]
        public void AWordDoesNotTakeWhatStandsAtZero()
        {
            gone.All.Add(new GoneThings(Gone.NumberOf(MAP), "battlegroupname", "rats"));

            Assert.That(
                Enter(new WrittenMap(MAP).With("classname", "coin", "origin", "0 0 0").With("classname", "crate"))
                    .Select(entity => entity.Words["classname"]),
                Is.EqualTo(new[] { "worldspawn", "coin", "crate" }));
        }

        [Test]
        public void MapsThatDifferInTheLastLetterShareWhatIsGone()
        {
            gone.All.Add(new GoneThings(Gone.NumberOf("harbous"), new Vector3(64f, 0f, 8f)));

            Assert.That(Left("64 0 8"), Is.Empty);
        }

        [Test]
        public void UnderAnotherSpellingOfTheMapsNameItIsThere()
        {
            gone.All.Add(new GoneThings(Gone.NumberOf("Harbour"), new Vector3(64f, 0f, 8f)));

            Assert.That(Left("64 0 8"), Has.Length.EqualTo(1));
        }

        [Test]
        public void WhatIsGoneUnderOneSpellingCanGoAlongToAnother()
        {
            gone.All.Add(new GoneThings(Gone.NumberOf("market"), new Vector3(64f, 0f, 8f)));
            gone.All.Add(new GoneThings(Gone.NumberOf("Harbour"), new Vector3(128f, 0f, 8f)));
            gone.All.Add(new GoneThings(Gone.NumberOf("Harbour"), "battlegroupname", "Rats"));
            gone.Respell("Harbour", MAP);

            Assert.That(Left("64 0 8", "128 0 8"), Is.EqualTo(new[] { "64 0 8" }));
            Assert.That(
                gone.All.Select(one => (one.Map == Gone.NumberOf(MAP), one.Key, one.Value)),
                Is.EqualTo(new[] { (false, null, null), (true, null, null), (true, "battlegroupname", "Rats") }));
        }

        private string[] Left(params string[] places)
        {
            var map = new WrittenMap(MAP);
            foreach (string place in places)
            {
                map.With("classname", "coin", "origin", place);
            }

            return Enter(map).Where(entity => entity.Number > 1).Select(entity => entity.Words["origin"]).ToArray();
        }

        private IEnumerable<Entity> Enter(WrittenMap map) =>
            LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights())
                .Enter(map, new Arrival { Gone = gone }).Entities.Where(entity => entity.Number != 1);
    }
}

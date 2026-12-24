using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Levels;

namespace Overdue.Tests
{
    public sealed class LaterTests
    {
        private static readonly Vector3 PLACE = new Vector3(10f, 20f, 100f);
        private static readonly Vector3 ANGLES = new Vector3(5f, 90f, 0f);

        private ILevels levels;
        private Level level;
        private ISpace space;

        [SetUp]
        public void Begin()
        {
            levels = LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights());
            level = levels.Enter(
                new WrittenMap().WithFloor(0f)
                    .With("classname", "worldspawn", MadeUpLights.OF_WORLD, "7")
                    .With("classname", "coin").With("classname", "crate", "origin", "0 0 0"),
                new Arrival());
            space = new MadeUpCollision().Enter(level);
        }

        [Test]
        public void ANewOneHasTheNextNumber()
        {
            Entity crate = Make(null, "classname", "crate");

            Assert.That(crate.Number, Is.EqualTo(4));
            Assert.That(level.Find(4), Is.SameAs(crate));
        }

        [Test]
        public void ItIsWhereItIsMade()
        {
            Entity crate = Make(null, "classname", "crate", "origin", "1 2 3", "angle", "45");

            Assert.That(crate.Place, Is.EqualTo(PLACE));
            Assert.That(crate.PlaceBefore, Is.EqualTo(PLACE));
            Assert.That(crate.Angles, Is.EqualTo(ANGLES));
        }

        [Test]
        public void ItIsMadeByTheTable()
        {
            Entity lantern = Make(null, "classname", "LANTERN", "newscaling", "1");

            Assert.That(lantern.Kind.Name, Is.EqualTo("lantern"));
            Assert.That(lantern.Look.Model, Is.EqualTo("models/box.md2"));
            Assert.That(lantern.Look.Scale, Is.EqualTo(new Vector3(2f, 3f, 4f)));
            Assert.That(lantern.Look.ScalesWhole, Is.True);
            Assert.That(lantern.Look.Lighting.Lamp, Is.SameAs(level.Lamp));
            Assert.That(lantern.Highest, Is.EqualTo(new Vector3(8f, 8f, 16f)));
            Assert.That(lantern.Stops, Is.EqualTo(Stops.Box));
        }

        [Test]
        public void ItHasTheWordsItIsGiven()
        {
            Entity clerk = Make(null, "classname", "clerk", "targetname", "carl", "sequence", "3:4");

            Assert.That(clerk.Words["TargetName"], Is.EqualTo("carl"));
            Assert.That(clerk.Words["sequence"], Is.EqualTo("3:4"));
        }

        [Test]
        public void AMemberKeepsHisNameHere() =>
            Assert.That(
                Make(null, "classname", "hero", "targetname", "herbert").Words["targetname"], Is.EqualTo("herbert"));

        [Test]
        public void AMemberHasTheEntryOfHisKind() =>
            Assert.That(Make(null, "classname", "hero").Words["sequence"], Is.EqualTo("7:1"));

        [TestCase("8:3")]
        [TestCase("")]
        public void AMemberKeepsTheEntryHeIsGiven(string sequence) =>
            Assert.That(Make(null, "classname", "hero", "sequence", sequence).Words["sequence"], Is.EqualTo(sequence));

        [Test]
        public void NothingIsMadeOfAnUnknownClass()
        {
            int count = level.Entities.Count;

            Assert.That(Make(space, "classname", "nobody_knows_it"), Is.Null);
            Assert.That(level.Entities.Count, Is.EqualTo(count));
        }

        [Test]
        public void ACornerOfAWayCanBeMade()
        {
            Entity corner = Make(null, "classname", "path_corner", "targetname", "there");

            Assert.That(corner.Kind, Is.Null);
            Assert.That(corner.Stops, Is.EqualTo(Stops.Zone));
            Assert.That(corner.Lowest, Is.EqualTo(new Vector3(-8f)));
            Assert.That(corner.Look.IsHidden, Is.True);
            Assert.That(corner.Place, Is.EqualTo(PLACE));
        }

        [Test]
        public void WhoWalksComesDownWhereThereIsAGround() =>
            Assert.That(Make(space, "classname", "clerk").Place.Z, Is.EqualTo(0f).Within(0.1f));

        [Test]
        public void OthersStayWhereTheyAreMade()
        {
            Assert.That(Make(space, "classname", "coin").Place, Is.EqualTo(PLACE));
            Assert.That(Make(space, "classname", "bird").Place, Is.EqualTo(PLACE));
            Assert.That(Make(null, "classname", "clerk").Place, Is.EqualTo(PLACE));
        }

        [TestCase(100f)]
        [TestCase(5f)]
        public void NoBoxHoldsOneWhoIsMade(float height)
        {
            Entity clerk = levels.Make(level, Words("classname", "clerk"), new Vector3(0f, 0f, height), ANGLES, space);

            Assert.That(clerk.Place.Z, Is.EqualTo(0f).Within(0.1f));
        }

        [Test]
        public void OneWhoIsMadeInABodyIsNotHeldByTheMap()
        {
            level = levels.Enter(
                new WrittenMap().WithFloor(0f).WithBody(new Vector3(-50f, -50f, 40f), new Vector3(50f, 50f, 60f))
                    .With("classname", "func_wall", "model", "*2"),
                new Arrival());

            Entity clerk = levels.Make(
                level, Words("classname", "clerk"), new Vector3(0f, 0f, 50f), ANGLES,
                new MadeUpCollision().Enter(level));

            Assert.That(clerk.Place.Z, Is.EqualTo(51f).Within(0.1f));
        }

        [Test]
        public void TheWordsOfOneWhoIsMadeAreCopied()
        {
            var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["classname"] = "hero" };

            Entity hero = levels.Make(level, words, PLACE, ANGLES);
            words["classname"] = "clerk";

            Assert.That(hero.Words["classname"], Is.EqualTo("hero"));
            Assert.That(words.ContainsKey("sequence"), Is.False);
        }

        private Entity Make(ISpace ground, params string[] words) =>
            levels.Make(level, Words(words), PLACE, ANGLES, ground);

        private static IReadOnlyDictionary<string, string> Words(params string[] words) =>
            Enumerable.Range(0, words.Length / 2)
                .ToDictionary(index => words[index * 2], index => words[index * 2 + 1]);
    }
}

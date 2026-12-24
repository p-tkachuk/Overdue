using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    public sealed class WhoIsThereTests
    {
        private const string CLASS = "classname";

        [Test]
        public void TheWorldIsZeroAndTheFirstThingTwo() =>
            Assert.That(
                NumbersOf(new WrittenMap().With(CLASS, "crate").With(CLASS, "coin").With(CLASS, "crate")),
                Is.EqualTo(new[] { "0 worldspawn", "2 crate", "3 coin", "4 crate" }));

        [Test]
        public void WhatIsLeftOutTakesNoNumber() =>
            Assert.That(
                NumbersOf(new WrittenMap()
                    .With(CLASS, "func_group").With(CLASS, "crate")
                    .With(CLASS, "info_null").With(CLASS, "light", "light", "300")
                    .With(CLASS, "nobody_knows_it").With(CLASS, "coin")),
                Is.EqualTo(new[] { "0 worldspawn", "2 crate", "3 coin" }));

        [Test]
        public void AThingWithoutAClassIsLeftOut() =>
            Assert.That(
                NumbersOf(new WrittenMap().With("origin", "1 2 3").With(CLASS, "coin")),
                Is.EqualTo(new[] { "0 worldspawn", "2 coin" }));

        [Test]
        public void ALightWithANameIsThere() =>
            Assert.That(
                NumbersOf(new WrittenMap().With(CLASS, "light", "targetname", "stairs", "style", "33")),
                Is.EqualTo(new[] { "0 worldspawn", "2 light" }));

        [TestCase("func_areaportal")]
        [TestCase("func_button")]
        [TestCase("func_door")]
        [TestCase("func_door_rotating")]
        [TestCase("func_fog")]
        [TestCase("func_particle")]
        [TestCase("func_ridebox")]
        [TestCase("func_rotating")]
        [TestCase("func_train")]
        [TestCase("func_wall")]
        [TestCase("info_party_start")]
        [TestCase("info_player_start")]
        [TestCase("path_corner")]
        [TestCase("path_grid_center")]
        [TestCase("spew")]
        [TestCase("target_speaker")]
        [TestCase("trigger_changelevel")]
        [TestCase("trigger_console")]
        [TestCase("trigger_elevator")]
        [TestCase("trigger_multiple")]
        [TestCase("trigger_once")]
        [TestCase("trigger_push")]
        [TestCase("trigger_relay")]
        [TestCase("viewthing")]
        public void SomeClassesAreInNoTable(string name)
        {
            Entity entity = Enter(new WrittenMap().With(CLASS, name, "model", "*1")).Find(2);

            Assert.That(entity.Words[CLASS], Is.EqualTo(name));
            Assert.That(entity.Kind, Is.Null);
        }

        [Test]
        public void OneOfTheTableHasItsKind()
        {
            IKinds kinds = MadeUpTable.Few();
            Level level = LevelsUnderTest.Create(kinds, new MadeUpLights())
                .Enter(new WrittenMap().With(CLASS, "CRATE"), new Arrival());

            Assert.That(level.Find(2).Kind, Is.SameAs(kinds.Find("Crate")));
        }

        [Test]
        public void AfterALiftComesItsZone() =>
            Assert.That(
                NumbersOf(new WrittenMap()
                    .With(CLASS, "crate").With(CLASS, "func_plat", "model", "*1").With(CLASS, "coin")),
                Is.EqualTo(new[] { "0 worldspawn", "2 crate", "3 func_plat", "4 lift_zone", "5 coin" }));

        [Test]
        public void ALevelIsNewEachTime()
        {
            ILevels levels = LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights());
            WrittenMap map = new WrittenMap().With(CLASS, "crate");
            Level first = levels.Enter(map, new Arrival());
            first.Remove(first.Find(2));

            Level second = levels.Enter(map, new Arrival());

            Assert.That(second.Find(2), Is.Not.Null);
            Assert.That(second.Map, Is.SameAs(map));
            Assert.That(second.Ticks, Is.Zero);
        }

        private static IEnumerable<string> NumbersOf(WrittenMap map) =>
            Enter(map).Entities.Where(entity => entity.Number != 1)
                .Select(entity => $"{entity.Number} {entity.Words[CLASS]}");

        private static Level Enter(WrittenMap map) =>
            LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights()).Enter(map, new Arrival());
    }
}

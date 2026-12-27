using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>Where one gets from a spot, and where one can strike.</summary>
    public sealed class FieldWayTests
    {
        [Test]
        public void AWayLeadsOneWay()
        {
            FieldStage stage = FieldStage.With("1 0 0 0: 2", "2 100 0 0", "3 200 0 0: 1 9");
            Assert.That(CanStrike(stage, 1, 2), Is.True);
            Assert.That(CanStrike(stage, 2, 1), Is.False);
            Assert.That(CanStrike(stage, 1, 3), Is.False);
            Assert.That(CanStrike(stage, 1, 1), Is.False);
            Assert.That(stage.Path(1, 2), Is.EqualTo("2"));
            Assert.That(stage.Path(2, 1), Is.EqualTo("none"));
            Assert.That(stage.Path(3, 2), Is.EqualTo("1 2"));
        }

        [TestCase("attic", "attic", true)]
        [TestCase("attic", "cellar", false)]
        [TestCase("attic", "Attic", false)]
        [TestCase("attic", null, false)]
        [TestCase(null, "attic", false)]
        public void OneStrikesOnlyInHisArea(string from, string to, bool can)
        {
            var stage = new FieldStage();
            stage.AddSpot(1, Vector3.Zero, new[] { 2 }, 0f, Area(from));
            stage.AddSpot(2, new Vector3(100f, 0f, 0f), new int[0], 0f, Area(to));
            stage.Lay();
            Assert.That(CanStrike(stage, 1, 2), Is.EqualTo(can));
            Assert.That(stage.Path(1, 2), Is.EqualTo("2"));
        }

        [Test]
        public void WaysCanComeAndGo()
        {
            FieldStage stage = FieldStage.With("1 0 0 0: 2", "2 100 0 0: 3", "3 200 0 0");
            stage.Spot(1).Ways.Clear();
            stage.Spot(1).Ways.Add(new Way(3, "1000"));
            Assert.That(CanStrike(stage, 1, 2), Is.False);
            Assert.That(CanStrike(stage, 1, 3), Is.True);
            Assert.That(stage.Path(1, 3), Is.EqualTo("3"));
            Assert.That(stage.Path(1, 2), Is.EqualTo("none"));
        }

        [Test]
        public void ThePathHasAsFewWaysAsItCan()
        {
            // From 1 to 6 by three short steps, or by two long ones. 7 leads into nothing.
            FieldStage stage = FieldStage.With(
                "1 0 0 0: 7 4 2", "2 10 0 0: 1 3", "3 20 0 0: 2 6", "4 0 900 0: 1 6", "6 30 0 0: 3 4", "7 15 5 0: 1");
            Assert.That(stage.Path(1, 6), Is.EqualTo("4 6"));
            Assert.That(stage.Path(6, 1), Is.EqualTo("4 1"));
            Assert.That(stage.Path(7, 6), Is.EqualTo("1 4 6"));
            Assert.That(stage.Path(1, 1), Is.Empty);
        }

        [TestCase(50f)]
        [TestCase(0f)]
        public void ItLeadsAroundOthers(float health)
        {
            FieldStage stage = Ring();
            stage.AddFighter(1);
            Fighter other = stage.AddFighterWithoutBody(2, Side.Party, health);
            Assert.That(stage.Path(1, 3), Is.EqualTo("5 4 3"));
            Assert.That(stage.Path(1, 2), Is.EqualTo("2"), "his own spot can be reached");
            stage.AddFighter(5);
            Assert.That(stage.Path(1, 3), Is.EqualTo("none"));
            other.Spot = null;
            Assert.That(stage.Path(1, 3), Is.EqualTo("2 3"));
        }

        [Test]
        public void ItLeadsAroundWhereSomebodyIsAboutToStep()
        {
            FieldStage stage = Ring();
            Fighter one = stage.AddFighter(4);
            stage.Battle.Waiting.Add(Turn.Strike(one, one));
            stage.Battle.Waiting.Add(Turn.Use(one, stage.Spot(5)));
            Assert.That(stage.Path(1, 4), Is.EqualTo("5 4"));
            stage.Battle.Waiting.Add(Turn.Step(one, stage.Spot(2)));
            Assert.That(stage.Path(1, 3), Is.EqualTo("none"));
            Assert.That(stage.Path(1, 2), Is.EqualTo("2"));
            Assert.That(stage.Path(1, 4), Is.EqualTo("5 4"));
            Assert.That(stage.Path(4, 1), Is.EqualTo("5 1"));
            stage.Battle.Waiting.Add(Turn.Step(one, stage.Spot(5)));
            Assert.That(stage.Path(4, 1), Is.EqualTo("none"), "his own step counts like all others");
            stage.Battle.Waiting.Clear();
            stage.Battle.Turn = Turn.Step(one, stage.Spot(2));
            Assert.That(stage.Path(1, 3), Is.EqualTo("2 3"));
        }

        [Test]
        public void OneOfSeveralPathsIsWhole()
        {
            // A square of four by four, with ways to the right and up alone.
            string RightOf(int at) => at % 4 < 3 ? $" {at + 2}" : string.Empty;
            string Above(int at) => at < 12 ? $" {at + 5}" : string.Empty;
            string[] spots = Enumerable.Range(0, 16)
                .Select(at => $"{at + 1} {at % 4 * 50} {at / 4 * 50} 0:{RightOf(at)}{Above(at)}").ToArray();
            FieldStage stage = FieldStage.With(spots);
            IReadOnlyList<Spot> path = stage.Field.PathTo(stage.Battle, stage.Spot(1), stage.Spot(16));
            Assert.That(path, Has.Count.EqualTo(6));
            Assert.That(path[5], Is.EqualTo(stage.Spot(16)));
            Assert.That(path.Prepend(stage.Spot(1)).Zip(path, (from, to) => from.LeadsTo(to)), Has.None.False);
            Assert.That(stage.Path(16, 1), Is.EqualTo("none"));
        }

        // 1 to 2 to 3, and the other way round over 5 and 4.
        private static FieldStage Ring() => FieldStage.With(
            "1 0 0 0: 2 5", "2 100 0 0: 1 3", "3 200 0 0: 2 4", "4 200 100 0: 3 5", "5 0 100 0: 4 1");

        private static bool CanStrike(FieldStage stage, int from, int to) =>
            stage.Field.CanStrike(stage.Spot(from), stage.Spot(to));

        private static string[] Area(string name) => name == null ? new string[0] : new[] { "areaname", name };
    }
}

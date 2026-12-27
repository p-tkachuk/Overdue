using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Parties;

namespace Overdue.Tests
{
    /// <summary>How far something reaches, and whom.</summary>
    public sealed class FieldReachTests
    {
        [TestCase("", ReachKind.One, 0f, "")]
        [TestCase("burn 5, hp 20", ReachKind.One, 0f, "")]
        [TestCase("burn 5, sphere 200", ReachKind.AroundTarget, 200f, "")]
        [TestCase("sphere 0", ReachKind.One, 0f, "")]
        [TestCase("radial 300", ReachKind.AroundSelf, 300f, "")]
        [TestCase("radial 300, sphere 200", ReachKind.AroundSelf, 300f, "")]
        [TestCase("sphere 200, radial 300", ReachKind.AroundSelf, 300f, "")]
        [TestCase("sphere 200, radial 0", ReachKind.AroundTarget, 200f, "")]
        [TestCase("sphere 200, safe 0", ReachKind.AroundTarget, 200f, "party")]
        [TestCase("safemonsters 1, sphere 1", ReachKind.AroundTarget, 1f, "enemies")]
        [TestCase("party 0", ReachKind.Party, 0f, "")]
        [TestCase("sphere 200, party 1, radial 5", ReachKind.Party, 0f, "")]
        public void EffectsSayHowFarSomethingReaches(string text, ReachKind kind, float distance, string spares)
        {
            Reach reach = FieldUnderTest.Make().ReachOf(Effects(text));
            Assert.That(reach.Kind, Is.EqualTo(kind));
            Assert.That(reach.Distance, Is.EqualTo(distance));
            Assert.That(reach.SparesParty, Is.EqualTo(spares == "party"));
            Assert.That(reach.SparesEnemies, Is.EqualTo(spares == "enemies"));
        }

        [TestCase(ReachKind.One, "")]
        [TestCase(ReachKind.AroundTarget, "0 1 2")]
        [TestCase(ReachKind.AroundSelf, "0 1 2")]
        [TestCase(ReachKind.Party, "0 2 4")]
        public void ItReachesSome(ReachKind kind, string who) =>
            Assert.That(Reached(new Reach(kind, 200f, false, false)), Is.EqualTo(who));

        [TestCase(ReachKind.AroundTarget, true, false, "1")]
        [TestCase(ReachKind.AroundTarget, false, true, "0 2")]
        [TestCase(ReachKind.AroundSelf, true, false, "1")]
        [TestCase(ReachKind.Party, true, false, "0 2 4")]
        public void ItSparesASide(ReachKind kind, bool party, bool enemies, string who) =>
            Assert.That(Reached(new Reach(kind, 200f, party, enemies)), Is.EqualTo(who));

        [TestCase(ReachKind.AroundTarget, true, false, "0 2")]
        [TestCase(ReachKind.AroundTarget, false, true, "1")]
        [TestCase(ReachKind.AroundSelf, true, false, "0 2")]
        [TestCase(ReachKind.Party, true, false, "0 2 4")]
        public void AKindSpellSparesTheOtherSide(ReachKind kind, bool party, bool enemies, string who) =>
            Assert.That(Reached(new Reach(kind, 200f, party, enemies), true), Is.EqualTo(who));

        [Test]
        public void ItGoesByWhereSomebodyStandsAndWhereTheSpotIs()
        {
            FieldStage stage = Five();
            stage.Battle.Fighters[2].Body.PutAt(new Vector3(0f, 0f, 201f), Vector3.Zero);
            stage.Battle.Fighters[3].Body.PutAt(new Vector3(0f, 0f, 199f), Vector3.Zero);
            var reach = new Reach(ReachKind.AroundTarget, 200f, false, false);
            Assert.That(Reached(stage, reach, stage.Spot(1)), Is.EqualTo("0 1 3"));
            Assert.That(Reached(stage, reach, stage.Spot(5)), Is.EqualTo("4"));
            stage.Spot(1).Entity.MoveTo(new Vector3(900f, 50f, 0f), Vector3.Zero);
            Assert.That(Reached(stage, reach, stage.Spot(1)), Is.EqualTo("4"));
        }

        [Test]
        public void TheyComeInTheOrderOfTheBattle()
        {
            // The nearest one is the last of the battle.
            FieldStage stage = Five();
            Fighter nearest = stage.Battle.Fighters[0];
            stage.Battle.Fighters.RemoveAt(0);
            stage.Battle.Fighters.Add(nearest);
            Assert.That(Reached(stage, new Reach(ReachKind.AroundTarget, 200f, false, false)), Is.EqualTo("0 1 4"));
        }

        [Test]
        public void TheDeadAndWhoIsNotThereAreNot()
        {
            FieldStage stage = Five();
            stage.Battle.Fighters[0].Member.Health = 0f;
            stage.Battle.Fighters[1].Body = null;
            stage.Battle.Fighters[2].Spot = null;
            Assert.That(Reached(stage, new Reach(ReachKind.AroundTarget, 5000f, false, false)), Is.EqualTo("2 3 4"));
            Assert.That(Reached(stage, new Reach(ReachKind.Party, 0f, false, false), null), Is.EqualTo("2 4"));
            Assert.That(Reached(stage, new Reach(ReachKind.AroundTarget, 200f, false, false)), Is.EqualTo("2"));
        }

        [TestCase(ReachKind.AroundTarget, "0 2")]
        [TestCase(ReachKind.AroundSelf, "0 1 2")]
        [TestCase(ReachKind.Party, "0 2 4")]
        public void SomeSpotsShelterWhoIsOnThem(ReachKind kind, string who) =>
            Assert.That(Reached(Five("no_area_attacks", "0"), new Reach(kind, 200f, false, false)), Is.EqualTo(who));

        [Test]
        public void AlsoOneOfTheParty()
        {
            FieldStage stage = Five("No_Area_Attacks", "1");
            stage.Battle.Fighters[0].Spot = stage.Spot(2);
            stage.Battle.Fighters[1].Spot = stage.Spot(1);
            Assert.That(Reached(stage, new Reach(ReachKind.Party, 0f, false, false)), Is.EqualTo("2 4"));
        }

        private static string Reached(Reach reach, bool isTurned = false) =>
            Reached(Five(), reach, isTurned);

        private static string Reached(FieldStage stage, Reach reach, bool isTurned = false) =>
            Reached(stage, reach, stage.Spot(1), isTurned);

        private static string Reached(FieldStage stage, Reach reach, Spot around, bool isTurned = false) =>
            string.Join(" ", stage.Field.ReachedBy(stage.Battle, reach, around, isTurned)
                .Select(who => stage.Battle.Fighters.IndexOf(who)));

        // Five who stand 0, 100, 199, 201 and 900 units from the first spot; the words are those of the second.
        private static FieldStage Five(params string[] words)
        {
            var stage = new FieldStage();
            stage.AddSpots("1 0 0 0");
            stage.AddSpot(2, new Vector3(100f, 0f, 0f), new int[0], 0f, words);
            stage.AddSpots("3 199 0 0", "4 0 201 0", "5 900 0 0");
            stage.Lay();
            stage.AddFighter(1, Side.Party);
            stage.AddFighter(2);
            stage.AddFighter(3, Side.Friend);
            stage.AddFighter(4);
            stage.AddFighter(5, Side.Party);
            return stage;
        }

        private static IReadOnlyList<Effect> Effects(string text) => text.Split(", ")
            .Where(one => one.Length > 0).Select(one => one.Split(' '))
            .Select(one => new Effect(one[0], float.Parse(one[1]))).ToList();
    }
}

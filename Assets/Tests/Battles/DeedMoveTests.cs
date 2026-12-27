using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Chance;

namespace Overdue.Tests
{
    /// <summary>What the moves of tactics do.</summary>
    public sealed class DeedMoveTests
    {
        private const string BEAT = "monster_rat_atak0_none";
        private const string SHOT = "monster_rat_atak1_none";
        private const string STEP = "walk";

        // Gnaw stands on 2, from which a way leads to 1 alone.
        [TestCase(MoveKind.Beat, 1, false, "", BEAT)]
        [TestCase(MoveKind.Beat, 2, false, "", BEAT)]
        [TestCase(MoveKind.Beat, 3, true, "nomove", STEP)]
        [TestCase(MoveKind.Shoot, 1, true, "", SHOT)]
        [TestCase(MoveKind.Shoot, 1, false, "", STEP)]
        [TestCase(MoveKind.Shoot, 1, false, "nomove", SHOT)]
        [TestCase(MoveKind.Attack, 1, true, "", BEAT)]
        [TestCase(MoveKind.Attack, 3, true, "", SHOT)]
        [TestCase(MoveKind.Attack, 3, false, "nomove", SHOT)]
        [TestCase(MoveKind.Attack, 3, false, "", STEP)]
        public void HeStrikesOrStepsTowardsTheAim(MoveKind kind, int aim, bool isInSight, string mark, string what)
        {
            var stage = new DeedStage();
            Fighter gnaw = stage.With(stage.Gnaw, mark, string.Empty);
            stage.Vex.Spot = stage.Spot(4);
            stage.Ground.IsInSight = isInSight;
            stage.Ground.Path = new[] { stage.Spot(1), stage.Spot(3) };
            stage.Do(gnaw, kind, aim);

            string expected = what == STEP ? "walk Gnaw to 1" : "play battle/monster_rat/" + what;
            Assert.That(stage.Diary.Last(), Is.EqualTo(expected));
            Assert.That(stage.Noted("aim"), Has.Length.EqualTo(1));
        }

        [TestCase("1", 1)]
        [TestCase("2", 0)]
        public void ARecordCanIgnoreWhatIsInTheWay(string value, int shots)
        {
            var stage = new DeedStage();
            stage.Data.Add("Tremor", "rangescript", "tremor", "ignore_los", value);
            stage.Do(stage.Gnaw, MoveKind.Shoot, 1, "Tremor");

            Assert.That(stage.Scenes.Played, Has.Count.EqualTo(shots));
            Assert.That(stage.Ended, Is.EqualTo(1 - shots));
        }

        [Test]
        public void WithoutAPathOrAnAimHeDoesNothing()
        {
            var stage = new DeedStage();
            stage.Ground.Path = null;
            stage.Do(stage.Gnaw, MoveKind.Attack, 3);
            stage.Ground.Path = new Spot[0];
            stage.Do(stage.Gnaw, MoveKind.Approach, 3);
            stage.Ground.Path = new[] { stage.Spot(1) };
            stage.Do(stage.Gnaw, MoveKind.Approach, 3);
            stage.Do(stage.Gnaw, MoveKind.Beat, 77);
            stage.Do(stage.Gnaw, MoveKind.Hide, 77);
            stage.Do(stage.Gnaw, MoveKind.Pass);

            Assert.That(stage.Ended, Is.EqualTo(6));
            Assert.That(stage.Noted("walk", "play", "tell"), Is.Empty);
        }

        [TestCase(MoveKind.Approach)]
        [TestCase(MoveKind.Hide)]
        public void HeStepsTowardsAPlace(MoveKind kind)
        {
            var stage = new DeedStage();
            stage.Vex.Spot = stage.Spot(4);
            stage.Ground.Path = new[] { stage.Spot(1), stage.Spot(5) };
            stage.Do(stage.Gnaw, kind, 5);

            Assert.That(stage.Noted("walk"), Is.EqualTo(new[] { "walk Gnaw to 1" }));
            Assert.That(stage.Ended, Is.EqualTo(0));
        }

        [Test]
        public void HeWandersToFreeSpotsAsChanceHasIt()
        {
            var dice = new Dice(7);
            var stage = new DeedStage(7);
            stage.Nib.Spot = null;
            stage.Gnaw.Member.Health = 0f;
            stage.Spot(1).Ways.Add(new Way(4, null));
            stage.Spot(1).Ways.Add(new Way(5, null));
            int[] free = { 3, 4, 5 };
            var expected = new List<int>();
            var actual = new List<int>();
            for (int count = 0; count < 60; count++)
            {
                int thrown = dice.Below(16);
                expected.Add(thrown == 0 ? 1 : free[(thrown - 1) % free.Length]);
                stage.Vex.Spot = stage.Spot(1);
                stage.Do(stage.Vex, MoveKind.Wander);
                actual.Add(stage.Vex.Spot.Block.Number);
            }

            Assert.That(actual, Is.EqualTo(expected));
            Assert.That(stage.Ended, Is.EqualTo(expected.Count(one => one == 1)));
        }

        [Test]
        public void HeWandersNowhereWhenAllIsTaken()
        {
            var stage = new DeedStage();
            stage.Do(stage.Gnaw, MoveKind.Wander);
            stage.Dice.Below(16);

            Assert.That(stage.Ended, Is.EqualTo(1));
        }

        [TestCase("add_hp=9.5;haste=1", "(Gnaw:9)", "put on Gnaw add_hp=9.5 haste=1")]
        [TestCase("hp=1.6;hp=1.6;add_hp=1.5", "", "put on Gnaw hp=1.6 hp=1.6 add_hp=1.5")]
        [TestCase("hp=12", "Gnaw:12", "put on Gnaw hp=12")]
        [TestCase("haste=1", "", "put on Gnaw haste=1")]
        public void EffectsAreShownByWhatTheyGiveAndTake(string effects, string rising, string put)
        {
            var stage = new DeedStage();
            stage.Do(stage.Nib, MoveKind.Affect, 2, effects);

            Assert.That(stage.Rising, Is.EqualTo(rising));
            Assert.That(stage.Noted("put"), Is.EqualTo(new[] { put }));
            Assert.That(stage.Gnaw.ToldHealth, Is.EqualTo(stage.Gnaw.Member.Health));
            Assert.That(stage.Ended, Is.EqualTo(1));
        }

        [Test]
        public void EffectsComeToADeadOneToo()
        {
            var stage = new DeedStage();
            stage.Gnaw.Member.Health = 0f;
            stage.Do(stage.Nib, MoveKind.Affect, 2, "resurrect=1");

            Assert.That(stage.Noted("put"), Is.EqualTo(new[] { "put on Gnaw resurrect=1" }));
        }

        [Test]
        public void TheRestOfHisHealthIsThatFromBefore()
        {
            var stage = new DeedStage();
            stage.Vex.Effects.Add(new EffectOn("see_hp", 1f, true));
            stage.Do(stage.Nib, MoveKind.Affect, 2, "add_hp=3");
            stage.Do(stage.Nib, MoveKind.Affect, 5, "add_hp=3");

            Assert.That(stage.Rising, Is.EqualTo("(Gnaw:3/40<LeftOfHealth>)"));
            Assert.That(stage.Ended, Is.EqualTo(2));
        }

        [Test]
        public void HeSetsVariablesOfTheDialogsAndRunsTheirEntries()
        {
            var stage = new DeedStage();
            stage.Course.Numbers["@old"] = 6;
            stage.Course.Texts["@old$"] = "blue";
            stage.Do(stage.Gnaw, MoveKind.SetNumber, "@one", "@old");
            stage.Do(stage.Gnaw, MoveKind.SetNumber, "@two", "2");
            stage.Do(stage.Gnaw, MoveKind.SetText, "@new$", "@old$");
            stage.Do(stage.Gnaw, MoveKind.Invoke, "7:0100");
            stage.Do(stage.Gnaw, MoveKind.GoAgain);

            Assert.That(stage.Course.Numbers["@one"], Is.EqualTo(6.0));
            Assert.That(stage.Course.Numbers["@two"], Is.EqualTo(2.0));
            Assert.That(stage.Course.Texts["@new$"], Is.EqualTo("blue"));
            Assert.That(stage.Diary, Is.EqualTo(new[] { "run 7:0100", "again Gnaw" }));
            Assert.That(stage.Ended, Is.EqualTo(5));
        }

        [Test]
        public void HeBringsOthers()
        {
            var stage = new DeedStage();
            stage.Data.Add("Brood");
            stage.Do(stage.Gnaw, MoveKind.Bring, "brood", "4", "Rat_Calls", "7:0100");
            Assert.That(stage.Ended, Is.EqualTo(1));
            stage.Do(stage.Gnaw, MoveKind.Bring, "Lost", "4", "Rat_Calls");

            Assert.That(stage.Diary, Is.EqualTo(new[] { "bring Brood to 4 by battle/monster_rat/Rat_Calls" }));
            Assert.That(stage.Log, Has.Count.EqualTo(1));
            Assert.That(stage.Ended, Is.EqualTo(2));
        }
    }
}

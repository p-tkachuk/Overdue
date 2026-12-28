using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>A blow that reaches more than one.</summary>
    public sealed class DeedAreaTests
    {
        private static readonly BlowResult MISSED = new BlowResult(false, 0);

        [Test]
        public void AroundTheTargetTheOneInTheMiddleIsStruckTwice()
        {
            DeedStage stage = Stage("sphere=200;burn=1");
            stage.Blows.Results.Enqueue(new BlowResult(true, 6));
            stage.Blows.Results.Enqueue(new BlowResult(true, 7));
            stage.Blows.Results.Enqueue(MISSED);
            stage.Ground.Around.AddRange(new[] { stage.Vex, stage.Nib });
            stage.Do(stage.Gnaw, MoveKind.Beat, 1, "Roar");

            Assert.That(stage.Noted("strike", "hurt", "put", "reach"), Is.EqualTo(new[]
            {
                "strike Vex with [sphere=200 burn=1]", "hurt Vex 6", "put on Vex burn=10",
                "reach 200 around 1",
                "strike Vex with [sphere=200 burn=1]", "hurt Vex 7", "put on Vex burn=10",
                "strike Nib with [sphere=200 burn=1]", "put on Vex burn=10",
            }));
            stage.Scenes.Fight.ShowDamage();
            Assert.That(stage.Rising, Is.EqualTo("Vex:6 Vex:7 Nib:<Miss>"));
        }

        // The spells end what is seen of them all the time.
        [Test]
        public void OthersAreNamedWhenItsScriptEnds()
        {
            DeedStage stage = Stage("sphere=200;burn=1");
            stage.Blows.Results.Enqueue(new BlowResult(true, 6));
            stage.Blows.Results.Enqueue(new BlowResult(true, 7));
            stage.Blows.Results.Enqueue(MISSED);
            stage.Ground.Around.AddRange(new[] { stage.Vex, stage.Nib, stage.Gnaw });
            stage.Do(stage.Gnaw, MoveKind.Beat, 1, "Roar");
            Assert.That(stage.Battle.ReachedBeside, Is.Empty);
            stage.Scenes.Played[0].End();
            Assert.That(stage.Battle.ReachedBeside, Is.EqualTo(new[] { stage.Nib }));
        }

        [Test]
        public void AroundHimselfTheFirstStrikeHarmsNobody()
        {
            DeedStage stage = Stage("radial=300;burn=1");
            stage.Blows.Results.Enqueue(new BlowResult(true, 6));
            stage.Blows.Results.Enqueue(new BlowResult(true, 7));
            stage.Ground.Around.Add(stage.Vex);
            stage.Do(stage.Gnaw, MoveKind.Beat, 1, "Roar");

            Assert.That(stage.Noted("strike", "hurt", "put", "reach"), Is.EqualTo(new[]
            {
                "strike Vex with [radial=300 burn=1]", "reach 300 around 2",
                "strike Vex with [radial=300 burn=1]", "hurt Vex 7", "put on Vex burn=10",
            }));
            stage.Scenes.Fight.ShowDamage();
            Assert.That(stage.Rising, Is.EqualTo("Vex:6 Vex:7"));
        }

        [Test]
        public void SomeStrikeTheWholePartyWhereverItStands()
        {
            DeedStage stage = Stage("party=1");
            Fighter pim = stage.Add("Pim", Side.Party, "character_pim", 5);
            stage.Ground.Around.AddRange(new[] { stage.Vex, pim });
            stage.Do(stage.Gnaw, MoveKind.Beat, 1, "Roar");

            Assert.That(stage.Noted("reach", "hurt"), Is.EqualTo(new[]
            {
                "hurt Vex 5", "reach 0 around nothing", "hurt Vex 5", "hurt Pim 5",
            }));
        }

        [Test]
        public void WhenTheFirstIsMissedNobodyElseIsStruck()
        {
            DeedStage stage = Stage("sphere=200");
            stage.Blows.Results.Enqueue(MISSED);
            stage.Ground.Around.Add(stage.Nib);
            stage.Do(stage.Gnaw, MoveKind.Beat, 1, "Roar");

            Assert.That(stage.Noted("strike", "hurt"), Has.Length.EqualTo(1));
        }

        [Test]
        public void IntoTheVoidTheOthersAreStruckAndNobodyGetsAStatus()
        {
            DeedStage stage = Stage("sphere=200;burn=1");
            stage.Ground.Around.Add(stage.Nib);
            stage.Do(stage.Gnaw, MoveKind.Beat, 1, "Roar");
            Assert.That(stage.Noted("strike"), Has.Length.EqualTo(2));

            stage.Vex.Spot = stage.Spot(5);
            stage.Diary.Clear();
            stage.Do(stage.Gnaw, MoveKind.Beat, 1, "Roar");
            Assert.That(stage.Noted("strike", "hurt", "draw", "put"), Is.EqualTo(new[]
            {
                "strike Nib with [sphere=200 burn=1]", "hurt Nib 5",
            }));
        }

        [Test]
        public void WhomTheFirstStrikeKillsIsNotStruckOnceMore()
        {
            DeedStage stage = Stage("sphere=200");
            stage.Blows.Results.Enqueue(new BlowResult(true, 40));
            stage.Ground.Around.AddRange(new[] { stage.Vex, stage.Nib });
            stage.Do(stage.Gnaw, MoveKind.Beat, 1, "Roar");

            Assert.That(stage.Noted("hurt"), Is.EqualTo(new[] { "hurt Vex 40", "hurt Nib 5" }));
        }

        // Gnaw has a blow with these effects, and stands beside Vex.
        private static DeedStage Stage(string effects)
        {
            var stage = new DeedStage();
            stage.Data.Add("Roar", "beatscript", "roar", "beateffect", effects);
            return stage;
        }
    }
}

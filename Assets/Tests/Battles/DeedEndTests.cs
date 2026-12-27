using NUnit.Framework;
using Overdue.Battles;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>How deeds end, how the battle does, and what is left of them.</summary>
    public sealed class DeedEndTests
    {
        [Test]
        public void ABlowIsOverWhenItsScriptIs()
        {
            var stage = new DeedStage();
            stage.Strike(stage.Gnaw);
            Assert.That(stage.Ended, Is.EqualTo(0));
            Assert.That(stage.Battle.Busy, Is.EquivalentTo(new[] { stage.Vex, stage.Gnaw }));

            stage.Scenes.Last.End();
            Assert.That(stage.Ended, Is.EqualTo(1));
            Assert.That(stage.Battle.Busy, Is.Empty);
        }

        [Test]
        public void TheNextDeedCanBeginAsOneEnds()
        {
            var stage = new DeedStage();
            stage.Scenes.Missing.Add("battle/character_vex/character_vex_atak1_none");
            stage.Deeds.Do(
                Turn.Strike(stage.Vex, stage.Gnaw), () => stage.Do(stage.Gnaw, MoveKind.Beat, 1));

            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5"));
            Assert.That(stage.Battle.ToRise, Has.Count.EqualTo(1));
            Assert.That(stage.Battle.Busy, Is.EquivalentTo(new[] { stage.Vex, stage.Gnaw }));
            stage.Scenes.Fight.ShowDamage();
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5 Vex:5"));
            Assert.That(stage.Ended, Is.EqualTo(0));

            stage.Scenes.Last.End();
            Assert.That(stage.Ended, Is.EqualTo(1));
        }

        [Test]
        public void NothingGoesOnWhenTheBattleIsDecided()
        {
            var stage = new DeedStage();
            stage.Strike(stage.Gnaw);
            PlayedScript blow = stage.Scenes.Last;
            stage.Deeds.Fall(stage.Nib, stage.End);
            PlayedScript death = stage.Scenes.Last;
            stage.Gnaw.Spot = stage.Spot(5);
            stage.Deeds.Do(Turn.Step(stage.Vex, stage.Spot(2)), stage.End);
            stage.Diary.Clear();
            stage.Deeds.Stop();

            Assert.That(blow.IsPlaying, Is.False);
            Assert.That(death.IsPlaying, Is.True, "who is falling falls");
            Assert.That(stage.Battle.Busy, Is.Empty);
            Assert.That(stage.Noted("stop all"), Has.Length.EqualTo(1));

            death.End();
            stage.Ground.Arrive();
            Assert.That(stage.Noted("step ended"), Is.Empty);
            Assert.That(stage.Ended, Is.EqualTo(0));
        }

        [Test]
        public void AnEntryCanDecideTheBattleWhileABlowEnds()
        {
            var stage = new DeedStage();
            stage.Course.Telling = stage.Deeds.Stop;
            stage.Strike(stage.Gnaw);
            stage.Scenes.Last.End();

            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5"));
            Assert.That(stage.Battle.Busy, Is.Empty);
            Assert.That(stage.Ended, Is.EqualTo(0));
        }

        [Test]
        public void ABlowBesideTheGameComesToItsEndAfterTheBattle()
        {
            var stage = new DeedStage();
            stage.Do(stage.Gnaw, MoveKind.Beat, 1);
            stage.Deeds.Stop();
            stage.Diary.Clear();
            stage.Scenes.Last.End();

            Assert.That(stage.Rising, Is.EqualTo("Vex:5"));
            Assert.That(stage.Battle.News, Has.Count.EqualTo(1));
            Assert.That(stage.Battle.Busy, Is.Empty);
            Assert.That(stage.Noted("tell"), Is.Empty);
            Assert.That(stage.Ended, Is.EqualTo(0));
        }

        [Test]
        public void TheNextBattleKnowsNothingOfTheOneBefore()
        {
            var stage = new DeedStage();
            stage.Do(stage.Gnaw, MoveKind.Beat, 1);
            stage.Deeds.Begin(new Story(), stage.Battle, stage.Course, stage.Course);
            stage.Scenes.Last.End();

            Assert.That(stage.Ended, Is.EqualTo(0));
        }

        [Test]
        public void ScriptsAreToldOfTheBattleUntilItIsOver()
        {
            var stage = new DeedStage();
            Assert.That(stage.Scenes.Fight, Is.Not.Null);
            stage.Deeds.Stop();
            Assert.That(stage.Scenes.Fight.Find(2, true), Is.SameAs(stage.Gnaw.Body));
            stage.Deeds.End();
            Assert.That(stage.Scenes.Fight, Is.Null);
        }
    }
}

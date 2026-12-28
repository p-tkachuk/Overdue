using System.Linq;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>How a spell comes to its end, and what is said of it then.</summary>
    public sealed class CastEndTests
    {
        [Test]
        public void ItIsOverWithTheLastSecondScript()
        {
            var stage = new CastStage();
            stage.Reach(stage.Nib);
            stage.Cast(stage.Gnaw);
            Assert.That(stage.Busy, Is.EqualTo("Gnaw Vex"));
            stage.EndMain();
            stage.Scenes.Played[2].End();
            Assert.That(stage.Ended, Is.Zero);
            Assert.That(stage.Busy, Is.EqualTo("Gnaw Vex"));

            stage.Scenes.Played[1].End();
            Assert.That(stage.Ended, Is.EqualTo(1));
            Assert.That(stage.Busy, Is.Empty);
        }

        // The word is always about the one at whom it is aimed, and the entry is that of each one's own spot.
        [Test]
        public void EachEndIsTold()
        {
            var stage = new CastStage();
            stage.Reach(stage.Nib);
            stage.Cast(stage.Gnaw);
            stage.EndMain();
            Assert.That(stage.Battle.News, Is.Empty);
            stage.Scenes.Played[2].End();
            Assert.That(stage.Battle.News, Is.EqualTo(new[] { "<TakesDamage Gnaw's record 5>" }));
            Assert.That(stage.Noted("tell"), Is.EqualTo(new[] { "tell 4 event_shot" }));

            stage.Scenes.Played[1].End();
            Assert.That(
                stage.Battle.News,
                Is.EqualTo(new[] { "<TakesDamage Gnaw's record 5>", "<TakesDamage Gnaw's record 5>" }));
            Assert.That(stage.Noted("tell"), Is.EqualTo(new[] { "tell 4 event_shot", "tell 3 event_shot" }));
        }

        // Whatever it did to others, and also when it was meant well.
        [Test]
        public void WithoutHarmItHasMissed()
        {
            var stage = new CastStage();
            Fighter tam = stage.Add("Tam", Side.Friend, "character_tam", 5);
            stage.Reach(tam);
            stage.Cast(stage.Ora);
            stage.EndMain();
            stage.EndRest();
            Assert.That(tam.Member.Health, Is.EqualTo(35f));
            Assert.That(stage.Battle.News, Is.EqualTo(new[] { "<Missed>", "<Missed>" }));
            Assert.That(stage.Noted("tell"), Is.Empty);
        }

        // What the entry asks for must not begin while they are free already.
        [Test]
        public void TheTwoAreBusyUntilTheLastEntryIsTold()
        {
            var stage = new CastStage();
            string busy = null;
            stage.Ground.Telling = () => busy = stage.Busy;
            stage.Cast(stage.Gnaw);
            stage.EndMain();
            stage.EndRest();
            Assert.That(busy, Is.EqualTo("Gnaw Vex"));
            Assert.That(stage.Busy, Is.Empty);
        }

        [Test]
        public void WhoHasLostHisSpotHasNoEntry()
        {
            var stage = new CastStage();
            stage.Cast(stage.Gnaw);
            stage.EndMain();
            stage.Gnaw.Spot = null;
            stage.EndRest();
            Assert.That(stage.Noted("tell"), Is.Empty);
            Assert.That(stage.Ended, Is.EqualTo(1));
        }

        [Test]
        public void DeathDoesNotEndItEarly()
        {
            var stage = new CastStage();
            stage.Magic.HasArea = true;
            stage.Ground.Around.AddRange(new[] { stage.Vex, stage.Nib });
            CastStage.Put(stage.Vex, "nuts");
            stage.Vex.Member.Health = stage.Gnaw.Member.Health = stage.Nib.Member.Health = 1f;
            stage.Cast(stage.Gnaw);
            Assert.That(stage.Battle.Fighters.Count(one => one.IsDead), Is.EqualTo(3));
            stage.EndMain();
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5 Vex:5 Nib:5"));
            Assert.That(stage.Names("m1fx_poison-01_"), Has.Length.EqualTo(74));
            Assert.That(stage.Ended, Is.Zero);
            stage.EndRest();
            Assert.That(stage.Ended, Is.EqualTo(1));
        }

        [Test]
        public void SecondScriptsCanBeMissing()
        {
            var stage = new CastStage();
            stage.Data.Scripts.Remove("mystech/m1fx_poison-01_secondary");
            stage.Reach(stage.Nib);
            stage.Cast(stage.Gnaw);
            stage.EndMain();
            Assert.That(stage.Ended, Is.EqualTo(1));
            Assert.That(stage.Battle.News, Has.Count.EqualTo(2));
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5 Nib:5"));
        }

        [Test]
        public void NextOneCanBeginAsItEnds()
        {
            var stage = new CastStage();
            stage.Cast(stage.Gnaw, () =>
            {
                Assert.That(stage.Busy, Is.Empty);
                stage.Cast(stage.Nib);
            });
            stage.EndMain();
            stage.EndRest();
            Assert.That(stage.Busy, Is.EqualTo("Nib Vex"));
            Assert.That(stage.ToRise, Is.EqualTo("Nib:5"));
            stage.EndMain();
            stage.EndRest();
            Assert.That(stage.Ended, Is.EqualTo(1));
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5 Nib:5"));
        }

        [Test]
        public void StopEndsItWhileTheMainScriptPlays()
        {
            var stage = new CastStage();
            stage.Battle.ToRise.Add(new Rising(stage.Nib, "of another", RisingKind.Harm));
            stage.Cast(stage.Gnaw);
            stage.Spells.Stop();
            Assert.That(stage.Scenes.Played[0].IsPlaying, Is.False);
            Assert.That(stage.Busy, Is.Empty);
            Assert.That(stage.ToRise, Is.EqualTo("Nib:of another"));
            Assert.That(stage.Rising, Is.Empty);
            Assert.That(stage.Ended, Is.Zero);
        }

        [Test]
        public void LaterItGoesOnToItsEndAfterStop()
        {
            var stage = new CastStage();
            stage.Cast(stage.Gnaw);
            stage.EndMain();
            stage.Spells.Stop();
            Assert.That(stage.Scenes.Played[1].IsPlaying, Is.True);
            stage.EndRest();
            Assert.That(stage.Battle.News, Is.EqualTo(new[] { "<TakesDamage Gnaw's record 5>" }));
            Assert.That(stage.Busy, Is.Empty);
            Assert.That(stage.Noted("tell"), Is.Empty);
            Assert.That(stage.Ended, Is.Zero);
        }

        // The entry of a spot can decide the battle.
        [Test]
        public void StopCanComeOutOfAnEntry()
        {
            var stage = new CastStage();
            stage.Reach(stage.Nib);
            stage.Ground.Telling = () => stage.Spells.Stop();
            stage.Cast(stage.Gnaw);
            stage.EndMain();
            stage.EndRest();
            Assert.That(stage.Noted("tell"), Has.Length.EqualTo(1));
            Assert.That(stage.Battle.News, Has.Count.EqualTo(2));
            Assert.That(stage.Busy, Is.Empty);
            Assert.That(stage.Ended, Is.Zero);
        }

        // A blow stops the scenes, and nobody says so.
        [Test]
        public void WhoStopsTheScenesEndsIt()
        {
            var stage = new CastStage();
            stage.Cast(stage.Gnaw);
            stage.Scenes.StopAll();
            stage.Battle.ToRise.Add(new Rising(stage.Nib, "of a blow", RisingKind.Harm));
            stage.Scenes.Fight.ShowDamage();
            Assert.That(stage.Rising, Is.EqualTo("Nib:of a blow"));
            Assert.That(stage.Busy, Is.Empty);
            stage.Scenes.Fight.Spread(5f);
            Assert.That(stage.Noted("spread"), Has.Length.EqualTo(1));
            Assert.That(stage.Ended, Is.Zero);
        }

        [Test]
        public void TickNotesThatItWasStopped()
        {
            var stage = new CastStage();
            stage.Cast(stage.Gnaw);
            stage.Spells.Tick();
            Assert.That(stage.Busy, Is.EqualTo("Gnaw Vex"));
            stage.Scenes.StopAll();
            stage.Spells.Tick();
            Assert.That(stage.Busy + stage.ToRise, Is.Empty);
        }

        // Its turn was ended from outside.
        [Test]
        public void NextSpellEndsOneWithItsMainScript()
        {
            var stage = new CastStage();
            stage.Cast(stage.Gnaw);
            int ended = 0;
            stage.Spells.Cast(Turn.Spell(stage.Vex, stage.Nib, 0, 1), () => ended++);
            Assert.That(stage.Busy, Is.EqualTo("Nib Vex"));
            Assert.That(stage.ToRise, Is.EqualTo("Nib:5"));
            stage.EndMain();
            stage.EndRest();
            Assert.That((stage.Ended, ended), Is.EqualTo((0, 1)));
        }

        [Test]
        public void NextBattleForgetsWhatStillPlays()
        {
            var stage = new CastStage();
            stage.Cast(stage.Gnaw);
            stage.EndMain();
            stage.Spells.Show(new EffectTick(stage.Nib, "burn", 1), stage.End);
            int news = stage.Battle.News.Count;
            stage.Spells.Begin(stage.Story, stage.MakeBattle(), stage.Ground);
            stage.EndRest();
            Assert.That(stage.Ended, Is.Zero);
            Assert.That(stage.Noted("tell"), Is.Empty);
            Assert.That(stage.Battle.News, Has.Count.EqualTo(news));
        }
    }
}

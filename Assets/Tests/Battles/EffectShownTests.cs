using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>How it is shown that an effect has worked on somebody.</summary>
    public sealed class EffectShownTests
    {
        [Test]
        public void ItIsSaidAndSeenAtOnce()
        {
            var stage = new CastStage();
            CastStage.Put(stage.Ora, "see_hp");
            stage.Gnaw.Member.Health = 30f;
            stage.Spells.Show(new EffectTick(stage.Gnaw, "burn", 10), stage.End);
            Assert.That(stage.Battle.News, Is.EqualTo(new[] { "<TakesDamage Gnaw's record 10>" }));
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:10"));
            Assert.That(stage.Noted("look"), Is.EqualTo(new[] { "look at 3" }));
            Assert.That(stage.Busy, Is.EqualTo("Gnaw"));
            Assert.That(stage.Battle.Stops, Is.EqualTo(1));
            Assert.That(stage.Gnaw.ToldHealth, Is.EqualTo(40f));

            SceneOrder order = stage.Scenes.Played.Single().Order;
            Assert.That(order.Script, Is.EqualTo("mystech/m1fx_burn-01_secondary"));
            Assert.That((order.IsAmbient, order.GlidesBack, order.Loops), Is.EqualTo((true, false, false)));
            Assert.That((order.Source, order.Target), Is.EqualTo((stage.Gnaw.Body, stage.Gnaw.Body)));
        }

        [Test]
        public void TimeGoesOnWithTheEndOfTheScript()
        {
            var stage = new CastStage();
            stage.Gnaw.Member.Health = 30f;
            stage.Spells.Show(new EffectTick(stage.Gnaw, "burn", 10), () =>
            {
                Assert.That((stage.Busy, stage.Battle.Stops), Is.EqualTo((string.Empty, 0)));
                stage.End();
            });
            Assert.That(stage.Ended, Is.Zero);
            stage.EndRest();
            Assert.That(stage.Ended, Is.EqualTo(1));
            Assert.That(stage.Gnaw.ToldHealth, Is.EqualTo(30f));
        }

        [Test]
        public void ZeroIsShownToo()
        {
            var stage = new CastStage();
            stage.Gnaw.Spot = null;
            stage.Spells.Show(new EffectTick(stage.Gnaw, "poison", 0), stage.End);
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:0"));
            Assert.That(stage.Noted("look"), Is.Empty);
        }

        // There is no script of his own, so it is over at once.
        [Test]
        public void OneCanHaveScriptsOfHisOwn()
        {
            var stage = new CastStage();
            Fighter queen = stage.Add("Queen", Side.Enemy, "monster_queen", 5, "mystech_2nd_override", "1");
            stage.Spells.Show(new EffectTick(queen, "burn", 3), stage.End);
            Assert.That(
                stage.Scenes.Played.Single().Name, Is.EqualTo("battle/monster_queen/m1fx_burn-01_secondary"));
            Assert.That((stage.Ended, stage.Battle.Stops, stage.Busy), Is.EqualTo((1, 0, string.Empty)));
        }

        [Test]
        public void SeveralCanBeShownAtOnce()
        {
            var stage = new CastStage();
            stage.Spells.Show(new EffectTick(stage.Gnaw, "burn", 3), stage.End);
            stage.Spells.Show(new EffectTick(stage.Gnaw, "poison", 4), stage.End);
            Assert.That(stage.Battle.Stops, Is.EqualTo(2));
            stage.Scenes.Played[1].End();
            Assert.That((stage.Ended, stage.Battle.Stops, stage.Busy), Is.EqualTo((1, 1, string.Empty)));
            stage.Scenes.Played[0].End();
            Assert.That((stage.Ended, stage.Battle.Stops), Is.EqualTo((2, 0)));
        }

        // A dialog has let the time go on already.
        [Test]
        public void TimeIsNotLetGoTwice()
        {
            var stage = new CastStage();
            stage.Spells.Show(new EffectTick(stage.Gnaw, "burn", 3), stage.End);
            stage.Battle.Stops = 0;
            stage.EndRest();
            Assert.That(stage.Battle.Stops, Is.Zero);
        }

        [Test]
        public void AfterStopOnlyItsThenIsLeftOut()
        {
            var stage = new CastStage();
            stage.Gnaw.Member.Health = 30f;
            stage.Spells.Show(new EffectTick(stage.Gnaw, "burn", 10), stage.End);
            stage.Spells.Stop();
            stage.EndRest();
            Assert.That((stage.Ended, stage.Battle.Stops, stage.Busy), Is.EqualTo((0, 0, string.Empty)));
            Assert.That(stage.Gnaw.ToldHealth, Is.EqualTo(30f));
        }
    }
}

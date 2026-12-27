using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>The use of things that the party carries, and of what is at a spot.</summary>
    public sealed class DeedItemTests
    {
        [Test]
        public void AnItemWorksAtOnceAndIsShownByTwoScripts()
        {
            DeedStage stage = Carrying("Salve", "add_hp=30.9");
            stage.Use("Salve", stage.Nib);

            Assert.That(
                stage.Diary, Is.EqualTo(new[] { "put on Nib add_hp=30.9 for good", "play battle/items/item_use" }));
            Assert.That(stage.Data.Carried, Is.Empty);
            Assert.That(stage.Battle.Busy, Is.EquivalentTo(new[] { stage.Vex, stage.Nib }));
            Assert.That(stage.Scenes.Last.Order.IsAmbient, Is.False);
            Assert.That(stage.Scenes.Last.Order.Source, Is.SameAs(stage.Vex.Body));
            Assert.That(stage.Scenes.Last.Order.Target, Is.SameAs(stage.Nib.Body));

            stage.Diary.Clear();
            stage.Scenes.Last.End();
            Assert.That(stage.Diary, Is.EquivalentTo(new[] { "look at 3", "play items/shine" }));
            Assert.That(stage.Scenes.Last.Order.IsAmbient, Is.True);
            Assert.That(stage.Scenes.Last.Order.Source, Is.SameAs(stage.Nib.Body));
            Assert.That(stage.Scenes.Last.Order.Target, Is.SameAs(stage.Nib.Body));
            Assert.That(stage.Rising, Is.Empty);
            Assert.That(stage.Ended, Is.EqualTo(0));

            stage.Scenes.Last.End();
            Assert.That(stage.Rising, Is.EqualTo("(Nib:30)"));
            Assert.That(stage.Noted("tell"), Is.EqualTo(new[] { "tell 3 event_shot" }));
            Assert.That(stage.Battle.News, Is.Empty);
            Assert.That(stage.Battle.Busy, Is.Empty);
            Assert.That(stage.Nib.ToldHealth, Is.EqualTo(stage.Nib.Member.Health));
            Assert.That(stage.Ended, Is.EqualTo(1));
        }

        [TestCase("burn=2;add_nrg=32;add_hp=5", "", "(Vex:32)")]
        [TestCase("burn=2;add_nrg=32;add_hp=5", "add_nrg", "(Vex:5)")]
        [TestCase("hp=200;burn=50", "", "Vex:200")]
        [TestCase("burn=1;slow=1", "", "")]
        public void TheNumberIsWhatItReallyDid(string effects, string inVain, string rising)
        {
            DeedStage stage = Carrying("Salve", effects);
            stage.Blows.InVain.Add(inVain);
            stage.Use("Salve", stage.Vex);
            EndBoth(stage);

            Assert.That(stage.Rising, Is.EqualTo(rising));
        }

        [Test]
        public void WhatIsGoneCannotBeUsed()
        {
            DeedStage stage = Carrying("Salve", "add_hp=30");
            stage.Use("Salve", stage.Vex);
            EndBoth(stage);
            stage.Diary.Clear();
            stage.Use("Salve", stage.Vex);

            Assert.That(stage.Diary, Is.Empty);
            Assert.That(stage.Ended, Is.EqualTo(2));
        }

        [Test]
        public void ItBringsBackTheDead()
        {
            DeedStage stage = Carrying("Tear", "resurrect=1;add_hp=9");
            Fighter pim = Fallen(stage, "Pim");
            stage.Use("Tear", pim);

            Assert.That(pim.HasFallen, Is.False);
            Assert.That(pim.Gauge, Is.EqualTo(0f));
            Assert.That(pim.SecondsDead, Is.EqualTo(0f));
            Assert.That(
                stage.Noted("raise", "tell", "play"), Is.EqualTo(new[] { "raise Pim", "play battle/items/item_use" }));
            stage.Scenes.Last.End();
            Assert.That(stage.Scenes.Last.Name, Is.EqualTo("items/shine"));
        }

        [TestCase("Salve", "add_hp=9", true)]
        [TestCase("Tear", "resurrect=1;add_hp=9", false)]
        public void OtherwiseNobodyIsBroughtBack(string item, string effects, bool isDead)
        {
            DeedStage stage = Carrying(item, effects);
            Fighter pim = Fallen(stage, "Pim");
            pim.Member.Health = isDead ? 0f : 5f;
            stage.Use(item, pim);

            Assert.That(pim.Gauge, Is.EqualTo(0.5f));
            Assert.That(stage.Noted("raise", "tell"), Is.Empty);
        }

        [TestCase("resurrect=1;add_hp=9", "items/shine_democratus")]
        [TestCase("add_hp=9", "items/shine")]
        public void OneRisesInHisOwnWay(string effects, string script)
        {
            DeedStage stage = Carrying("Tear", effects);
            var record = stage.Data.Add("democratus");
            var big = new Fighter(new Overdue.Stories.Member("Democratus"), record, Side.Party, 77, null)
            {
                Spot = stage.Spot(4), Body = stage.Level.Add(DeedData.Words("classname", "character_democratus")),
            };
            stage.Battle.Fighters.Add(big);
            stage.Use("Tear", big);
            stage.Scenes.Last.End();

            Assert.That(stage.Scenes.Last.Name, Is.EqualTo(script));
        }

        [Test]
        public void ItIsOverWhenTheScenesStop()
        {
            DeedStage stage = Carrying("Salve", "add_hp=30");
            stage.Use("Salve", stage.Nib);
            stage.Do(stage.Gnaw, MoveKind.Beat, 1);

            Assert.That(stage.Battle.Busy, Is.EquivalentTo(new[] { stage.Gnaw, stage.Vex }));
            stage.Scenes.Last.End();
            Assert.That(stage.Rising, Is.EqualTo("Vex:5"));
            Assert.That(stage.Ended, Is.EqualTo(1), "that of the blow");
        }

        [Test]
        public void WhatIsShownOnHimComesToItsEndAfterTheBattle()
        {
            DeedStage stage = Carrying("Salve", "add_hp=30");
            stage.Use("Salve", stage.Nib);
            stage.Scenes.Last.End();
            stage.Deeds.Stop();
            stage.Scenes.Last.End();

            Assert.That(stage.Rising, Is.EqualTo("(Nib:30)"));
            Assert.That(stage.Battle.Busy, Is.Empty);
            Assert.That(stage.Nib.ToldHealth, Is.EqualTo(stage.Nib.Member.Health));
            Assert.That(stage.Noted("tell"), Is.Empty);
            Assert.That(stage.Ended, Is.EqualTo(0));
        }

        [Test]
        public void WhatIsAtASpotIsUpToTheDialogs()
        {
            var stage = new DeedStage();
            double user = 0.0;
            stage.Course.Telling = () => user = stage.Course.Number("@useent");
            stage.Deeds.Do(Turn.Use(stage.Vex, stage.Spot(4)), stage.End);

            Assert.That(user, Is.EqualTo(stage.Vex.Body.Number), "the entry can ask for him");
            Assert.That(stage.Diary, Is.EqualTo(new[] { "tell 4 event_use" }));
            Assert.That(stage.Ended, Is.EqualTo(1));
        }

        private static DeedStage Carrying(string item, string effects)
        {
            var stage = new DeedStage();
            stage.Data.Add(item, "effect", effects, "use_script", "items/shine");
            stage.Data.Carried.Add(item);
            return stage;
        }

        private static Fighter Fallen(DeedStage stage, string name)
        {
            Fighter one = stage.Add(name, Side.Party, "character_pim", 4);
            one.Member.Health = 0f;
            one.HasFallen = true;
            one.Gauge = 0.5f;
            one.SecondsDead = 3f;
            return one;
        }

        private static void EndBoth(DeedStage stage)
        {
            stage.Scenes.Last.End();
            stage.Scenes.Last.End();
        }
    }
}

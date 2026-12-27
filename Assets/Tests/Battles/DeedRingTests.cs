using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>What spreads from the one who strikes at all, and how the numbers wait for it.</summary>
    public sealed class DeedRingTests
    {
        [Test]
        public void ItShowsTheNumberOfEachWhomItComesTo()
        {
            DeedStage stage = Sweep("all");
            stage.Tick(9);
            Assert.That(stage.Rising, Is.Empty);

            // 50 units a second. Gnaw is 19 away, of which 15 are up, and Nib 41.
            stage.Scenes.Fight.Spread(50f);
            stage.Tick(3);
            Assert.That(stage.Rising, Is.Empty);
            stage.Tick();
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:7"));
            stage.Tick(4);
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:7"));
            stage.Tick();
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:7 Nib:8"));
            Assert.That(stage.Noted("hear"), Is.EqualTo(new[]
            {
                $"hear battle/monster_rat/monster_rat_pain.wav from {stage.Gnaw.Body.Number} at 0.5",
                $"hear battle/monster_rat/monster_rat_pain.wav from {stage.Nib.Body.Number} at 0.5",
            }));

            stage.Scenes.Last.End();
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:7 Nib:8"));
            Assert.That(stage.Battle.ToRise, Is.Empty);
            Assert.That(stage.Gnaw.ToldHealth, Is.EqualTo(stage.Gnaw.Member.Health));
            Assert.That(stage.Ended, Is.EqualTo(1));
        }

        [Test]
        public void ItCanEndBeforeItHasComeToAll()
        {
            DeedStage stage = Sweep("all");
            stage.Scenes.Fight.Spread(1f);
            stage.Tick(500);
            stage.Scenes.Last.End();

            Assert.That(stage.Rising, Is.Empty, "ten seconds are ten units");
            Assert.That(stage.Battle.ToRise, Is.Empty);
        }

        [Test]
        public void HeWhoHasNoNumberCriesToo()
        {
            DeedStage stage = Sweep("all", 0);
            stage.Scenes.Fight.Spread(1000f);
            stage.Tick();

            Assert.That(stage.Rising, Is.EqualTo("Nib:8"));
            Assert.That(stage.Noted("hear"), Has.Length.EqualTo(2));
        }

        [TestCase("all", "Gnaw:7")]
        [TestCase("point", "")]
        public void TheMomentToShowOnlyEndsIt(string type, string byRing)
        {
            DeedStage stage = Sweep(type);
            stage.Scenes.Fight.Spread(50f);
            stage.Tick(5);
            stage.Gnaw.ToldHealth = -1f;
            stage.Scenes.Fight.ShowDamage();
            stage.Tick(50);
            Assert.That(stage.Rising, Is.EqualTo(byRing));
            Assert.That(stage.Gnaw.ToldHealth, Is.EqualTo(-1f));

            stage.Scenes.Last.End();
            Assert.That(stage.Rising, Is.EqualTo($"{byRing} Gnaw:3 Gnaw:7 Nib:8".TrimStart()));
            Assert.That(stage.Battle.Rising, Is.Unique, "what rises once more is a new one, with an age of its own");
        }

        [Test]
        public void TheRingOfOneDeedIsNothingToTheNext()
        {
            DeedStage stage = Sweep("all");
            stage.Scenes.Fight.Spread(1f);
            stage.Scenes.Last.End();
            stage.Scenes.Fight.Spread(1f);
            stage.Strike(stage.Gnaw);
            stage.Scenes.Fight.ShowDamage();

            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5"));
        }

        // Vex sweeps: first Gnaw alone is struck, then all around, and nothing is shown yet.
        private static DeedStage Sweep(string type, int harm = 7)
        {
            var stage = new DeedStage();
            stage.Data.Add("Sweep", "attack_type", type, "effect", "radial=2000", "script", "skills/sweep");
            stage.Vex.Body.PutAt(new Vector3(100f, 0f, 0f), Vector3.Zero);
            stage.Gnaw.Body.PutAt(new Vector3(100f, 12f, 15f), Vector3.Zero);
            stage.Nib.Body.PutAt(new Vector3(141f, 0f, 0f), Vector3.Zero);
            stage.Ground.Around.AddRange(new[] { stage.Gnaw, stage.Nib });
            foreach (int damage in new[] { 3, harm, 8 })
            {
                stage.Blows.Results.Enqueue(new BlowResult(true, damage));
            }

            stage.Skill("Sweep", stage.Gnaw);
            return stage;
        }
    }
}

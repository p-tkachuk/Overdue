using NUnit.Framework;
using Overdue.Battles;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Whoever a script marks waits until somebody comes into the battle who needs a body.</summary>
    public sealed class DeedMarkTests
    {
        private DeedStage stage;

        [SetUp]
        public void SetUp() => stage = new DeedStage();

        [Test]
        public void OneCanBeMarkedLongBeforeSomebodyComes()
        {
            Entity egg = Make();
            stage.Do(stage.Gnaw, MoveKind.Beat, 1);
            stage.Scenes.Fight.Mark(egg);
            stage.Scenes.Last.End();

            Assert.That(Come(), Is.SameAs(egg));
            Assert.That(Come(), Is.Null, "He waits for nobody any more.");
        }

        [Test]
        public void OfSomeWhoWaitTheFirstInTheLevelIsTaken()
        {
            Entity first = Make(), second = Make(), third = Make();
            stage.Scenes.Fight.Mark(third);
            stage.Scenes.Fight.Mark(first);
            stage.Scenes.Fight.Mark(second);
            stage.Scenes.Fight.Mark(first);

            Assert.That(Come(), Is.SameAs(first));
            Assert.That(Come(), Is.SameAs(second));
            Assert.That(Come(), Is.SameAs(third));
            Assert.That(Come(), Is.Null, "Nobody waits twice.");
        }

        [Test]
        public void AlsoBeforeTheOneWhomHisOwnScriptMakes()
        {
            Entity waits = Make(), own = Make();
            stage.Scenes.Fight.Mark(waits);

            Assert.That(Come(own), Is.SameAs(waits));
            Assert.That(Come(), Is.SameAs(own));
        }

        [Test]
        public void WhoHasLeftTheLevelIsNotTaken()
        {
            Entity gone = Make(), stays = Make();
            stage.Scenes.Fight.Mark(gone);
            stage.Scenes.Fight.Mark(stays);
            stage.Level.Remove(gone);

            Assert.That(Come(), Is.SameAs(stays));
            Assert.That(Come(), Is.Null);
        }

        [Test]
        public void OneWhoHasABodyAlreadyTakesNobody()
        {
            Entity waits = Make();
            stage.Scenes.Fight.Mark(waits);
            Fighter brood = stage.Add("Brood", Side.Enemy, "monster_rat", 4);
            Entity own = brood.Body;
            stage.Deeds.Bring(brood, "battle/rat/comes", stage.End);
            stage.Scenes.Last.End();

            Assert.That(brood.Body, Is.SameAs(own));
            Assert.That(Come(), Is.SameAs(waits));
        }

        [Test]
        public void ItHoldsForAScriptThatCannotBePlayedToo()
        {
            Entity waits = Make();
            stage.Scenes.Fight.Mark(waits);
            stage.Scenes.Missing.Add("battle/rat/comes");

            Assert.That(Come(), Is.SameAs(waits));
        }

        private Entity Make() => stage.Level.Add(DeedData.Words("classname", "monster_rat"));

        /// <summary>Somebody without a body is brought by a script.</summary>
        /// <param name="made">Whom that script marks; null for nobody.</param>
        /// <returns>His body when it is said that he is there.</returns>
        private Entity Come(Entity made = null)
        {
            Fighter brood = stage.Add("Brood", Side.Enemy, "monster_rat", 4);
            stage.Level.Remove(brood.Body);
            brood.Body = null;
            Entity body = null;
            stage.Deeds.Bring(brood, "battle/rat/comes", () => body = brood.Body);
            if (stage.Scenes.Last.IsPlaying)
            {
                if (made != null)
                {
                    stage.Scenes.Fight.Mark(made);
                }

                stage.Scenes.Last.End();
            }

            return body;
        }
    }
}

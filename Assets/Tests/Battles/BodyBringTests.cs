using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>How somebody comes into a battle.</summary>
    internal sealed class BodyBringTests
    {
        private static readonly Vector3 SOMEWHERE = new Vector3(300f, 40f, 5f);

        [Test]
        public void ThePartyIsInTheLevelAlready()
        {
            var stage = new BodyStage();
            stage.AddToLevel("character_oona", SOMEWHERE);
            stage.Oona.Animation.Ask(new Act("wave_a", ActKind.Loop));

            Fighter leader = stage.Bring(stage.Member("Vex")), oona = stage.Bring(stage.Member("Oona"));
            Fighter tully = stage.Bring(stage.Member("Tully"));

            Assert.AreSame(stage.Vex, leader.Body);
            Assert.AreSame(stage.Oona, oona.Body);
            Assert.AreSame(stage.Tully, tully.Body, "He walks behind nobody, but is there.");
            Assert.AreEqual(Driver.Battle, stage.Oona.Driver);
            Assert.AreEqual(1, stage.Oona.Animation.Asked.Count, "What the opening has her play goes on.");
            Assert.IsEmpty(stage.Log);
        }

        [Test]
        public void OfTwoOfAClassTheOneWhoWalksWithThePartyIsMeant()
        {
            var stage = new BodyStage();
            Entity first = stage.Level.Leader;
            Entity second = stage.AddToLevel("character_vex", SOMEWHERE);
            Entity third = stage.AddToLevel("character_brill", SOMEWHERE);
            stage.Level.Leader = second;
            stage.Level.Companions[0] = third;
            stage.Level.Companions[1] = null;

            Assert.AreSame(second, stage.Bring(stage.Member("vex")).Body);
            Assert.AreSame(third, stage.Bring(stage.Member("brill")).Body);
            Assert.AreEqual(Driver.Nobody, first.Driver);
        }

        [Test]
        public void OneOfThePartyWhoIsNotInTheLevelStaysAway()
        {
            var stage = new BodyStage();
            Fighter who = stage.Member("Zed");

            Assert.IsFalse(stage.Stage.Bring(who));
            Assert.IsNull(who.Body);
            Assert.AreEqual(1, stage.Log.Count);
            Assert.IsEmpty(stage.Made);
        }

        [Test]
        public void WhoWaitsInTheMapIsTakenFromThere()
        {
            var stage = new BodyStage();
            string[][] others =
            {
                new[] { "battlegroupname", "cellar2", "message", "left" },
                new[] { "battlegroupname", "cellar1", "message", "right" },
                new[] { "message", "left" },
            };
            foreach (string[] words in others)
            {
                stage.AddToLevel("monster_rat", SOMEWHERE, words);
            }

            stage.AddToLevel("monster_dog", SOMEWHERE, "battlegroupname", "cellar1", "message", "left");
            stage.Level.Add(null);
            Entity rat = stage.AddToLevel("Monster_Rat", SOMEWHERE, "battlegroupname", "Cellar1", "message", "LEFT");
            stage.AddToLevel("monster_rat", SOMEWHERE, "battlegroupname", "cellar1", "message", "left");
            rat.PutAt(SOMEWHERE, new Vector3(0f, 70f, 0f));

            Fighter who = stage.Bring(stage.Other(
                "rat", null, 10f, "battlegroupname", "cellar1", "targetname", "left", "message", "wrong"));

            Assert.AreSame(rat, who.Body);
            Assert.AreEqual(SOMEWHERE, rat.Place);
            Assert.AreEqual(70f, rat.Angles.Y);
            Assert.AreEqual(Driver.Battle, rat.Driver);
            Assert.IsEmpty(stage.Made);
            Assert.IsEmpty(stage.Log);
        }

        [Test]
        public void WhoIsNotInTheMapAnyMoreIsNotMade()
        {
            var stage = new BodyStage();
            Fighter who = stage.Other("rat", null, 10f, "battlegroupname", "cellar1", "targetname", "left");

            Assert.IsFalse(stage.Stage.Bring(who));
            Assert.IsNull(who.Body);
            Assert.IsEmpty(stage.Made);
            Assert.AreEqual(1, stage.Log.Count);
        }

        [Test]
        public void TheSameBlockTwiceBringsOne()
        {
            var stage = new BodyStage();
            stage.AddToLevel("monster_rat", SOMEWHERE, "battlegroupname", "cellar1", "message", "left");
            string[] words = { "battlegroupname", "cellar1", "targetname", "left", "message", "rats" };

            Assert.IsTrue(stage.Stage.Bring(stage.Other("rat", null, 10f, words)));
            Assert.IsFalse(stage.Stage.Bring(stage.Other("rat", null, 10f, words)));
        }

        [Test]
        public void AnybodyElseIsMadeAtHisBlock()
        {
            var stage = new BodyStage();
            Fighter who = stage.Bring(stage.Other("rat", null, 10f, SOMEWHERE, 90f, "targetname", "left"));

            Assert.AreEqual(new[] { "monster_rat at 300 40 5 facing 0 90 0" }, stage.Made);
            Assert.AreEqual("monster_rat", who.Body.Words["classname"]);
            Assert.AreEqual(SOMEWHERE, who.Body.Place, "He is not let down.");
            Assert.AreEqual(Driver.Battle, who.Body.Driver);
        }

        [Test]
        public void OneOfNoKnownClassCannotBeMade()
        {
            var stage = new BodyStage();
            Fighter who = stage.Other("lost", null, 10f);

            Assert.IsFalse(stage.Stage.Bring(who));
            Assert.IsNull(who.Body);
            Assert.AreEqual(1, stage.Log.Count);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TheWordsOfTheBlockBecomeHis(bool isInMap)
        {
            var stage = new BodyStage();
            Entity rat = stage.AddToLevel(
                "monster_rat", SOMEWHERE, "battlegroupname", "cellar1", "message", "left", "sequence", "1:2",
                "target", "door");
            rat.Animation.TakeAsOwn("sleep_a");
            string[] words = { "targetname", "left", "message", "rats", "sequence", "3", "battlegroupname", "cellar1" };

            Entity body = stage.Bring(stage.Other("rat", null, 10f, isInMap ? words : words[..6])).Body;

            Assert.AreEqual("left", body.Words["targetname"]);
            Assert.AreEqual("rats", body.Words["message"]);
            Assert.IsFalse(body.Animation.IsAsked, "He plays nothing any more.");
            Assert.IsTrue(body.Look.ScalesWhole);
            body.Words.TryGetValue("sequence", out string entry);
            Assert.AreEqual(isInMap ? "1:2" : null, entry);
            if (isInMap)
            {
                Assert.AreEqual("sleep_a", body.Animation.Own, "He stands as before while the opening is shown.");
                Assert.AreEqual("door", body.Words["target"]);
            }
        }

        [Test]
        public void ALongerSequenceBecomesHisToo()
        {
            var stage = new BodyStage();
            Assert.AreEqual(
                "4:20", stage.Bring(stage.Other("rat", null, 10f, "sequence", "4:20")).Body.Words["sequence"]);
        }

        [Test]
        public void WhoHasNeitherBlockNorBodyDoesNotCome()
        {
            var stage = new BodyStage();
            stage.AddSpot(1, SOMEWHERE);

            Assert.IsFalse(stage.Stage.Bring(stage.Late("rat", stage.Spot(1))));
            Assert.IsEmpty(stage.Made);
            Assert.AreEqual(1, stage.Log.Count);
        }

        [Test]
        public void WhomAScriptHasMadeStaysWhereItLeftHim()
        {
            var stage = new BodyStage();
            stage.AddSpot(1, SOMEWHERE, 45f);
            Fighter who = stage.Late("rat", stage.Spot(1), stage.AddToLevel("monster_rat", new Vector3(310f, 41f, 9f)));
            who.Body.Stops = Stops.Nothing;
            who.Body.Animation.Ask(new Act("roar_a", ActKind.Once));

            Assert.IsTrue(stage.Stage.Bring(who));

            Assert.AreEqual(new Vector3(310f, 41f, 0.03125f), who.Body.Place);
            Assert.AreEqual(new Vector3(0f, 45f, 0f), who.Body.Angles);
            Assert.AreEqual(Vector3.Zero, who.Body.Look.Offset);
            Assert.AreEqual(Stops.Box, who.Body.Stops);
            Assert.AreEqual(Driver.Battle, who.Body.Driver);
            Assert.AreEqual(1, who.Body.Animation.Asked.Count, "What the script has him play goes on.");
            Assert.AreEqual(new[] { $"stop {who.Body.Number}" }, stage.Walks.Asked);
            Assert.IsEmpty(stage.Made);
        }

        [Test]
        public void OneWhoCannotMoveIsDrawnWhereTheScriptLeftHim()
        {
            var stage = new BodyStage();
            stage.AddSpot(1, new Vector3(300f, 40f, 5f), 45f);
            Entity body = stage.AddToLevel("monster_tree", new Vector3(310f, 41f, 9f));
            body.PutAt(body.Place, new Vector3(0f, 200f, 0f));
            stage.Level.Ticks++;

            stage.Bring(stage.Late("tree nomove", stage.Spot(1), body));

            Assert.AreEqual(new Vector3(300f, 40f, 5f), body.Place);
            Assert.AreEqual(body.Place, body.PlaceBefore, "He does not slide there.");
            Assert.AreEqual(new Vector3(10f, 1f, 0.03125f - 5f), body.Look.Offset);
            Assert.AreEqual(200f, body.Angles.Y);
        }
    }
}

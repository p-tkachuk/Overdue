using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>Where a script puts those whom its actors have, and where a scene looks from.</summary>
    public sealed class ScenePlaceTests
    {
        private static readonly Vector3 HERE = new Vector3(100f, 200f, 50f);
        private static readonly Vector3 ALONG = new Vector3(100f, 0f, 0f);

        /// <summary>Has actor 1 take the clerk, and plays the script beside the game.</summary>
        private static Entity Play(ScriptText script, string orders, out SceneStage stage)
        {
            script.Orders(1, (0f, "linkent=9:1,2;" + orders)).Lasts(5f);
            stage = new SceneStage().Write("first", script).Enter();
            Entity clerk = stage.Add("9:1", "clerk", new Vector3(900f, 0f, 0f));
            stage.Tick();
            stage.PlayBeside("first");
            return clerk;
        }

        [Test]
        public void HeGoesTheActorsWayAndFacesAlongIt()
        {
            Entity clerk = Play(new ScriptText().Walks(1, HERE, HERE + ALONG, 1f), "", out SceneStage stage);
            stage.Tick(3);

            SceneStage.AreNear(clerk.Place, HERE + ALONG * 0.3f);
            SceneStage.AreNear(clerk.PlaceBefore, HERE + ALONG * 0.2f);
            SceneStage.AreNear(clerk.Angles, Vector3.Zero);
        }

        [Test]
        public void HeHasTheActorsAngles()
        {
            Entity clerk = Play(
                new ScriptText().Stands(1, HERE).Stands(2, HERE + new Vector3(0f, 100f, 100f)).LooksAt(1, 2)
                    .Rolls(1, 20f), "", out SceneStage stage);
            stage.Tick();

            SceneStage.AreNear(clerk.Angles, new Vector3(-45f, 90f, 20f), 0.5f);
        }

        [Test]
        public void HisRollCanBeTurnedAboutAndBack()
        {
            Entity clerk = Play(new ScriptText().Stands(1, HERE).Rolls(1, 20f), "antiroll=1", out SceneStage stage);
            stage.Tick();
            Assert.That(clerk.Angles.Z, Is.EqualTo(-20f).Within(0.1f));

            Entity other = Play(new ScriptText().Stands(1, HERE).Rolls(1, 20f), "antiroll=1;antiroll=0", out stage);
            stage.Tick();
            Assert.That(other.Angles.Z, Is.EqualTo(20f).Within(0.1f));
        }

        [Test]
        public void HeGetsTheActorsSizeAndKeepsIt()
        {
            var size = new Vector3(2f, 3f, 0.5f);
            Entity clerk = Play(new ScriptText().Stands(1, HERE).Sized(1, size), "", out SceneStage stage);
            Assert.That(clerk.Look.Scale, Is.EqualTo(size));

            stage.Dialogs.Say("stopambient first");
            Assert.That(clerk.Look.Scale, Is.EqualTo(size));
        }

        [Test]
        public void HeGrowsWithTheActorAndIsDrawnGrowingFromTickToTick()
        {
            Entity clerk = Play(
                new ScriptText().Stands(1, HERE).Grows(1, (0f, new Vector3(1f)), (0.4f, new Vector3(5f))), "",
                out SceneStage stage);
            for (int tick = 0; tick < 4; tick++)
            {
                Vector3 before = clerk.Look.Scale;
                stage.Tick();

                Assert.That(clerk.Look.Scale.X, Is.GreaterThan(before.X));
                Assert.That(clerk.ScaleBefore, Is.EqualTo(before));
            }

            SceneStage.AreNear(clerk.Look.Scale, new Vector3(5f));
        }

        [Test]
        public void HeHasTheSizeWithWhichAScriptBeginsAtOnce()
        {
            var size = new Vector3(3f);
            Entity clerk = Play(new ScriptText().Stands(1, HERE).Sized(1, size), "", out _);

            Assert.That((clerk.ScaleBefore, clerk.Look.Scale), Is.EqualTo((size, size)));
        }

        [Test]
        public void WithoutASizeOfTheScriptHisOwnStays()
        {
            Entity clerk = Play(new ScriptText().Stands(1, HERE), "", out SceneStage stage);
            clerk.Look.Scale = new Vector3(4f);
            stage.Tick();

            Assert.That(clerk.Look.Scale, Is.EqualTo(new Vector3(4f)));
        }

        [Test]
        public void OnTheFloorHeStandsOnItAndUpright()
        {
            Entity clerk = Play(
                new ScriptText().Walks(1, HERE, HERE + ALONG, 1f).Rolls(1, 20f), "floor=1", out SceneStage stage);
            stage.Tick(3);

            Assert.That(clerk.Place.Z, Is.InRange(0f, SceneStage.OVER));
            SceneStage.AreNear(clerk.Place, new Vector3(130f, 200f, 0f));
            Assert.That(clerk.Angles, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void TheFloorCanBeLeftAgain()
        {
            Entity clerk = Play(new ScriptText().Stands(1, HERE), "floor=1;floor=0", out SceneStage stage);
            stage.Tick();

            SceneStage.AreNear(clerk.Place, HERE);
        }

        [TestCase(3f, 3f)]
        [TestCase(5f, 0f)]
        public void HeStepsOnWhatIsUpTo4UnitsAboveTheActor(float height, float expected)
        {
            // One that begins higher he begins inside of, and it stops him no more.
            Entity clerk = Play(
                new ScriptText().Stands(1, new Vector3(100f, 200f, 0f)), "floor=1", out SceneStage stage);
            stage.Build(new Vector3(50f, 150f, -10f), new Vector3(150f, 250f, height));
            stage.Tick();

            Assert.That(clerk.Place.Z, Is.InRange(expected, expected + SceneStage.OVER));
        }

        [TestCase(Matter.Window, true)]
        [TestCase(Matter.PlayerFence, true)]
        [TestCase(Matter.CharacterFence, true)]
        [TestCase(Matter.Water, false)]
        [TestCase(Matter.Mist, false)]
        public void WhatHeStandsOn(Matter matter, bool stops)
        {
            Entity clerk = Play(new ScriptText().Stands(1, HERE), "floor=1", out SceneStage stage);
            stage.Build(new Vector3(50f, 150f, 10f), new Vector3(150f, 250f, 20f), matter);
            stage.Tick();

            float expected = stops ? 20f : 0f;
            Assert.That(clerk.Place.Z, Is.InRange(expected, expected + SceneStage.OVER));
        }

        [Test]
        public void ItIsHisOwnBoxThatStandsThere()
        {
            Entity clerk = Play(new ScriptText().Stands(1, HERE), "floor=1", out SceneStage stage);
            stage.Build(new Vector3(130f, 150f, 0f), new Vector3(230f, 250f, 20f));
            clerk.Lowest = new Vector3(-40f, -40f, -24f);
            clerk.Highest = new Vector3(40f, 40f, 40f);
            stage.Tick();

            Assert.That(clerk.Place.Z, Is.InRange(44f, 44f + SceneStage.OVER));
        }

        [Test]
        public void HeStandsOnWhatAnEarlierActorHasMovedInThatTick()
        {
            // The plate below him has gone on by its whole length with the first tick.
            SceneStage stage = new SceneStage().Write("first", new ScriptText()
                .Walks(1, Vector3.Zero, new Vector3(1200f, 0f, 0f), 1f).Stands(2, HERE)
                .Orders(1, (0f, "linkent=9:3")).Orders(2, (0f, "linkent=9:1;floor=1"))).Enter();
            Entity clerk = stage.Add("9:1", "clerk", HERE);
            stage.AddBody("func_wall", new Vector3(50f, 150f, 0f), new Vector3(150f, 250f, 10f), ("sequence", "9:3"));
            stage.PlayBeside("first");
            Assert.That(clerk.Place.Z, Is.InRange(10f, 10f + SceneStage.OVER));

            stage.Tick();
            Assert.That(clerk.Place.Z, Is.InRange(0f, SceneStage.OVER));
        }

        [Test]
        public void HeDoesNotStandOnSomebody()
        {
            Entity clerk = Play(new ScriptText().Stands(1, HERE), "floor=1", out SceneStage stage);
            stage.Add(null, "clerk", new Vector3(100f, 200f, -30f));
            stage.Tick();

            Assert.That(clerk.Place.Z, Is.InRange(0f, SceneStage.OVER));
        }

        [Test]
        public void HeIsPut500UnitsDownWhereNothingIs()
        {
            var deep = new Vector3(100f, 200f, -1000f);
            Entity clerk = Play(new ScriptText().Stands(1, deep), "floor=1", out SceneStage stage);
            stage.Tick();

            SceneStage.AreNear(clerk.Place, deep - new Vector3(0f, 0f, 500f));
        }

        [TestCase("func_wall", "0", 20f)]
        [TestCase("func_door", "0", 21f)]
        [TestCase("func_door_rotating", "0", 21f)]
        [TestCase("func_train", "0", 21f)]
        [TestCase("func_plat", "0", 21f)]
        [TestCase("func_rotating", "1", 21f)]
        [TestCase("func_rotating", "33", 20f)]
        public void OnWhatCarriesPeopleHeIsAUnitHigher(string name, string flags, float expected)
        {
            Entity clerk = Play(new ScriptText().Stands(1, HERE), "floor=1", out SceneStage stage);
            stage.AddBody(name, new Vector3(50f, 150f, 10f), new Vector3(150f, 250f, 20f), ("spawnflags", flags));
            stage.Tick(2);

            Assert.That(clerk.Place.Z, Is.InRange(expected, expected + SceneStage.OVER));
        }

        [TestCase("rotv=0,30,0", "3 6 9")]
        [TestCase("rota=0,10,0", "1 3 6")]
        [TestCase("rotv=0,30,0;rota=0,10,0", "4 9 15")]
        [TestCase("rota=0,10,0;rotv=0,30,0", "4 9 15")]
        [TestCase("rotv=0,30,0;rotclear", "0 0 0")]
        [TestCase("rotv=0,1200,0", "120 240 0")]
        public void HeTurns(string spin, string expected)
        {
            Entity clerk = Play(new ScriptText().Stands(1, HERE), spin, out SceneStage stage);
            float first = clerk.Angles.Y;
            var turns = new List<int>();
            for (int tick = 0; tick < 3; tick++)
            {
                stage.Tick();
                turns.Add((int)((clerk.Angles.Y - first + 720.5f) % 360f));
            }

            Assert.That(string.Join(" ", turns), Is.EqualTo(expected));
        }

        [Test]
        public void HeTurnsOnTheFloorToo()
        {
            Entity clerk = Play(new ScriptText().Stands(1, HERE), "floor=1;rotv=100,0,0", out SceneStage stage);
            stage.Tick(2);

            Assert.That(clerk.Angles.X, Is.EqualTo(20f).Within(0.1f));
        }

        [Test]
        public void FloorAndSpinCountAlsoWhenTheyWereSetBeforeHeCame()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(1, HERE)
                    .Orders(1, (0f, "floor=1;rotv=100,0,0"), (0.3f, "linkent=9:1,2")).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", HERE);
            stage.PlayBeside("first");
            stage.Tick(4);

            Assert.That(clerk.Place.Z, Is.InRange(0f, SceneStage.OVER));
            Assert.That(clerk.Angles.X, Is.GreaterThan(9f));
        }

        [Test]
        public void ASpinWaitsUntilTheActorHasSomebody()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(1, HERE)
                    .Orders(1, (0f, "rotv=0,100,0"), (0.5f, "linkent=9:1,2")).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", HERE);
            stage.PlayBeside("first");
            stage.Tick(5);
            Assert.That(clerk.Angles.Y, Is.EqualTo(10f).Within(0.1f));

            stage.Tick();
            Assert.That(clerk.Angles.Y, Is.EqualTo(20f).Within(0.1f));
        }

        [Test]
        public void ASpinWaitsAlsoWhenWhomTheActorHadIsGone()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(1, HERE)
                    .Orders(1, (0f, "newent=bird;rotv=0,100,0"), (0.5f, "newent=bird")).Lasts(1f)).Enter();
            stage.PlayBeside("first");
            stage.Tick(2);
            stage.Level.Remove(stage.Level.Entities[1]);
            stage.Tick(3);
            Assert.That(stage.Level.Entities[1].Angles.Y, Is.EqualTo(30f).Within(0.1f));
        }

        [Test]
        public void HeIsPutThereAtOnceInTheTickInWhichTheActorGetsHim()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(1, HERE).Orders(1, (0.3f, "linkent=9:1,2")).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", new Vector3(900f, 0f, 0f));
            stage.PlayBeside("first");
            stage.Tick(3);

            SceneStage.AreNear(clerk.Place, HERE);
            SceneStage.AreNear(clerk.PlaceBefore, HERE);
        }

        [Test]
        public void WithTheSpinItsTurnIsGone()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(1, HERE)
                    .Orders(1, (0f, "linkent=9:1,2;rotv=0,300,0"), (0.4f, "rotclear")).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", HERE);
            stage.PlayBeside("first");
            stage.Tick(2);
            Assert.That(clerk.Angles.Y, Is.EqualTo(60f).Within(0.1f));

            stage.Tick(3);
            Assert.That(clerk.Angles.Y, Is.EqualTo(0f).Within(0.1f));
        }

        [Test]
        public void TheViewIsBetweenTheLastTwoTicks()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Walks(0, HERE, HERE + ALONG, 1f).Field(50f)).Enter();
            stage.Play("first");
            stage.Tick(3);
            SceneStage.AreNear(stage.Eye.Place, HERE + ALONG * 0.2f);
            Assert.That(stage.Eye.FieldOfView, Is.EqualTo(50f).Within(0.1f));

            stage.Frame(0.05f);
            SceneStage.AreNear(stage.Eye.Place, HERE + ALONG * 0.25f);
        }

        [Test]
        public void TheViewTurnsTheShorterWay()
        {
            // The camera looks at one who comes from yaw 170 to yaw -170.
            var from = new Vector3(-98.5f, 17.4f, 0f);
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(0, HERE).LooksAt(0, 1)
                    .Walks(1, HERE + from, HERE + new Vector3(from.X, -from.Y, 0f), 0.1f).Lasts(1f)).Enter();
            stage.Play("first");
            stage.Tick();
            stage.Frame(0.05f);

            Assert.That((stage.Eye.Angles.Y + 360f) % 360f, Is.EqualTo(180f).Within(1f));
        }

        [Test]
        public void TheViewJumpsToAnotherCamera()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(0, -HERE).Walks(1, HERE, HERE + ALONG, 1f)
                    .Camera((0f, 0), (0.3f, 1))).Enter();
            stage.Play("first");
            stage.Tick(2);
            SceneStage.AreNear(stage.Eye.Place, -HERE);

            stage.Tick();
            stage.Frame(0.05f);
            SceneStage.AreNear(stage.Eye.Place, HERE + ALONG * 0.25f);
        }

        [Test]
        public void WhenASceneStartsAgainItsLastCameraIsSeenUntilTheNextTick()
        {
            SceneStage stage = new SceneStage()
                .Write("first", new ScriptText().Stands(0, -HERE).Stands(1, HERE)
                    .Camera((0f, 0), (0.3f, 1)).Lasts(0.5f)).Enter();
            stage.Scenes.Play(new SceneOrder("first") { Loops = true });
            stage.Tick(5);
            SceneStage.AreNear(stage.Eye.Place, HERE);
            stage.Frame(0.05f);
            SceneStage.AreNear(stage.Eye.Place, HERE);

            stage.Frame(0.05f);
            SceneStage.AreNear(stage.Eye.Place, -HERE);
        }
    }
}

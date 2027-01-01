using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using static Overdue.Tests.MoverLevel;

namespace Overdue.Tests
{
    /// <summary>
    /// The record of the things of the second piece holds all too: whoever takes the level up goes on with it.
    /// </summary>
    public sealed class SecondRecordTests
    {
        private static readonly Vector3 HERE = Vector3.Zero;
        private static readonly Vector3 AWAY = new Vector3(600f, 0f, 0f);

        private MoverLevel level;

        [SetUp]
        public void SetUp() => level = new MoverLevel();

        [Test]
        public void AUseThatWaitsComesAtItsTime()
        {
            level.AddRelay("early", "next", "2");
            level.AddZone("trigger_multiple", HERE, "targetname", "next", "sequence", "6:10");
            level.Run.UseNamed("early");
            level.Pass(8);

            level.EnterAgain();

            AssertTook(level.PassUntil(() => level.Requests.Asked.Count > 0), 12);
        }

        [Test]
        public void AZoneGoesOnResting()
        {
            level.AddLeader(HERE);
            level.AddZone("trigger_multiple", HERE, "sequence", "5:10", "wait", "3");
            level.Stay(5);

            level.EnterAgain();
            level.Stay(20);
            Assert.That(level.Requests.Asked, Has.Count.EqualTo(1));

            level.Stay(10);
            Assert.That(level.Requests.Asked, Has.Count.EqualTo(2));
        }

        [Test]
        public void AZoneThatWasWokenStaysAwake()
        {
            Entity leader = level.AddLeader(HERE);
            Entity zone = level.AddZone(
                "trigger_multiple", HERE, "targetname", "here", "sequence", "5:10", "spawnflags", "4");
            zone.Stops = Stops.Nothing;
            level.Run.UseNamed("here");

            level.EnterAgain();
            level.Run.UseNamed("here");

            Assert.That(level.Requests.Asked, Has.Count.EqualTo(1));
        }

        [TestCase("trigger_console", "line battle one")]
        [TestCase("trigger_changelevel", "go town (null)")]
        public void ItIsKnownThatHeIsStillIn(string name, string asked)
        {
            Entity leader = level.AddLeader(AWAY);
            level.AddZone(name, HERE, "command", "battle one", "map", "town");
            level.Stay(2);
            leader.PutAt(HERE, Vector3.Zero);
            level.Stay(5);

            level.EnterAgain();
            level.Stay(20);
            Assert.That(level.Requests.Asked, Is.EqualTo(new[] { asked }));

            leader.PutAt(AWAY, Vector3.Zero);
            level.Stay(5);
            leader.PutAt(HERE, Vector3.Zero);
            level.Stay(5);
            Assert.That(level.Requests.Asked, Is.EqualTo(new[] { asked, asked }));
        }

        [Test]
        public void ALampAndASoundKnowHowTheyAre()
        {
            level.Add("light", "targetname", "lamp", "style", "33");
            Entity speaker = level.Add("target_speaker", "targetname", "lamp", "noise", "hum.wav", "spawnflags", "1");
            speaker.Hum = "hum.wav";
            level.Run.UseNamed("lamp");

            level.EnterAgain();
            level.Run.UseNamed("lamp");

            Assert.That(level.Level.Lights.Out, Is.Empty);
            Assert.That(speaker.Hum, Is.EqualTo("hum.wav"));
        }

        [TestCase(2)]
        [TestCase(6)]
        [TestCase(9)]
        [TestCase(30)]
        public void TheLiftGoesOnWhereItWas(int ticks)
        {
            Vector3[] undisturbed = RideTheLift(ticks, false);
            Vector3[] disturbed = RideTheLift(ticks, true);

            for (int index = 0; index < undisturbed.Length; index++)
            {
                AssertNear(disturbed[index], undisturbed[index], 0.1f);
            }
        }

        [Test]
        public void AButtonComesOutAtItsTime()
        {
            Entity button = level.AddBody("func_button", HERE, new Vector3(10f, 60f, 20f), "angle", "180", "wait", "2");
            level.Use(button);
            level.Pass(10);

            level.EnterAgain();
            level.Pass(20);

            AssertNear(button.Place, HERE);
        }

        // Where it is in each tick, when the level is taken up again after some of them.
        private static Vector3[] RideTheLift(int ticks, bool isDisturbed)
        {
            var level = new MoverLevel();
            Entity lift = level.AddPlatform("func_plat", "origin", "0 0 89", "height", "89");
            lift.PutAt(Vector3.Zero, Vector3.Zero);
            Entity zone = level.Add("lift_zone");
            zone.Lowest = new Vector3(-26f, -26f, 1f);
            zone.Highest = new Vector3(26f, 26f, 98f);
            zone.Stops = Stops.Zone;
            Entity leader = level.AddLeader(new Vector3(0f, 0f, OVER));
            level.Stay(1);
            leader.PutAt(AWAY, Vector3.Zero);
            level.Stay(ticks);
            if (isDisturbed)
            {
                level.EnterAgain();
            }

            return Enumerable.Range(0, 60).Select(_ =>
            {
                level.Pass(1);
                return lift.Place;
            }).ToArray();
        }
    }
}

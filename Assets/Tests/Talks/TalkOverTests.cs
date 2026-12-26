using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Who goes on with what he has to do once his talk is over.</summary>
    public sealed class TalkOverTests
    {
        private TalkStage stage;
        private Entity guard;
        private Entity clerk;

        [SetUp]
        public void SetUp()
        {
            stage = new TalkStage();
            guard = stage.Add("guard", 45f);
            clerk = stage.Add("clerk");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TheLeaderGoesOnWithWhatWaitedForHim(bool isWindowClosed)
        {
            stage.Hero.Walk = new WalkState { Errand = new Errand { Place = new Vector3(500f, 0f, 0f) } };
            stage.Hero.Take(Driver.Walk);
            stage.Begin("guard", "PlayerChar0");
            stage.Tick();

            if (isWindowClosed)
            {
                stage.End("guard", "PlayerChar0");
            }
            else
            {
                stage.Stop("PlayerChar0");
            }

            Assert.That(stage.Hero.Driver, Is.EqualTo(Driver.Walk), "Nobody comes to him again to let go of him.");
        }

        [Test]
        public void AnErrandIsNoWayOfHisOwn()
        {
            stage.Begin("guard", "clerk");
            clerk.Walk = new WalkState { Errand = new Errand { Place = new Vector3(500f, 0f, 0f) } };
            stage.End("guard", "clerk");

            Assert.That(guard.Talk.TurnsBack && clerk.Talk.TurnsBack);
        }

        [Test]
        public void WhoWaitsWhenHisTalkIsOverDoesThat()
        {
            guard.Walk = new WalkState();
            guard.Take(Driver.Walk);
            stage.Begin("guard", "PlayerChar0");
            stage.Tick();
            guard.Walk.StandsUntil = stage.Level.Ticks + 20;
            stage.End("guard", "PlayerChar0");
            stage.Tick();

            Assert.That(guard.Driver, Is.EqualTo(Driver.Walk));
        }

        [Test]
        public void HeTurnsBackToHowHeCameAndNotToHowHeStoodBefore()
        {
            guard.PutAt(guard.Place, new Vector3(0f, 200f, 0f));
            stage.Begin("guard", "clerk");
            stage.Tick(2);
            stage.End("guard", "clerk");
            stage.Tick(TalkStage.TURN);

            Assert.That(guard.Angles.Y, Is.EqualTo(45f).Within(TalkStage.DEGREE));
            Assert.That(guard.HomeYaw, Is.EqualTo(45f));
        }
    }
}

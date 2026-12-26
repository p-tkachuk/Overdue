using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>The commands of the dialogs and of the console.</summary>
    internal sealed class TalkViewLineTests
    {
        private static readonly Vector3 heroMiddle = new Vector3(0f, 0f, 24f);

        [Test]
        public void ItAddsItsCommandsAndNoOthers()
        {
            var stage = new TalkViewStage();
            string[] both = { "cam_anoxmariomode", "cam_restore", "caminit", "camkill" };
            Assert.That(stage.Console.Names, Is.EquivalentTo(both));
            Assert.That(stage.Dialogs.Names, Is.EquivalentTo(new[]
            {
                "cam_anoxmariomode", "cam_restore", "caminit", "camkill", "cam_from", "cam_from_edictnumber", "cam_set",
                "cam_to", "cam_to_edictnumber", "cam_zip",
            }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TheModeTakesTheViewAndGivesItBack(bool isConsole)
        {
            var stage = new TalkViewStage();
            TalkViewStage Say(string line) => isConsole ? stage.SayToConsole(line) : stage.Say(line);
            Say("cam_anoxmariomode");
            Assert.That(stage.HasTheView, Is.False, "Without a number.");
            Say("cam_anoxmariomode 1").Go(TalkViewStage.LONG);
            Assert.That(stage.HasTheView, Is.True);
            stage.AssertPlace(TalkViewStage.From(heroMiddle, 180f, -45f, 64f));
            stage.AssertLooksAt(new Vector3(0f, 0f, 72f));
            Say("cam_anoxmariomode");
            Assert.That(stage.HasTheView, Is.True, "Without a number.");
            Say("cam_anoxmariomode 0");
            Assert.That(stage.HasTheView, Is.False);
        }

        [Test]
        public void TheEndsCanBePlacesAndNames()
        {
            var stage = new TalkViewStage();
            stage.Numbers["@x"] = 100;
            stage.Say("cam_from @x 200 -30.5 and more", "cam_to ANNA").Go(TalkViewStage.LONG);
            stage.AssertPlace(new Vector3(100f, 200f, -30.5f));
            stage.AssertLooksAt(new Vector3(400f, 0f, 72f));
        }

        [Test]
        public void TheLastEndThatIsTakenAwayGivesTheViewBack()
        {
            var stage = new TalkViewStage();
            stage.Say("cam_from 100 200 300", "cam_to anna", "cam_from null").Go(TalkViewStage.LONG);
            stage.AssertPlace(TalkViewStage.From(heroMiddle, 180f, -45f, 64f));
            stage.Say("cam_to NULL");
            Assert.That(stage.HasTheView, Is.False);
        }

        [Test]
        public void ANameThatIsNotThereTakesNothing()
        {
            var stage = new TalkViewStage();
            stage.Say("cam_to nobody", "cam_from world", "cam_to_edictnumber 0", "cam_from_edictnumber 77");
            Assert.That(stage.HasTheView, Is.False);
        }

        [TestCase("playerchar0", 0f)]
        [TestCase("PlayerChar1", 200f)]
        [TestCase("anton", 300f)]
        [TestCase("12:7", 500f)]
        [TestCase("both", 600f)]
        public void ANameIsLookedForInItsOrder(string name, float expected)
        {
            var stage = new TalkViewStage();
            stage.Level.Companions[0] = stage.Add("friend", new Vector3(0f, 200f, 0f));
            stage.Add("trap", new Vector3(0f, 800f, 0f), "sequence", "both");
            stage.Add("anton", new Vector3(0f, 700f, 0f));
            stage.Add("member", new Vector3(0f, 300f, 0f), "classname", "Character_Anton");
            stage.Add("first", new Vector3(0f, 500f, 0f), "sequence", "12:7");
            stage.Add("second", new Vector3(0f, 900f, 0f), "sequence", "12:7");
            stage.Add("both", new Vector3(0f, 600f, 0f));
            stage.Say("cam_from 0 -100 0", "cam_to " + name).Go(TalkViewStage.LONG);
            stage.AssertLooksAt(new Vector3(0f, expected, 72f));
        }

        [Test]
        public void AnEndCanBeSaidByItsNumber()
        {
            var stage = new TalkViewStage();
            stage.Numbers["@who"] = stage.Anna.Number;
            stage.Say("cam_from_edictnumber @who", "cam_to_edictnumber " + stage.Hero.Number).Go(TalkViewStage.LONG);
            stage.AssertPlace(TalkViewStage.From(new Vector3(400f, 0f, 24f), 0f, -45f, 64f));
            stage.AssertLooksAt(new Vector3(0f, 0f, 72f));
        }

        [TestCase("cam_yaw 90", 270f, -45f, 64f)]
        [TestCase("CAM_PITCH -20", 180f, -20f, 64f)]
        [TestCase("any_fardist 100", 180f, -45f, 100f)]
        [TestCase("fardist 100", 180f, -45f, 64f)]
        [TestCase("cam_far 100", 180f, -45f, 64f)]
        [TestCase("cam_yaw", 180f, -45f, 64f)]
        public void ALineSetsWhereItStands(string words, float yaw, float pitch, float distance)
        {
            var stage = new TalkViewStage();
            stage.Say("cam_from hero", "cam_to anna", "cam_set " + words).Go(TalkViewStage.LONG);
            stage.AssertPlace(TalkViewStage.From(heroMiddle, yaw, pitch, distance));
        }

        [Test]
        public void ALineSetsWhereItLooks()
        {
            var stage = new TalkViewStage();
            stage.Say("cam_from hero", "cam_set cam_lift 10.5", "cam_set cam_fwddist 200").Go(TalkViewStage.LONG);
            stage.AssertLooksAt(new Vector3(200f, 0f, 10.5f));
        }

        [Test]
        public void ANumberThatIsSetWithoutTheViewIsLost()
        {
            var stage = new TalkViewStage();
            stage.Say("cam_set cam_yaw 90");
            Assert.That(stage.HasTheView, Is.False);
            stage.Say("cam_from hero", "cam_to anna").Go(TalkViewStage.LONG);
            stage.AssertPlace(TalkViewStage.From(heroMiddle, 180f, -45f, 64f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ItLooksOutOfHisOwnEyesAndBack(bool isConsole)
        {
            var stage = new TalkViewStage();
            TalkViewStage Say(string line) => isConsole ? stage.SayToConsole(line) : stage.Say(line);
            bool After(string line, bool hasTheView, bool isFromHisEyes)
            {
                stage.Say("cam_from anna");
                Say(line);
                return stage.HasTheView == hasTheView && stage.Walking.IsFromHisEyes == isFromHisEyes;
            }

            Assert.That(After("caminit FirstPerson", false, true), Is.True, "Out of his eyes.");
            Assert.That(After("caminit", false, false), Is.True, "From behind again.");
            Assert.That(After("camkill", false, true), Is.True, "Out of his eyes by the other line.");
            Assert.That(After("caminit anox", false, false), Is.True, "From behind by its name.");
            Assert.That(After("caminit something", true, false), Is.True, "Nothing for another word.");
            Say("camkill");
            Say("caminit explore");
            Assert.That(stage.Walking.IsFromHisEyes, Is.False, "From behind, also when no talk had the view.");
            Say("caminit mario");
            Assert.That(stage.HasTheView, Is.True, "The view of a talk.");
        }

        [Test]
        public void TheWalkingViewGoesAtOnceWhenThisOneHasNone()
        {
            var stage = new TalkViewStage();
            stage.Say("cam_from hero", "cam_zip");
            Assert.That(stage.Walking.Zips, Is.EqualTo(0), "With the view.");
            stage.IsHeroFree = true;
            stage.Say("cam_restore", "cam_zip");
            Assert.That(stage.Walking.Zips, Is.EqualTo(1), "Without it.");
            stage.Holds.Take(Holder.Battle, Things.View);
            stage.Say("cam_zip");
            Assert.That(stage.Walking.Zips, Is.EqualTo(1), "In a battle.");
        }

        [Test]
        public void ABattleKeepsTheView()
        {
            var stage = new TalkViewStage();
            stage.Say("cam_from 1000 0 0", "cam_to anna").Go();
            stage.Holds.Take(Holder.Battle, Things.View);
            stage.Go();
            stage.Say("cam_from 1000 0 0", "cam_anoxmariomode 1");
            stage.Open("anna", "hero");
            stage.Holds.LetGo(Holder.Battle, Things.View);
            Assert.That(stage.HasTheView, Is.False);
            stage.Say("cam_anoxmariomode 1").Go(TalkViewStage.LONG);
            stage.AssertPlace(TalkViewStage.From(heroMiddle, 180f, -45f, 64f));
        }
    }
}

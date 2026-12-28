using System.Linq;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Section 2 of the spec: how the camera comes out, what its keys do, and how it is put away.</summary>
    public class CameraKeyTests
    {
        private CameraStage stage;

        [SetUp]
        public void SetUp() => stage = new CameraStage();

        [TearDown]
        public void TearDown() => stage.Dispose();

        [TestCase("KP_LEFTARROW LEFTARROW KP_MINUS - MWHEELDOWN KP_PGDN PGDN a", "5")]
        [TestCase("KP_RIGHTARROW RIGHTARROW KP_PLUS + = TAB MWHEELUP KP_PGUP PGUP d", "7")]
        [TestCase("KP_HOME HOME", "1")]
        [TestCase("KP_END END", "12")]
        public void ItsKeysChooseAPlace(string keys, string place)
        {
            stage.Tell("photo_on");
            foreach (string key in keys.Split(' '))
            {
                stage.Tell("photo_gotoslot 5");
                stage.Tap(key);
                Assert.That(stage.Place, Is.EqualTo(place), key);
            }
        }

        [TestCase("KP_UPARROW UPARROW w", 57f)]
        [TestCase("KP_DOWNARROW DOWNARROW s", 63f)]
        public void ItsKeysChangeTheAngleWhileTheyAreDown(string keys, float angle)
        {
            stage.Tell("photo_on");
            foreach (string key in keys.Split(' '))
            {
                stage.Lens.Set(60f);
                stage.Program.Keys.Press(key);
                stage.Frame(0.1f);
                stage.Program.Keys.Release(key);
                stage.Frames(3);
                Assert.That(stage.Lens.Angle, Is.EqualTo(angle).Within(0.001f), key);
            }
        }

        [Test]
        public void ItsKeysTakeAndDelete()
        {
            stage.Tell("photo_on");
            string[] take = { "SPACE", "KP_5", "KP_INS", "INS", "ENTER", "KP_ENTER" };
            string[] delete = { "BACKSPACE", "KP_DEL", "DEL" };
            for (int index = 0; index < take.Length; index++)
            {
                stage.Tap(take[index]);
                stage.Frames(3);
                Assert.That(stage.Place, Is.EqualTo("1 filled"), take[index]);

                stage.Tap(delete[index % delete.Length]);
                Assert.That(stage.Place, Is.EqualTo("1"), delete[index % delete.Length]);
            }
        }

        [Test]
        public void ThePictureWithTheKeysIsSeenWhileItsKeyIsDown()
        {
            stage.Tell("photo_on");
            stage.Program.Keys.Press("/");
            stage.Frame();
            Assert.That(stage.Screen, Does.Contain("photo_key 26 376"));

            stage.Program.Keys.Release("/");
            stage.Frame();
            Assert.That(stage.Screen, Does.Not.Contain("photo_key 26 376"));
        }

        [Test]
        public void EscapeAndTheRowAboveTheKeysPutItAway()
        {
            foreach (string key in Enumerable.Range(1, 12).Select(number => "F" + number).Prepend("ESCAPE"))
            {
                stage.Tap("F11");
                Assert.That(stage.IsSeen, Is.True);

                stage.Tap(key);
                Assert.That(stage.IsSeen, Is.False, key);
            }

            Assert.That(stage.Program.Commands.Carried, Has.None.EqualTo("test_menu"));
        }

        [Test]
        public void ItsOwnKeysComeBeforeThoseOfThePlayer()
        {
            stage.Program.Keys.Choose("+forward", new[] { "k", "-", "MOUSE2" });
            stage.Tell("photo_on");
            stage.Lens.Set(60f);
            stage.Tap("-");
            Assert.That((stage.Place, stage.Lens.Angle), Is.EqualTo(("12", 60f)));

            foreach (string key in new[] { "k", "MOUSE2" })
            {
                stage.Program.Keys.Press(key);
                stage.Frame();
                Assert.That(stage.Lens.Angle, Is.LessThan(60f), key);

                stage.Program.Keys.Release(key);
                stage.Lens.Set(60f);
            }
        }

        [Test]
        public void ItsKeysAreASetOfTheirOwn()
        {
            string[] before = Lines();
            stage.Tell("photo_on");
            Assert.That(stage.Program.Keys.InUse, Is.EqualTo(1));
            stage.Tap("l");
            stage.Tell("photo_on");
            Assert.That(stage.Program.Keys.InUse, Is.EqualTo(1), "It is out already.");

            stage.Tell("photo_off");
            stage.Tell("photo_off");
            stage.Frame();
            Assert.That(stage.Program.Keys.InUse, Is.EqualTo(0));
            Assert.That(Lines(), Is.EqualTo(before));
            Assert.That(stage.Program.Commands.Carried, Is.EqualTo(new[] { "test_photo", "test_l", "test_anox" }));

            string[] Lines() => Enumerable.Range(0, 256).Select(key => stage.Program.Keys.Line(0, key)).ToArray();
        }

        [Test]
        public void WithoutRoomForOneMoreItUsesTheSetInUse()
        {
            stage.Tell("pushbind; pushbind; pushbind");
            stage.Tap("F11");
            stage.Tap("RIGHTARROW");
            Assert.That((stage.Place, stage.Program.Keys.InUse), Is.EqualTo(("2", 3)));

            stage.Tap("ESCAPE");
            Assert.That((stage.IsSeen, stage.Program.Keys.InUse), Is.EqualTo((false, 2)));
            Assert.That(stage.Holds.Of(Things.Keys), Is.EqualTo(Holder.Walking));
        }

        [Test]
        public void WhileItIsOutItHasTheKeysAndNothingElse()
        {
            stage.Tell("photo_on");
            Assert.That(stage.Holds.Of(Things.Keys), Is.EqualTo(Holder.Photographing));
            foreach (Things thing in new[] { Things.Pointer, Things.Leader, Things.View, Things.Time })
            {
                Assert.That(stage.Holds.Of(thing), Is.EqualTo(Holder.Walking));
            }

            stage.Lens.Set(40f);
            stage.Tell("photo_off");
            Assert.That(stage.Holds.Of(Things.Keys), Is.EqualTo(Holder.Walking));
            Assert.That(stage.Lens.Angle, Is.EqualTo(90f));
        }

        [Test]
        public void ItLetsGoOfTheKeysAlsoWhileSomebodyElseHasThem()
        {
            stage.Tell("photo_on");
            stage.Holds.Take(Holder.Scene, Things.Keys);
            stage.Tap("ESCAPE");
            Assert.That(stage.Holds.Of(Things.Keys), Is.EqualTo(Holder.Scene));

            stage.Holds.LetGo(Holder.Scene, Things.Keys);
            Assert.That(stage.Holds.Of(Things.Keys), Is.EqualTo(Holder.Walking));
        }

        [Test]
        public void AKeyThatGoesUpBetweenTwoLevelsHoldsNothingAnyMore()
        {
            stage.Tell("photo_on");
            stage.Program.Keys.Press("UPARROW");
            stage.Program.Keys.Press("/");
            stage.Frame();
            stage.Leave();
            stage.Program.Keys.Release("UPARROW");
            stage.Program.Keys.Release("/");
            stage.Tell(string.Empty);

            stage.Enter();
            float angle = stage.Lens.Angle;
            stage.Frames(3);
            Assert.That(stage.Lens.Angle, Is.EqualTo(angle));
            Assert.That(stage.Screen, Does.Not.Contain("photo_key 26 376"));
        }

        [Test]
        public void AKeyThatGoesUpWhileItIsAwayHoldsNothingAnyMore()
        {
            stage.Tell("photo_on");
            stage.Program.Keys.Press("UPARROW");
            stage.Program.Keys.Press("/");
            stage.Frame();
            stage.Tap("ESCAPE");
            stage.Program.Keys.Release("UPARROW");
            stage.Program.Keys.Release("/");
            stage.Frame();

            stage.Tap("F11");
            stage.Frames(3);
            Assert.That(stage.Lens.Angle, Is.EqualTo(90f));
            Assert.That(stage.Screen, Does.Not.Contain("photo_key 26 376"));
        }

        [Test]
        public void ItStaysOutInTheNextLevel()
        {
            stage.Tell("photo_on");
            stage.Leave();
            stage.Tell("photo_right; photo_off");
            stage.Enter();
            stage.Tap("RIGHTARROW");
            Assert.That((stage.Place, stage.Holds.Of(Things.Keys)), Is.EqualTo(("2", Holder.Walking)));

            stage.Tap("ESCAPE");
            Assert.That((stage.IsSeen, stage.Program.Keys.InUse), Is.EqualTo((false, 0)));
        }

        // The save of a slot, with the first set of keys alone or with one that its story has pushed.
        [TestCase(0, "test_l")]
        [TestCase(1, "test_l")]
        public void WithTheKeysOfASaveTheSetInUseIsTakenAway(int pushed, string line)
        {
            stage.Tell("photo_on");
            stage.Leave();
            stage.Program.Keys.Restore();
            for (int set = 0; set < pushed; set++)
            {
                stage.Program.Keys.Push();
                stage.Program.Keys.Bind("l", "test_of_save");
            }

            stage.Story = new Story();
            stage.Enter();
            stage.Frame();
            Assert.That((stage.IsSeen, stage.Program.Keys.InUse), Is.EqualTo((true, pushed)));

            stage.Tap("F11");
            stage.Tap("l");
            Assert.That((stage.IsSeen, stage.Program.Keys.InUse), Is.EqualTo((false, 0)));
            Assert.That(stage.Program.Commands.Carried.Last(), Is.EqualTo(line));
        }

        // The save of a story alone brings no keys.
        [Test]
        public void InAnotherStoryItsKeysCanStillBeThere()
        {
            stage.Tell("photo_on");
            stage.Leave();
            stage.Story = new Story();
            stage.Enter();
            stage.Tap("RIGHTARROW");
            Assert.That((stage.Place, stage.Program.Keys.InUse), Is.EqualTo(("2", 1)));

            stage.Tap("ESCAPE");
            Assert.That((stage.IsSeen, stage.Program.Keys.InUse), Is.EqualTo((false, 0)));
        }

        [Test]
        public void ItTakesTheSetInUseAwayAndNotItsOwn()
        {
            stage.Tell("photo_on; pushbind; bind l test_over; photo_off");
            stage.Tap("l");
            stage.Tap("RIGHTARROW");
            Assert.That(stage.Program.Keys.InUse, Is.EqualTo(1));
            Assert.That(stage.Program.Commands.Carried, Has.None.EqualTo("test_over"));
            Assert.That(stage.Program.Keys.Line(1, 27), Is.EqualTo("photo_off"));
        }

        [Test]
        public void WhenAStoryHasTakenItsSetAwayTheOneBelowGoesToo()
        {
            stage.Tell("pushbind; bind l test_below; photo_on; popbind");
            Assert.That(stage.Program.Keys.InUse, Is.EqualTo(1));

            stage.Tell("photo_off");
            stage.Tap("l");
            Assert.That(stage.Program.Keys.InUse, Is.EqualTo(0));
            Assert.That(stage.Program.Commands.Carried.Last(), Is.EqualTo("test_l"));
        }
    }
}

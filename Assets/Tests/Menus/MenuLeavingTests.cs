using System.Linq;
using NUnit.Framework;
using Overdue.Flow;
using Overdue.Holding;
using Overdue.Menus;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>From page to page, and out (sections 2 and 4).</summary>
    public sealed class MenuLeavingTests
    {
        private static readonly string[] CLOSED =
        {
            "hide one", "hide users", "close one", "close two", "close three", "close four", "close users", "apply Program",
            "apply Standing", "save settings",
        };

        [Test]
        public void ABarLeadsToItsPage()
        {
            var stage = MenuStage.Shown();

            stage.Click(stage.Bar("two"));

            Assert.That(stage.Log, Is.EqualTo(new[]
            {
                "sound movesel3", "sound select_yes", "leave one to a page", "hide one",
            }));
            stage.Arrive();
            Assert.That(stage.Log.Last(), Is.EqualTo("show two 0"));
        }

        [Test]
        public void ThePageHidesItselfLaterWhenItHasAskedThePlayer()
        {
            var stage = MenuStage.Shown();
            stage.Main[0].IsLeft = false;

            stage.Press("PGDN");
            stage.Arrive();
            Assert.That(stage.Log, Is.EqualTo(new[] { "one PGDN", "users PGDN", "leave one to a page" }));

            stage.Main[0].Go();
            stage.Arrive();
            Assert.That(stage.Log.Skip(3), Is.EqualTo(new[] { "hide one", "show two 0" }));
        }

        [TestCase("ExitMenu")]
        [TestCase("ESCAPE")]
        public void TheWayOutAsksThePageAndLetsGoOfEverything(string way)
        {
            var stage = MenuStage.Shown();
            stage.Story.Variables.Set("anox_game_not_in_progress", 1);

            if (way == "ESCAPE")
            {
                stage.Press(way);
            }
            else
            {
                stage.Click(stage.Bar(way));
            }

            Assert.That(stage.Menu.IsOpen, Is.True);
            stage.Arrive();

            int left = stage.Log.IndexOf("leave one out");
            Assert.That(left, Is.Not.Negative);
            Assert.That(stage.Log.Contains("sound select_yes"), Is.EqualTo(way != "ESCAPE"));
            Assert.That(stage.Log.Skip(left + 1), Is.EqualTo(CLOSED));
            Assert.That(stage.Menu.IsOpen, Is.False);
            Assert.That(stage.Holds.Of(Things.Keys), Is.EqualTo(Holder.Walking));
            Assert.That(stage.Holds.Of(Things.Pointer), Is.EqualTo(Holder.Walking));
            Assert.That(stage.Holds.Of(Things.Time), Is.EqualTo(Holder.Walking));
            Assert.That(stage.Story.Variables.Number("anox_game_not_in_progress"), Is.Zero);
            Assert.That(stage.Board.Controls, Is.Empty);
        }

        [Test]
        public void APageThatClosesTheMenuIsNotAskedAndWhatItWantsComesLast()
        {
            var stage = MenuStage.Shown();

            stage.Main[0].Desk.Close(() => stage.Log.Add(stage.Menu.IsOpen ? "too soon" : "then"));
            stage.Arrive();

            Assert.That(stage.Log, Is.EqualTo(CLOSED.Append("then")));
        }

        [Test]
        public void EachPageOfThisMenuHearsThatItHasClosed()
        {
            var stage = MenuStage.Shown("fatstat");
            Assert.That(stage.Log, Is.Empty);

            stage.Press("ESCAPE");
            stage.Arrive();

            Assert.That(stage.Menu.IsOpen, Is.False);
            Assert.That(stage.Log.Where(line => line.StartsWith("close")), Is.EqualTo(new[]
            {
                "close first", "close second", "close third", "close fourth",
            }));
        }

        [Test]
        public void WhileABarRidesOutTheMenuClosesAtOnce()
        {
            var stage = new MenuStage();
            stage.Line("mainmenu");
            stage.Frames(5);

            stage.Users.Desk.Close(null);

            Assert.That(stage.Menu.IsOpen, Is.False);
            Assert.That(stage.Log, Does.Not.Contain("hide one"));
        }

        [TestCase("two")]
        [TestCase("Fatima")]
        public void WhileABarRidesBackItOnlyChangesWhatComesThen(string bar)
        {
            var stage = MenuStage.Shown();
            stage.Click(stage.Bar(bar));
            stage.Frames(3);
            stage.Log.Clear();

            stage.Users.Desk.Close(() => stage.Log.Add("too soon"));
            stage.Users.Desk.Close(() => stage.Log.Add("then"));
            Assert.That(stage.Menu.IsOpen, Is.True);
            stage.Arrive();

            Assert.That(stage.Log, Is.EqualTo(CLOSED.Skip(1).Append("then")));
        }

        [Test]
        public void ThePageIsOnlyGoneWhenItsBarHasRiddenBack()
        {
            var stage = MenuStage.Shown();

            stage.Press("ESCAPE");
            stage.Frames(16);
            Assert.That(stage.Menu.IsOpen, Is.True);
            stage.Frames(1);

            Assert.That(stage.Menu.IsOpen, Is.False);
        }

        [TestCase("mainmenu", "Fatima", "open first")]
        [TestCase("fatstat", "Menu", "open one")]
        public void TheOtherMenuOpensAsByItsLine(string line, string bar, string opened)
        {
            MenuStage stage = MenuStage.Shown(line);

            stage.Click(stage.Bar(bar));
            stage.Arrive();

            Assert.That(stage.Log.IndexOf("save settings"), Is.LessThan(stage.Log.IndexOf("line caminit")));
            Assert.That(stage.Log, Does.Contain(opened));
            Assert.That(stage.Menu.IsOpen, Is.True);
        }

        [Test]
        public void TheOtherMenuCanBeForbiddenMeanwhile()
        {
            var stage = MenuStage.Shown();
            stage.Click(stage.Bar("Fatima"));

            stage.Holds.Take(Holder.Battle, Things.Leader);
            stage.Arrive();

            Assert.That(stage.Menu.IsOpen, Is.False);
        }

        [Test]
        public void WithoutAGameThereIsNoWayOut()
        {
            var stage = new MenuStage();
            stage.Asked.Hindrance = SaveHindrance.NoGame;
            stage.Line("mainmenu");
            stage.Arrive();

            stage.Press("ESCAPE");
            stage.Arrive();

            Assert.That(stage.Menu.IsOpen, Is.True);
            Assert.That(stage.Bar("ExitMenu").IsDim, Is.True);
            Assert.That(stage.Bar("Fatima").IsDim, Is.True);
        }

        [TestCase("gl_mode")]
        [TestCase("vid_fullscreen")]
        public void ThePartysMenuWaitsForSettingsThatAreNotInUseYet(string setting)
        {
            var stage = MenuStage.Shown();

            stage.Asked.Numbers["u_" + setting] = 3f;
            stage.Frames(1);
            Assert.That(stage.Bar("Fatima").IsDim, Is.True);

            stage.Asked.Numbers[setting] = 3f;
            stage.Frames(1);
            Assert.That(stage.Bar("Fatima").IsDim, Is.False);
        }

        [Test]
        public void TheWayToTheMainMenuWaitsForNoSettings()
        {
            var stage = MenuStage.Shown("fatstat");

            stage.Asked.Numbers["u_gl_mode"] = 3f;
            stage.Frames(1);

            Assert.That(stage.Bar("Menu").IsDim, Is.False);
        }

        [Test]
        public void TheBarOfAPageIsDimUntilTheNextOneIsShown()
        {
            var stage = MenuStage.Shown();
            Assert.That(stage.Bar("one").IsDim, Is.True);

            stage.Press("PGDN");
            stage.Frames(17 + 17);
            Assert.That(stage.Bar("one").IsDim, Is.True);
            Assert.That(stage.Bar("two").IsDim, Is.False);

            stage.Frames(1);
            Assert.That(stage.Bar("one").IsDim, Is.False);
            Assert.That(stage.Bar("two").IsDim, Is.True);
        }

        [TestCase("PGDN", "show four 0", "show two 0")]
        [TestCase("KP_PGDN", "show four 0", "show two 0")]
        [TestCase("PGUP", "show four 0", "show two 0")]
        [TestCase("KP_PGUP", "show four 0", "show two 0")]
        public void ThePageKeysGoRoundPastDimBars(string key, string second, string third)
        {
            var stage = new MenuStage();
            stage.Main[2].CanOpen = false;
            stage.Line("mainmenu");
            stage.Arrive();
            bool isDown = key.EndsWith("DN");

            stage.Press(key);
            stage.Arrive();
            Assert.That(stage.Log.Last(), Is.EqualTo(isDown ? third : second));
            stage.Press(key);
            stage.Arrive();
            Assert.That(stage.Log.Last(), Is.EqualTo(isDown ? second : third));
            stage.Press(key);
            stage.Arrive();

            Assert.That(stage.Log.Last(), Is.EqualTo("show one 0"));
            Assert.That(stage.Log, Has.None.StartsWith("sound"));
        }

        [Test]
        public void ANewStoryClosesTheMenuAndNobodyIsTold()
        {
            var stage = MenuStage.Shown();
            stage.Main[0].Desk.Ask(
                new Question(null, "?", null, new Answer("y", null, null), new Answer("n", null, null)));
            stage.Log.Clear();

            stage.Menu.Begin(new Story());

            Assert.That(stage.Log, Is.EqualTo(CLOSED.Take(7)));
            Assert.That(stage.Menu.IsOpen, Is.False);
            Assert.That(stage.Holds.Of(Things.Time), Is.EqualTo(Holder.Walking));
            stage.Line("mainmenu");
            Assert.That(stage.Paint(), Has.None.Contains("justface"));
        }
    }
}

using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Flow;
using Overdue.Menus;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>The panel in which the player says who he is. Bo, Eve and Zoe are known, and Eve plays.</summary>
    [TestFixture]
    public sealed class UserPanelTests
    {
        private GamesStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new GamesStage();
            stage.Desk.WhyNotSave = SaveHindrance.NoGame;
        }

        [Test]
        public void OutsideAGameThePanelShowsWhoPlays()
        {
            stage.OpenUsers();

            Assert.That((stage.Field.Text, stage.List.Chosen), Is.EqualTo(("Eve", 1)));
            Assert.That(stage.List.Rows.Select(row => row.Cells.Single()), Is.EqualTo(new[] { "bo", "Eve", "zoe" }));
            Assert.That(Usable(), Is.EqualTo("none"));
            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void ItsControlsHaveTheirPlacesAndLooks()
        {
            stage.OpenUsers();

            Assert.That(stage.Board.Controls.Select(one =>
                    $"{Name(one)} {one.X},{one.Y} {one.Width},{one.Height} {one.Font}: {one.Help}"),
                Is.EquivalentTo(new[]
                {
                    "Quit 105,210 97,16 _standardthin: ExitAnachronox",
                    "field 61,289 130,24 _main12: UserNameHelp",
                    "NewUser 60,323 64,16 _anoxthin: NewUserHelp",
                    "LogIn 128,323 64,16 _anoxthin: LogInHelp",
                    "list 58,343 136,80 _anoxthin: UserListHelp",
                }));
            Assert.That(Pictures(stage.Button("Quit")), Is.EqualTo("fs_bar fs_barmo fs_barhi fs_bardk"));
            Assert.That(new[] { "NewUser", "LogIn" }.Select(name => Pictures(stage.Button(name))),
                Is.All.EqualTo("mm_user1_dim mm_user1_dim_hi mm_user1_bright mm_user1_dim_dead"));
            Assert.That((stage.Field.MostLetters, stage.List.Columns.Single()), Is.EqualTo((32, 130)));
            Assert.That(new[]
            {
                stage.Button("NewUser").TextColor, stage.Button("LogIn").TextColor, stage.List.TextColor,
            }.Select(color => color.Value * 255f), Is.All.EqualTo(new Vector4(0f, 240f, 255f, 255f)));
            Assert.That(stage.List.ChosenColor * 255f, Is.EqualTo(new Vector4(0f, 88f, 95f, 255f)));
            stage.Users.Hide();
            Assert.That(stage.Board.Controls, Is.Empty);
        }

        [TestCase("Ann", "NewUser")]
        [TestCase("ZOE", "LogIn")]
        [TestCase("eve", "none")]
        public void ANameCountsWhenThePlayerIsDoneWithIt(string typed, string usable)
        {
            stage.OpenUsers();
            stage.Board.WithKeys = stage.Field;
            stage.Field.Text = typed;
            stage.Users.Frame();
            Assert.That(Usable(), Is.EqualTo("none"), "while he types");

            stage.Board.WithKeys = null;

            Assert.That((Usable(), stage.Field.Text), Is.EqualTo((usable, typed)));
            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void ANameThatCannotBeIsTakenBack()
        {
            stage.OpenUsers();
            Type("Ann");
            stage.Field.Mark = 3;
            stage.Field.First = 1;

            Type("a*");

            Assert.That((stage.Field.Text, stage.Field.Mark, stage.Field.First), Is.EqualTo(("Ann", 0, 0)));
            Assert.That(Usable(), Is.EqualTo("NewUser"));
            Assert.That(stage.Taken(), Is.EqualTo("say InvalidUsername for 2"));
        }

        [TestCase("Ann", "NewUser", "Ann", new[] { "Ann", "bo", "Eve", "zoe" }, 0)]
        [TestCase("ZOE", "LogIn", "zoe", new[] { "bo", "Eve", "zoe" }, 2)]
        public void AClickTakesTheUserOfThatName(string typed, string button, string user, string[] all, int chosen)
        {
            stage.OpenUsers();
            Type(typed);
            stage.List.Top = 1;

            stage.Button(button).Clicked();

            Assert.That(stage.Taken(),
                Is.EqualTo($"load user {user}; say UserLoginComplete for 2; sound processing.wav"));
            Assert.That(stage.List.Rows.Select(row => row.Cells.Single()), Is.EqualTo(all));
            Assert.That((stage.List.Chosen, Usable(), stage.Field.Text), Is.EqualTo((chosen, "none", user)));
            Assert.That(stage.List.Top, Is.Zero);
        }

        [Test]
        public void ARowPutsItsNameIntoTheField()
        {
            stage.OpenUsers();
            stage.List.Chosen = 0;
            stage.List.HasChosen();
            Assert.That((stage.Taken(), stage.Field.Text), Is.EqualTo(("sound movesel3.wav", "Eve")));

            stage.List.Started();

            Assert.That((stage.Taken(), stage.Field.Text, Usable()), Is.EqualTo(("sound okay.wav", "bo", "LogIn")));
        }

        [Test]
        public void InAGameNobodyCanLogIn()
        {
            stage.Desk.WhyNotSave = SaveHindrance.None;
            stage.OpenUsers();
            Assert.That((stage.Field.Text, stage.List.Rows.Single().Cells[0], stage.List.Chosen),
                Is.EqualTo(("", "Eve", -1)));
            Assert.That((stage.Button("NewUser").IsDim, stage.Button("LogIn").IsDim), Is.EqualTo((false, false)));
            Assert.That(stage.Board.Controls.Select(one => one.Help).Distinct(),
                Is.EquivalentTo(new[] { "ExitAnachronox", "RestartToLogIn" }));

            Type(string.Empty);
            Assert.That(stage.Taken(), Is.Empty, "an empty field is no mistake then");
            stage.Button("LogIn").Clicked();
            Assert.That((stage.Taken(), stage.Settings.User), Is.EqualTo(("sound processing.wav", "Eve")));

            Type("zoe");
            Assert.That(Usable(), Is.EqualTo("none"));
            stage.Button("LogIn").Clicked();
            Assert.That((stage.Taken(), stage.Settings.User), Is.EqualTo((string.Empty, "Eve")), "it is dim now");
        }

        [Test]
        public void AButtonThatHasGotDimDoesNothing()
        {
            stage.OpenUsers();
            Type("zoe");
            stage.Button("LogIn").Clicked();
            stage.Taken();

            stage.Button("LogIn").Clicked();

            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void InAGameTheNameIsThatOfTheOneWhoPlaysBeforeAnotherIsEntered()
        {
            stage.Desk.WhyNotSave = SaveHindrance.None;
            stage.OpenUsers();

            Type("a*");

            Assert.That((stage.Field.Text, stage.Taken()), Is.EqualTo(("Eve", "say InvalidUsername for 2")));
        }

        [Test]
        public void WhoTheUsersAreIsNotAskedInEveryFrame()
        {
            stage.OpenUsers();
            int reads = stage.Settings.UserReads;

            stage.Users.Frame();
            stage.Under(stage.Users);

            Assert.That(stage.Settings.UserReads, Is.EqualTo(reads));
        }

        [TestCase(SaveHindrance.NoGame)]
        [TestCase(SaveHindrance.None)]
        public void TheEndIsAlwaysAsked(SaveHindrance why)
        {
            stage.Desk.WhyNotSave = why;
            stage.OpenUsers();

            stage.Button("Quit").Clicked();

            Question question = stage.Desk.Question;
            Assert.That((question.Title, question.Text, question.Help),
                Is.EqualTo(("QuitGame", "QuitWarning", "QuitQuestion")));
            Assert.That(question.Answers.Select(one => $"{one.Name} {one.Help}"), Is.EqualTo(new[]
            {
                "Yes QuitAnachronox", "No KeepPlayingAnachronox",
            }));
            stage.Desk.Answer(0);
            Assert.That(stage.Taken(), Is.EqualTo("sound okay.wav; ask QuitGame; close"));
            stage.Desk.Then();
            Assert.That(stage.Taken(), Is.EqualTo("quit"));
        }

        [TestCase(null, "Quit - - - - field -; field - - list list - Quit; NewUser field list field list - Quit; "
            + "LogIn field list field list - Quit; list field field - - - Quit")]
        [TestCase("Ann", "Quit - - - - field -; field - - list NewUser - Quit; NewUser field list field list - Quit; "
            + "LogIn field list field list - Quit; list NewUser field - - - Quit")]
        [TestCase("zoe", "Quit - - - - field -; field - - list LogIn - Quit; NewUser field list field list - Quit; "
            + "LogIn field list field list - Quit; list LogIn field - - - Quit")]
        public void WaysLeadLeftRightUpDownOnAndBack(string typed, string ways)
        {
            stage.OpenUsers();
            if (typed != null)
            {
                Type(typed);
            }

            Assert.That((Name(stage.Users.First), Name(stage.Users.Last)), Is.EqualTo(("Quit", "field")));
            var controls = new Control[]
            {
                stage.Button("Quit"), stage.Field, stage.Button("NewUser"), stage.Button("LogIn"), stage.List,
            };
            Assert.That(string.Join("; ", controls.Select(one => string.Join(" ", new[]
            {
                one, one.Ways?.Left, one.Ways?.Right, one.Ways?.Up, one.Ways?.Down, one.Ways?.Next, one.Ways?.Before,
            }.Select(Name)))), Is.EqualTo(ways));
            Assert.That(stage.Users.Press("TAB", HeldKeys.None), Is.False);
        }

        [Test]
        public void InAGameTheWaysPassTheTwoButtons()
        {
            stage.Desk.WhyNotSave = SaveHindrance.Forbidden;
            stage.OpenUsers();

            Assert.That((Name(stage.Field.Ways.Down), Name(stage.List.Ways.Left)), Is.EqualTo(("list", "field")));
        }

        [Test]
        public void WhileTheUserIsFixedOnlyQuitCanBeUsed()
        {
            stage.OpenUsers();
            Type("zoe");

            stage.Desk.IsUserFixed = true;
            stage.Users.Frame();
            Assert.That(NotDim(), Is.EqualTo("Quit"));
            Assert.That((Name(stage.Users.First), Name(stage.Users.Last)), Is.EqualTo(("Quit", "Quit")));
            stage.Desk.IsUserFixed = false;
            stage.Users.Frame();

            Assert.That(NotDim(), Is.EqualTo("Quit field LogIn list"), "as before");
            Assert.That((Name(stage.Users.Last), stage.Field.Text, stage.Taken()), Is.EqualTo(("field", "zoe", "")));
        }

        [Test]
        public void InAGameTheTwoButtonsStayDimBehindIt()
        {
            stage.Desk.WhyNotSave = SaveHindrance.None;
            stage.OpenUsers();
            Assert.That(NotDim(), Is.EqualTo("Quit field NewUser LogIn list"));

            stage.Desk.IsUserFixed = true;
            stage.Users.Frame();
            stage.Desk.IsUserFixed = false;
            stage.Users.Frame();

            Assert.That(NotDim(), Is.EqualTo("Quit field list"));
        }

        [Test]
        public void ANewMenuBeginsWithAllThatCanBeUsed()
        {
            stage.OpenUsers();
            stage.Desk.IsUserFixed = true;
            stage.Users.Frame();
            stage.Users.Hide();

            stage.Desk.IsUserFixed = false;
            stage.Users.Open(stage.Desk);
            stage.Users.Show(0);

            Assert.That(NotDim(), Is.EqualTo("Quit field list"));
        }

        [Test]
        public void ThePanelIsPaintedUnderItsControls()
        {
            stage.OpenUsers();
            stage.Board.WithKeys = stage.Field;

            Assert.That(stage.Under(stage.Users), Is.EqualTo(new[]
            {
                "fill 56,270 196,423: 1 1 1 255",
                "panel 56,270 size 140,153 SenderNet",
                "panel 58,343 size 136,78",
                "panel 61,289 size 130,24 lit",
                "line _anox10 59,273: KnownUserLabel (0 240 255 255)",
                "line _thinshadow 4,448: GameVersion (128 255 204 128)",
            }));
            Assert.That(stage.Over(stage.Users), Is.Empty);
            stage.Board.WithKeys = stage.List;
            Assert.That(stage.Under(stage.Users)[2], Is.EqualTo("panel 58,343 size 136,78 lit"));
        }

        [Test]
        public void SomebodyWithoutFilesIsAGuest()
        {
            stage.Settings.User = "Max";
            stage.OpenUsers();

            Assert.That(stage.Under(stage.Users)[4], Does.Contain("GuestLabel"));
            Assert.That((Usable(), stage.List.Chosen), Is.EqualTo(("NewUser", -1)));
            Assert.That((Name(stage.Field.Ways.Down), Name(stage.List.Ways.Left)), Is.EqualTo(("NewUser", "NewUser")));

            stage.Button("NewUser").Clicked();

            Assert.That(stage.Under(stage.Users)[4], Does.Contain("KnownUserLabel"));
            Assert.That((Usable(), stage.List.Chosen), Is.EqualTo(("none", 2)));
        }

        private static string Name(Control control) => control switch
        {
            null => "-",
            PushButton button => button.Text,
            EditField _ => "field",
            _ => "list",
        };

        private static string Pictures(PushButton button)
        {
            string all = $"{button.Picture} {button.BrightPicture} {button.PressedPicture} {button.DimPicture}";
            return all.ToLowerInvariant().Replace("graphics/interface/fatstat/", string.Empty)
                .Replace(".tga", string.Empty);
        }

        private string Usable() => string.Join(" ", new[] { "NewUser", "LogIn" }
            .Where(name => !stage.Button(name).IsDim).DefaultIfEmpty("none"));

        private string NotDim() => string.Join(" ", new Control[]
        {
            stage.Button("Quit"), stage.Field, stage.Button("NewUser"), stage.Button("LogIn"), stage.List,
        }.Where(one => !one.IsDim).Select(Name));

        private void Type(string text)
        {
            stage.Board.WithKeys = stage.Field;
            stage.Field.Text = text;
            stage.Board.WithKeys = null;
        }
    }
}

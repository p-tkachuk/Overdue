using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>Texts: how they are kept, and what is filled into them.</summary>
    public sealed class DialogTextTests
    {
        private DialogStage stage;

        [SetUp]
        public void SetUp() => stage = new DialogStage();

        [Test]
        public void ATextIsKeptAndLetGo()
        {
            stage.Level
                .Switch("1:1", Command.SetText("greeting$ = \"Hello, you \"there\"\""))
                .Switch("1:2", Command.SetText("other$=greeting$"))
                .Switch("1:3", Command.SetText("greeting$"));
            stage.Enter();

            stage.Do("1:1");
            Assert.That(stage.Run.Text("greeting$"), Is.EqualTo("Hello, you \"there\""));
            stage.Do("1:2");
            stage.Do("1:3");
            Assert.That(stage.Run.Text("other$"), Is.EqualTo("Hello, you \"there\""));
            Assert.That(stage.Run.Text("greeting$"), Is.EqualTo(string.Empty));
            Assert.That(stage.Story.Variables.Texts, Has.Count.EqualTo(1));
        }

        [TestCase("%d", 7.9f, "7")]
        [TestCase("%i", -7.9f, "-7")]
        [TestCase("%02i", 7f, "07")]
        [TestCase("%.2d", 7f, "07")]
        [TestCase("%4d", 7f, "   7")]
        [TestCase("%f", 0.5f, "0.500000")]
        [TestCase("%.1f", 0.26f, "0.3")]
        public void ANumberIsFilledIn(string place, float number, string expected)
        {
            stage.Level.Switch("1:1", Command.SetText($"told$=\"<{place}>\"", number));
            stage.Enter().Do("1:1");

            Assert.That(stage.Run.Text("told$"), Is.EqualTo($"<{expected}>"));
        }

        [Test]
        public void PlacesAreFilledOneAfterTheOther()
        {
            stage.Level.Switch(
                "1:1", Command.SetText("told$=\"%s has %d of %s: 100%%\"", "who$", "many", new Written("20 %d")));
            stage.Enter().Run.Set("who$", "Ann");
            stage.Run.Set("many", 3);

            stage.Do("1:1");

            Assert.That(stage.Run.Text("told$"), Is.EqualTo("Ann has 3 of 20 %d: 100%"));
        }

        [Test]
        public void TheNameOfANumberGivesItself()
        {
            stage.Level.Switch("1:1", Command.Console("say %s", "loudness"));
            stage.Enter().Run.Set("loudness", 5);

            stage.Do("1:1");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "> say loudness" }));
        }

        [Test]
        public void WithoutParametersATextStays()
        {
            stage.Level.Switch("1:1", Command.SetText("told$=\"100%% of %d for $5\""), Command.Console("say 5%% $x"));
            stage.Enter().Do("1:1");

            Assert.That(stage.Run.Text("told$"), Is.EqualTo("100%% of %d for $5"));
            Assert.That(stage.Taken(), Is.EqualTo(new[] { "> say 5%% $x" }));
        }

        [Test]
        public void ChoicesAreFilledInAnyCase()
        {
            stage.Level.Window(
                "1:1", Record.Body("All of it, 100%%"), Record.Choice("Take 50%%"),
                Record.Choice("Take %d%%", null, null, 25));
            stage.Enter().Do("1:1");

            var page = stage.Page("1:1");
            Assert.That(page.Body, Is.EqualTo("All of it, 100%%"));
            Assert.That(page.Choices[0].Text, Is.EqualTo("Take 50%"));
            Assert.That(page.Choices[1].Text, Is.EqualTo("Take 25%"));
        }

        [Test]
        public void TheNamesOfThePartyCanBeRead()
        {
            stage.Enter();
            Assert.That(stage.Run.Text("playerchar0$"), Is.EqualTo("none"));
            foreach (string name in new[] { "Ann", "Bob" })
            {
                stage.Story.Party.Members.Add(new Overdue.Stories.Member(name));
            }

            stage.Story.Party.Leader = stage.Story.Party.Members[1];

            Assert.That(stage.Run.Text("playerchar0$"), Is.EqualTo("Bob"));
            Assert.That(stage.Run.Text("PlayerChar1$"), Is.EqualTo("Ann"));
            Assert.That(stage.Run.Text("playerchar2$"), Is.EqualTo("none"));
            Assert.That(stage.Run.Text("func_mapname$"), Is.EqualTo(DialogStage.LEVEL));
        }

        [Test]
        public void WhoIsInThePartyCanBeAsked()
        {
            var party = stage.Enter().Story.Party;
            party.Members.Add(new Overdue.Stories.Member("Grumpos"));
            party.Members.Add(new Overdue.Stories.Member("Boots"));
            party.Others.Add(new Overdue.Stories.Member("Paco"));
            party.Leader = party.Members[0];

            Assert.That(stage.Run.Number("func_charinparty[grumpos]"), Is.EqualTo(3.0));
            Assert.That(stage.Run.Number("func_charinparty[Boots]"), Is.EqualTo(2.0));
            Assert.That(stage.Run.Number("func_charinparty[paco]"), Is.EqualTo(1.0));
            Assert.That(stage.Run.Number("func_charinparty[Rho]"), Is.EqualTo(0.0));
            Assert.That(stage.Run.Number("func_charindexinparty[1]"), Is.EqualTo(3.0));
            Assert.That(stage.Run.Number("func_charindexinparty[0]"), Is.EqualTo(2.0));
            Assert.That(stage.Run.Number("func_charindexinparty[6]"), Is.EqualTo(1.0));
            Assert.That(stage.Run.Number("func_charindexinparty[7]"), Is.EqualTo(0.0));
        }
    }
}

using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>What commands answer, and the lines of the console: sections 6 and 7 of the spec.</summary>
    public sealed class BattleAnswerTests
    {
        [Test]
        public void ADialogLearnsWhoActs()
        {
            var stage = new BattleCommandStage();
            Assert.That(stage.Say("battle_getturnentuid @who"), Is.EqualTo("0=-1"));
            Assert.That(stage.Say("battle_getturncharname @name$"), Is.EqualTo("0:"));
            stage.Battle.Turn = Turn.Strike(stage.Guard, stage.Hero);
            Assert.That(stage.Say("battle_getturnentuid @who"), Is.EqualTo("0=21"));
            Assert.That(stage.Say("battle_getturncharname @name$"), Is.EqualTo("0:Guard"));
        }

        [TestCase("battle_getattachednodeuid 12 @is", "1=21")]
        [TestCase("battle_getattachednodeuid 13 @is", "1=0")]
        [TestCase("battle_getattachednodeuid 21 @is", "1=12")]
        [TestCase("battle_getattachednodeuid 31 @is", "1=0")]
        [TestCase("battle_getattachednodeuid 99 @is", "1=0")]
        [TestCase("battle_isnodeoccupied 11 @is", "1=1")]
        [TestCase("battle_isnodeoccupied 13 @is", "1=0")]
        [TestCase("battle_getuidfromkey TargetName FIRST @is", "2=21")]
        [TestCase("battle_getuidfromkey targetname second @is", "2=0")]
        [TestCase("battle_getuidfromkey music drums @is", "2=10")]
        [TestCase("battle_getuidfromkey none first @is", "2=0")]
        [TestCase("battle_gethandlefromuid 99 @is", "1=0")]
        [TestCase("battle_gethitpoints nobody @is", "1=-1")]
        public void ItLearnsWhoIsWhere(string line, string answer)
        {
            var stage = new BattleCommandStage();
            Assert.That(stage.Say(line), Is.EqualTo(answer));
            Assert.That(stage.Logged, Is.Empty);
        }

        [Test]
        public void AKeyAndItsValueCanBeInVariables()
        {
            var stage = new BattleCommandStage();
            stage.Dialogs.Variables["@key$"] = "targetname";
            stage.Dialogs.Variables["@value$"] = "first";
            Assert.That(stage.Say("battle_getuidfromkey @key$ @value$ @is"), Is.EqualTo("2=21"));
        }

        [Test]
        public void ItLearnsWhichEntityStandsForSomebody()
        {
            var stage = new BattleCommandStage();
            Assert.That(
                stage.Say("battle_gethandlefromuid 12 @is"), Is.EqualTo("1=" + stage.Spot(12).Entity.Number));
            Assert.That(stage.Say("battle_gethandlefromuid 21 @is"), Is.EqualTo("1=" + stage.Guard.Body.Number));
            stage.Guard.Body = null;
            Assert.That(stage.Say("battle_gethandlefromuid 21 @is"), Is.EqualTo("1=0"));
        }

        [Test]
        public void TheFallenAreStillThere()
        {
            var stage = new BattleCommandStage();
            stage.Guard.Body.SetWord("targetname", "first");
            stage.Guard.Member.Health = 0f;
            Assert.That(stage.Say("battle_isnodeoccupied 12 @is"), Is.EqualTo("1=1"));
            Assert.That(stage.Say("battle_getattachednodeuid 12 @is"), Is.EqualTo("1=21"));
            Assert.That(stage.Say("battle_getattachednodeuid 21 @is"), Is.EqualTo("1=12"));
            Assert.That(stage.Say("battle_gethitpoints first @hp"), Is.EqualTo("1=0"));
            stage.Battle.Fighters.Remove(stage.Guard);
            Assert.That(stage.Say("battle_isnodeoccupied 12 @is"), Is.EqualTo("1=0"));
            Assert.That(stage.Say("battle_gethitpoints first @hp"), Is.EqualTo("1=-1"));
            Assert.That(stage.Say("battle_getuidfromkey targetname first @is"), Is.EqualTo("2=21"));
        }

        /// <summary>A monster is found by any of three words of its body, one of the party never.</summary>
        [TestCase("targetname")]
        [TestCase("message")]
        [TestCase("sequence")]
        public void TheHealthOfAMonsterIsFoundByAName(string key)
        {
            var stage = new BattleCommandStage();
            stage.Hero.Body.SetWord(key, "9:100");
            Assert.That(stage.Say("battle_gethitpoints 9:100 @hp"), Is.EqualTo("1=-1"));
            stage.Friend.Body.SetWord(key, "9:100");
            Assert.That(stage.Say("battle_gethitpoints 9:100 @hp"), Is.EqualTo("1=60"));
            stage.Guard.Body.SetWord(key, "9:100");
            Assert.That(stage.Say("battle_gethitpoints 9:100 @hp"), Is.EqualTo("1=45.5"), "the first of them");
            stage.Guard.Body = null;
            Assert.That(stage.Say("battle_gethitpoints 9:100 @hp"), Is.EqualTo("1=60"));
            stage.Friend.Body.SetWord(key, "Big One");
            stage.Dialogs.Variables["@name$"] = "big one";
            Assert.That(stage.Say("battle_gethitpoints @name$ @hp"), Is.EqualTo("1=60"));
        }

        [TestCase("battle_getturnentuid @is", "0=-1")]
        [TestCase("battle_getturncharname @is", "0:")]
        [TestCase("battle_getattachednodeuid 12 @is", "1=0")]
        [TestCase("battle_gethandlefromuid 12 @is", "1=0")]
        [TestCase("battle_getuidfromkey targetname first @is", "2=0")]
        [TestCase("battle_gethitpoints first @is", "1=-1")]
        [TestCase("battle_isnodeoccupied 12 @is", "")]
        public void WithoutABattleThereIsNobody(string line, string answer) =>
            Assert.That(new BattleCommandStage(isFought: false).Say(line), Is.EqualTo(answer));

        [TestCase("battlestart 3 ambush", "fight '3 ambush'")]
        [TestCase("battlestart", "fight '0'")]
        [TestCase("cylcam_yawbounds 200.9 90", "keep 200 90")]
        [TestCase("bedvoladj x -150", "move -150 0 0")]
        [TestCase("bedvoladj y 5.5", "move 0 5.5 0")]
        [TestCase("bedvoladj z 7", "move 0 0 7")]
        [TestCase("bedvoladj r 7", "")]
        public void LinesOfTheConsoleWorkWithoutABattleToo(string line, string asked)
        {
            foreach (bool isFought in new[] { false, true })
            {
                var stage = new BattleCommandStage(isFought);
                stage.Type(line);
                Assert.That(string.Join("; ", stage.Asked), Is.EqualTo(asked));
            }
        }

        [Test]
        public void TheNetOfWaysIsShownAndHidden()
        {
            var stage = new BattleCommandStage(isFought: false);
            stage.Type("showbattlegrid 1");
            Assert.That(stage.Marks.IsNetShown, Is.True);
            stage.Type("showbattlegrid 0");
            Assert.That(stage.Marks.IsNetShown, Is.False);
        }

        [Test]
        public void ABattleIsWonByALine()
        {
            var stage = new BattleCommandStage();
            stage.Type("battlewin");
            Assert.That(stage.Asked, Is.EqualTo(new[] { "give victory" }));
        }
    }
}

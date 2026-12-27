using System.Linq;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>The rules by which somebody chooses in a battle.</summary>
    public sealed class BattleTacticsTests
    {
        [Test]
        public void RulesStayInTheirOrder()
        {
            Tactics tactics = MadeUpBattleFiles.Tactics(
                "sl.nal = 0\n{\n\t(hide)\n}\n\nsl.nen > 2\n{\n\t(again)\n\t(pass)\n}\ndefault\n{\n\t(moverandom)\n}");
            Assert.That(tactics.Rules.Select(rule => rule.Conditions[0].Topic), Is.EqualTo(
                new[] { Topic.Friends, Topic.Enemies, Topic.Always }));
            Assert.That(tactics.Rules.SelectMany(rule => rule.Moves).Select(move => move.Kind), Is.EqualTo(
                new[] { MoveKind.Hide, MoveKind.GoAgain, MoveKind.Pass, MoveKind.Wander }));
            Assert.That(tactics.Rules.All(rule => rule.Inner.Count == 0 && !rule.IsAnyEnough));
        }

        [TestCase("default", Topic.Always)]
        [TestCase("sl.hp < 50%", Topic.HealthShare)]
        [TestCase("sl.hp < 50", Topic.Health)]
        [TestCase("sl.naden > 0", Topic.EnemiesBeside)]
        [TestCase("sl.nen > 3", Topic.Enemies)]
        [TestCase("sl.nal = 0", Topic.Friends)]
        [TestCase("sl.isvisible", Topic.IsSeen)]
        [TestCase("gamevar:@crown = 1", Topic.Variable)]
        [TestCase("SL.HP < 50%", Topic.HealthShare)]
        [TestCase("Default", Topic.Always)]
        public void AConditionIsAboutItsTopic(string line, Topic topic)
        {
            Condition condition = MadeUpBattleFiles.Conditions(line).Single();
            Assert.That(condition.Topic, Is.EqualTo(topic));
            Assert.That(condition.Variable, Is.EqualTo(topic == Topic.Variable ? "@crown" : null));
        }

        [TestCase("<", Comparison.Less)]
        [TestCase("=", Comparison.Equal)]
        [TestCase(">", Comparison.More)]
        [TestCase("!", Comparison.Unequal)]
        public void ASignComparesWithTheNumber(string sign, Comparison comparison)
        {
            Condition condition = MadeUpBattleFiles.Conditions($"gamevar:@crown {sign} 217").Single();
            Assert.That(condition.Comparison, Is.EqualTo(comparison));
            Assert.That(condition.Number, Is.EqualTo(217));
        }

        [Test]
        public void TheNameOfAVariableIsKeptAsItIsWritten()
        {
            Condition condition = MadeUpBattleFiles.Conditions("gamevar:B[$@Nest_Id$] > 40").Single();
            Assert.That(condition.Variable, Is.EqualTo("B[$@Nest_Id$]"));
            Assert.That(condition.Number, Is.EqualTo(40));
        }

        [Test]
        public void AllConditionsHaveToHold()
        {
            Rule rule = MadeUpBattleFiles.Tactics(
                "sl.hp < 50%, gamevar:@crown = 1,\tsl.isvisible\n{\n\t(pass)\n}\n").Rules[0];
            Assert.That(rule.IsAnyEnough, Is.False);
            Assert.That(rule.Conditions.Select(condition => condition.Topic), Is.EqualTo(
                new[] { Topic.HealthShare, Topic.Variable, Topic.IsSeen }));
            Assert.That(rule.Conditions[0].Number, Is.EqualTo(50));
        }

        [Test]
        public void OneConditionIsEnoughBehindOr()
        {
            Rule rule = MadeUpBattleFiles.Tactics(
                "<OR> gamevar:@crown = 1, sl.nal ! 2\n{\n\t(pass)\n}\n").Rules[0];
            Assert.That(rule.IsAnyEnough, Is.True);
            Assert.That(rule.Conditions.Count, Is.EqualTo(2));
            Assert.That(rule.Conditions[0].Variable, Is.EqualTo("@crown"));
            Assert.That(rule.Conditions[1].Comparison, Is.EqualTo(Comparison.Unequal));
        }

        [Test]
        public void OrIsForItsRuleAlone()
        {
            Tactics tactics = MadeUpBattleFiles.Tactics(
                "<OR> gamevar:@crown = 1, sl.nal ! 2\n{\n\tsl.nen > 1, sl.nal = 0\n\t{\n\t\t(pass)\n\t}\n}\n"
                + "sl.nen > 1, sl.nal = 0\n{\n\t(pass)\n}\n");
            Assert.That(tactics.Rules.Select(rule => rule.IsAnyEnough), Is.EqualTo(new[] { true, false }));
            Assert.That(tactics.Rules[0].Inner.Single().IsAnyEnough, Is.False);
        }

        [Test]
        public void SeveralBlanksPartWordsAsOneDoes()
        {
            Rule rule = MadeUpBattleFiles.Tactics(
                "sl.hp  <\t50% ,\n  gamevar:@crown   =  1  \n\n{\n  2:  (range  ne\t \"RatSpit\")  \n}\n").Rules.Single();
            Assert.That(rule.Conditions.Select(condition => condition.Topic), Is.EqualTo(
                new[] { Topic.HealthShare, Topic.Variable }));
            Assert.That(rule.Conditions.Select(condition => condition.Number), Is.EqualTo(new[] { 50, 1 }));
            Assert.That(rule.Conditions[1].Variable, Is.EqualTo("@crown"));
            Assert.That(rule.Moves.Single().Share, Is.EqualTo(2));
            Assert.That(rule.Moves.Single().Words, Is.EqualTo(new[] { "RatSpit" }));
        }

        [Test]
        public void WhatStandsBehindANumberCountsForNothing()
        {
            Rule rule = MadeUpBattleFiles.Tactics(
                "sl.hp < 50% <OR> gamevar:@crown = 1, sl.nen > 1\n{\n\t(pass)\n}\n").Rules[0];
            Assert.That(rule.IsAnyEnough, Is.False);
            Assert.That(rule.Conditions.Select(condition => condition.Topic), Is.EqualTo(
                new[] { Topic.HealthShare, Topic.Enemies }));
            Assert.That(rule.Conditions[0].Number, Is.EqualTo(50));
        }

        [TestCase("(pass)", MoveKind.Pass, "")]
        [TestCase("(moverandom)", MoveKind.Wander, "")]
        [TestCase("(again)", MoveKind.GoAgain, "")]
        [TestCase("(hide)", MoveKind.Hide, "")]
        [TestCase("(invoke 20000:7)", MoveKind.Invoke, "20000:7")]
        [TestCase("(gamevar @crown 1)", MoveKind.SetNumber, "@crown|1")]
        [TestCase("(gamevar @Next B[$@nest_id$])", MoveKind.SetNumber, "@Next|B[$@nest_id$]")]
        [TestCase("(gamestring @song$ @other_song$)", MoveKind.SetText, "@song$|@other_song$")]
        [TestCase(
            "(spawn \"Tall Rat\" 74 \"rat_out\" 20000:8)", MoveKind.Bring, "Tall Rat|74|rat_out|20000:8")]
        [TestCase("(spawn \"Tall Rat\" 74 rat_out)", MoveKind.Bring, "Tall Rat|74|rat_out")]
        public void AMoveWithoutAnAimHasAllItsWords(string line, MoveKind kind, string words)
        {
            Move move = MadeUpBattleFiles.Move(line);
            Assert.That(move.Kind, Is.EqualTo(kind));
            Assert.That(string.Join("|", move.Words), Is.EqualTo(words));
            Assert.That(move.Aim.Kind, Is.EqualTo(AimKind.Nobody));
            Assert.That(move.Share, Is.EqualTo(0));
        }

        [TestCase("(beat ae)", MoveKind.Beat, "")]
        [TestCase("(beat ae \"RatBite\")", MoveKind.Beat, "RatBite")]
        [TestCase("(range ae RatSpit)", MoveKind.Shoot, "RatSpit")]
        [TestCase("(range ae \"%%%Rat Spit\")", MoveKind.Shoot, "%%%Rat Spit")]
        [TestCase("(attack ae)", MoveKind.Attack, "")]
        [TestCase("(moveto ae)", MoveKind.Approach, "")]
        [TestCase("(effect ae \"add_hp=200 haste=1\")", MoveKind.Affect, "add_hp=200 haste=1")]
        [TestCase("(BEAT AE)", MoveKind.Beat, "")]
        public void AMoveWithAnAimHasTheOtherWords(string line, MoveKind kind, string words)
        {
            Move move = MadeUpBattleFiles.Move(line);
            Assert.That(move.Kind, Is.EqualTo(kind));
            Assert.That(string.Join("|", move.Words), Is.EqualTo(words));
            Assert.That(move.Words.Count, Is.EqualTo(words.Length > 0 ? 1 : 0));
            Assert.That(move.Aim.Kind, Is.EqualTo(AimKind.EnemyBeside));
        }

        [TestCase("sl", AimKind.Himself, AimChoice.Any)]
        [TestCase("ne", AimKind.NearestEnemy, AimChoice.Any)]
        [TestCase("ae", AimKind.EnemyBeside, AimChoice.Any)]
        [TestCase("*e", AimKind.AnyEnemy, AimChoice.Any)]
        [TestCase("nelohp", AimKind.NearestEnemy, AimChoice.LeastHealth)]
        [TestCase("nehihp", AimKind.NearestEnemy, AimChoice.MostHealth)]
        [TestCase("aehihp", AimKind.EnemyBeside, AimChoice.MostHealth)]
        [TestCase("*elohp", AimKind.AnyEnemy, AimChoice.LeastHealth)]
        [TestCase("*ehihp", AimKind.AnyEnemy, AimChoice.MostHealth)]
        public void AnAimIsSomebody(string word, AimKind kind, AimChoice choice)
        {
            Aim aim = MadeUpBattleFiles.Move($"(range {word} \"RatSpit\")").Aim;
            Assert.That(aim.Kind, Is.EqualTo(kind));
            Assert.That(aim.Choice, Is.EqualTo(choice));
            Assert.That(aim.Key, Is.Null);
            Assert.That(aim.Value, Is.Null);
        }

        [TestCase("&uid=%74", "uid", "74")]
        [TestCase("&uid=%@cheese", "uid", "@cheese")]
        [TestCase("&targetname=Door2", "targetname", "Door2")]
        public void AnAimCanBeABlock(string word, string key, string value)
        {
            Move move = MadeUpBattleFiles.Move($"(range {word} \"RatSpit\")");
            Assert.That(move.Aim.Kind, Is.EqualTo(AimKind.Block));
            Assert.That(move.Aim.Key, Is.EqualTo(key));
            Assert.That(move.Aim.Value, Is.EqualTo(value));
            Assert.That(move.Words, Is.EqualTo(new[] { "RatSpit" }));
        }

        [Test]
        public void MovesHaveTheirShareOrNone()
        {
            Rule rule = MadeUpBattleFiles.Tactics(
                "default\n{\n\t(gamevar @crown 0)\n\t10: (beat ae)\n\t2:(range ne)\n\t(again)\n}\n").Rules[0];
            Assert.That(rule.Moves.Select(move => move.Share), Is.EqualTo(new[] { 0, 10, 2, 0 }));
            Assert.That(rule.Moves.Select(move => move.Kind), Is.EqualTo(
                new[] { MoveKind.SetNumber, MoveKind.Beat, MoveKind.Shoot, MoveKind.GoAgain }));
        }

        [Test]
        public void ANumberSignHidesTheRestOfTheLine()
        {
            Tactics tactics = MadeUpBattleFiles.Tactics(
                "# (beat ae) }\n\n#default\n#{\n#\t(hide)\n#}\n\nsl.nen > 2\n{\n#\t4: (attack ne) {\n\t(pass) # (hide)\n"
                + "#\t(again)\n}\n# the end\n");
            Rule rule = tactics.Rules.Single();
            Assert.That(rule.Conditions.Single().Topic, Is.EqualTo(Topic.Enemies));
            Assert.That(rule.Moves.Select(move => move.Kind), Is.EqualTo(new[] { MoveKind.Pass }));
        }

        [Test]
        public void ARuleCanHaveRulesInside()
        {
            Tactics tactics = MadeUpBattleFiles.Tactics(
                "gamevar:@crown = 1\n{\n\n\tsl.naden > 0\n\t{\n\t\t4: (beat ae)\n\t}\n\n\tdefault\n\t{\n\t\t(pass)\n\t}\n}\n\n"
                + "default\n{\n\t(hide)\n}\n");
            Assert.That(tactics.Rules.Count, Is.EqualTo(2));
            Rule outer = tactics.Rules[0];
            Assert.That(outer.Moves, Is.Empty);
            Assert.That(outer.Inner.Select(rule => rule.Conditions[0].Topic), Is.EqualTo(
                new[] { Topic.EnemiesBeside, Topic.Always }));
            Assert.That(outer.Inner[0].Moves.Single().Share, Is.EqualTo(4));
            Assert.That(outer.Inner[0].Inner, Is.Empty);
            Assert.That(tactics.Rules[1].Moves.Single().Kind, Is.EqualTo(MoveKind.Hide));
        }

        [Test]
        public void LinesCanEndWithACarriageReturn()
        {
            Rule rule = MadeUpBattleFiles.Tactics(
                "\r\nsl.isvisible\r\n{\r\n\t2: (range ne RatSpit)\r\n\t(gamevar @crown 1)\r\n}\r\n").Rules.Single();
            Assert.That(rule.Conditions.Single().Topic, Is.EqualTo(Topic.IsSeen));
            Assert.That(rule.Moves[0].Words, Is.EqualTo(new[] { "RatSpit" }));
            Assert.That(rule.Moves[1].Words, Is.EqualTo(new[] { "@crown", "1" }));
        }

        [TestCase("default\n{\n\t(pass)\n", TestName = "ARuleWithoutAnEndIsBroken")]
        [TestCase("default\n{\n\t(pass\n\t(hide)\n}\n", TestName = "AMoveWithoutAnEndIsBroken")]
        [TestCase("default\n{\n\t(dance ne)\n}\n", TestName = "AnUnknownMoveIsBroken")]
        [TestCase("default\n{\n\t(beat)\n}\n", TestName = "AMoveWithoutItsAimIsBroken")]
        [TestCase("default\n{\n\t(beat xe)\n}\n", TestName = "AnUnknownAimIsBroken")]
        [TestCase("default\n{\n\t(beat nemood)\n}\n", TestName = "AnUnknownChoiceIsBroken")]
        [TestCase("sl.mood > 2\n{\n\t(pass)\n}\n", TestName = "AnUnknownConditionIsBroken")]
        [TestCase("sl.hp\n{\n\t(pass)\n}\n", TestName = "AConditionWithoutASignIsBroken")]
        public void BrokenTacticsAreNoneAndLogged(string text)
        {
            var files = new MadeUpBattleFiles();
            Assert.That(files.TacticsOf(text), Is.Null);
            Assert.That(files.Logged.Count, Is.EqualTo(1));
            Assert.That(files.Logged[0], Does.Contain("rat.txt"));
        }

        [Test]
        public void WithoutAFileThereIsNoneAndNothingIsLogged()
        {
            var files = new MadeUpBattleFiles();
            Assert.That(files.TacticsAt("battle/ai/nobody.txt"), Is.Null);
            Assert.That(files.Logged, Is.Empty);
        }
    }
}

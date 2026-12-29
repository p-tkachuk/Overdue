using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Dialogs;

namespace Overdue.Tests
{
    /// <summary>What stands behind the commands of a file, for whoever reads ahead what it names.</summary>
    public sealed class DialogCalledTests
    {
        private const string FILE = "gameflow/yard.ape";

        private DialogStage stage;

        [SetUp]
        public void MakeStage() => stage = new DialogStage();

        [Test]
        public void ItIsFoundWhereverACommandStands()
        {
            stage.Add(FILE, new DialogFile()
                .Window("1:1")
                .Switch("1:2", Command.Line("wave first 2"), Command.Scene("played 0 1:2"))
                .Switch(
                    "1:3",
                    Command.If("no", Command.While("no", Command.Line("wave deep"))).Else(Command.Line("wave other")))
                .Switch("7:1", Command.Line("wave last")));

            Assert.That(Called("wave"), Is.EqualTo(new[] { "deep", "first", "last", "other" }));
            Assert.That(Called("PlayScene"), Is.EqualTo(new[] { "played" }));
            Assert.That(Called("wave", "playscene"), Is.EqualTo(new[] { "deep", "first", "last", "other", "played" }));
        }

        [Test]
        public void EachIsGivenOnceAndCaseDoesNotCount()
        {
            stage.Add(FILE, new DialogFile().Switch(
                "1:1", Command.Line("WAVE Somebody"), Command.Line("wave somebody 3"), Command.Line("Bow somebody"),
                Command.Line("PlayScene yard_a"), Command.Scene("YARD_A")));

            Assert.That(Called("Wave").Select(word => word.ToLowerInvariant()), Is.EqualTo(new[] { "somebody" }));
            Assert.That(Called("playscene").Select(word => word.ToLowerInvariant()), Is.EqualTo(new[] { "yard_a" }));
        }

        [Test]
        public void WhatOnlyTheRunningEntryKnowsIsLeftOut()
        {
            stage.Add(FILE, new DialogFile().Switch(
                "1:1", Command.Line("wave who$"), Command.Line("wave \"who$\""), Command.Line("wave \"two words\" 1"),
                Command.Line("wave"), Command.Line("wave \"\""), Command.Scene("name$"),
                Command.Console("wave there"), Command.Line("waves there"), Command.Target("wave there")));

            Assert.That(Called("wave"), Is.EqualTo(new[] { "two words", "who$" }));
            Assert.That(Called("playscene"), Is.Empty);
        }

        [Test]
        public void AnyArgumentCanBeAskedFor()
        {
            stage.Add(FILE, new DialogFile().Switch(
                "1:1", Command.Line("wave @one two 3"), Command.Line("wave four"), Command.Line("wave five name$"),
                Command.Scene(" played  0 1:2")));

            Assert.That(stage.Dialogs.CalledWith("yard", new[] { "wave" }, 1), Is.EqualTo(new[] { "two" }));
            Assert.That(
                stage.Dialogs.CalledWith("yard", new[] { "wave", "playscene" }, 2),
                Is.EquivalentTo(new[] { "3", "1:2" }));
        }

        [Test]
        public void ACallCanBeAskedForAsAWhole()
        {
            stage.Add(FILE, new DialogFile().Switch(
                "1:1", Command.Line("wave one & \"two words\""), Command.Line("Wave one & \"two words\""),
                Command.Line("wave name$ two"), Command.Line("bow one"), Command.Console("wave there"),
                Command.Line("wave")));

            string[] calls = stage.Dialogs.CallsOf("yard", "WAVE").Select(words => string.Join("|", words)).ToArray();
            Assert.That(calls, Is.EqualTo(new[] { "one|&|two words", "one|&|two words", string.Empty }));
            Assert.That(stage.Dialogs.CallsOf("nowhere", "wave"), Is.Empty);
        }

        [Test]
        public void AFileThatIsNotThereOrBrokenHasNothing()
        {
            stage.Add("gameflow/broken.ape", new byte[] { 1, 2, 3 });

            Assert.That(Called("wave"), Is.Empty);
            Assert.That(stage.Dialogs.CalledWith("broken", new[] { "wave" }, 0), Is.Empty);
            Assert.That(stage.Log, Is.Empty, "who reads it to run it tells of that");
        }

        [Test]
        public void TheFileOfABattleIsNamedFromTheFolderOfTheDialogs()
        {
            stage.Add("battle/yard/yard1/yard1.ape", new DialogFile().Switch("1:1", Command.Line("wave rat")));
            Assert.That(
                stage.Dialogs.CalledWith("../battle/yard/yard1/yard1", new[] { "wave" }, 0),
                Is.EqualTo(new[] { "rat" }));
        }

        [Test]
        public void NothingRunsAndNothingIsTakenUp()
        {
            stage.Level.Switch("1:1", Command.Line("wave here"));
            stage.Enter();
            stage.Add(FILE, new DialogFile().Switch("1:1", Command.Line("wave there")).Switch("1:2"));

            Assert.That(Called("wave"), Is.EqualTo(new[] { "there" }));
            Assert.That(stage.Asked, Is.Empty);
            Assert.That(stage.Story.Open.Files, Is.EqualTo(new[] { DialogStage.LEVEL }));
            Assert.That(stage.Run.Run("1:2"), Is.False);
            stage.Do("1:1");
            Assert.That(stage.Taken(), Is.EqualTo(new[] { "wave here" }));
        }

        private string[] Called(params string[] commands)
        {
            IReadOnlyCollection<string> called = stage.Dialogs.CalledWith("yard", commands, 0);
            return called.OrderBy(word => word.ToLowerInvariant(), System.StringComparer.Ordinal).ToArray();
        }
    }
}

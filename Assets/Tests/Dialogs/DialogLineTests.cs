using System;
using NUnit.Framework;
using Overdue.Asking;

namespace Overdue.Tests
{
    /// <summary>The lines with which dialogs ask other parts for something.</summary>
    public sealed class DialogLineTests
    {
        private DialogStage stage;

        [SetUp]
        public void SetUp() => stage = new DialogStage();

        [Test]
        public void ALineIsPartedAtBlanks()
        {
            ICall call = Say("give\t\"a long sword\"  bob 12 ");

            Assert.That(call.Name, Is.EqualTo("give"));
            Assert.That(call.Count, Is.EqualTo(3));
            Assert.That(call.Text(0), Is.EqualTo("a long sword"));
            Assert.That(call.Text(1), Is.EqualTo("bob"));
            Assert.That(call.Text(2), Is.EqualTo("12"));
            Assert.That(call.Number(2), Is.EqualTo(12.0));
        }

        [Test]
        public void ALineCanHaveNoArguments()
        {
            ICall call = Say("stop");

            Assert.That(call.Name, Is.EqualTo("stop"));
            Assert.That(call.Count, Is.EqualTo(0));
            Assert.That(call.Rest, Is.EqualTo(string.Empty));
        }

        [Test]
        public void WordsAreNamesOfNumbers()
        {
            ICall call = Say("move x M[$at$] \"7 steps\" func_abs[-2] count$ nobody");

            Assert.That(call.Number(0), Is.EqualTo(5.5));
            Assert.That(call.Number(1), Is.EqualTo(8.0));
            Assert.That(call.Number(2), Is.EqualTo(7.0));
            Assert.That(call.Number(3), Is.EqualTo(2.0));
            Assert.That(call.Number(4), Is.EqualTo(31.0), "the number that the text begins with");
            Assert.That(call.Number(5), Is.EqualTo(0.0));
        }

        [Test]
        public void WordsAreNamesOfTexts()
        {
            ICall call = Say("greet who$ \"who$\" who nobody$");

            Assert.That(call.Text(0), Is.EqualTo("Ann"));
            Assert.That(call.Text(1), Is.EqualTo("who$"));
            Assert.That(call.Text(2), Is.EqualTo("who"));
            Assert.That(call.Text(3), Is.EqualTo(string.Empty));
        }

        [Test]
        public void WhatIsWrittenCanBeAsked()
        {
            ICall call = Say("show box who$  message=\"Hello there\" x");

            Assert.That(call.Word(0), Is.EqualTo("box"));
            Assert.That(call.Word(1), Is.EqualTo("who$"));
            Assert.That(call.Word(2), Is.EqualTo("message=\"Hello"));
            Assert.That(call.Rest, Is.EqualTo("box who$  message=\"Hello there\" x"));
        }

        [Test]
        public void ACommandAnswers()
        {
            Say("ask M[$at$] name$ @here", call =>
            {
                call.Answer(0, 2.5);
                call.Answer(1, "Bob");
                call.Answer(2, 1.0 / 3.0);
            });

            Assert.That(stage.Story.Variables.Array('M')[4], Is.EqualTo(2.5f));
            Assert.That(stage.Run.Text("name$"), Is.EqualTo("Bob"));
            Assert.That(stage.Run.Number("@here"), Is.EqualTo(1.0 / 3.0));
        }

        [Test]
        public void TheNextCommandReadsTheAnswer()
        {
            stage.Level.Switch(
                "1:1", Command.Line("ask @it"), Command.If(new Sum("@it", "==", 6), Command.Line("six")));
            stage.Enter();
            stage.Commands.Add("ask", call => call.Answer(0, 6));

            stage.Do("1:1");

            Assert.That(stage.Taken(), Is.EqualTo(new[] { "six" }));
        }

        private ICall Say(string line, Action<ICall> command = null)
        {
            stage.Level.Switch("1:1", Command.Line(line));
            stage.Enter().Run.Set("x", 5.5);
            stage.Run.Set("at", 4);
            stage.Run.Set("M[4]", 8);
            stage.Run.Set("who$", "Ann");
            stage.Run.Set("count$", "31 of them");
            if (command != null)
            {
                stage.Commands.Add(line.Split(' ')[0], command);
            }

            stage.Do("1:1");
            return stage.Commands.Last;
        }
    }
}

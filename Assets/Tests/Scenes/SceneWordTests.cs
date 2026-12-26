using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>The commands by which dialogs and the console ask for scenes.</summary>
    public sealed class SceneWordTests
    {
        private static readonly Vector3 HERE = new Vector3(100f, 200f, 50f);

        private static SceneStage Stage() => new SceneStage()
            .Write("first", new ScriptText().Orders((0f, "sequence=1:1"), (0.5f, "sequence=1:2")))
            .Write("second", new ScriptText().Orders((0f, "sequence=2:1"), (0.5f, "sequence=2:2")))
            .Write("third", new ScriptText().Orders((0f, "sequence=3:1"), (0.5f, "sequence=3:2")))
            .Enter();

        [TestCase("playscene first", true, false)]
        [TestCase("loopscene first", true, true)]
        [TestCase("playambient first", false, false)]
        [TestCase("loopambient first", false, true)]
        [TestCase("playscene @one$", true, false)]
        public void AScriptIsPlayed(string line, bool isScene, bool loops)
        {
            SceneStage stage = Stage();
            stage.Dialogs.Say(line + " 0 0:0 null null 0 0 false false");
            Assert.That(stage.Held != Things.None, Is.EqualTo(isScene));

            stage.Tick(6);
            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1; entry 1:2" + (loops ? "; entry 1:1" : "")));
        }

        [TestCase("playscene first 0 5:12 null null 0 0 false", "entry 1:1; entry 1:2; entry 5:12")]
        [TestCase("playscene first 0 0:0 null null 0 0 false", "entry 1:1; entry 1:2")]
        [TestCase("playscene first 0 @two$ null null 0 0 false", "entry 1:1; entry 1:2; entry @two$")]
        [TestCase("playambient first 0 5:0012", "entry 1:1; entry 1:2; entry 5:0012")]
        [TestCase("playambient nothing 0 5:12", "entry 5:12")]
        public void AnEntryFollows(string line, string expected)
        {
            SceneStage stage = Stage();
            stage.Dialogs.Say(line);
            stage.Tick(6);

            Assert.That(stage.Hear(), Is.EqualTo(expected));
        }

        [TestCase("playscene first", true)]
        [TestCase("playscene first 0 0:0 null null 0 0 true false", true)]
        [TestCase("playscene first 0 0:0 null null 0 0 yes", true)]
        [TestCase("playscene first 0 0:0 null null 0 0 FALSE", false)]
        [TestCase("playambient first", false)]
        public void TheViewGlidesBackUnlessItIsToldNot(string line, bool glides)
        {
            SceneStage stage = Stage();
            stage.Dialogs.Say(line);
            stage.Tick(6);

            Assert.That(stage.Said.Contains("zip"), Is.EqualTo(glides));
        }

        [TestCase("PlayerChar0 9:1", true)]
        [TestCase("PlayerChar0 9:1 NULL NULL TRUE", true)]
        [TestCase("9:1 9:1", true)]
        [TestCase("gate 9:1", true)]
        [TestCase("@one$ @two$", true)]
        [TestCase("PlayerChar0 NULL", false)]
        [TestCase("PlayerChar0 9:7", false)]
        [TestCase("null 9:1", false)]
        [TestCase("9:1", false)]
        public void TheTwoAreFoundByTheirNames(string names, bool areBoth)
        {
            SceneStage stage = new SceneStage().Write("fourth", new ScriptText()
                .StandsBetween(2, new Vector3(0f, 0f, 0.5f), 2).Orders(2, (0f, "linkent=9:2,2")).Lasts(1f)).Enter();
            stage.Add("9:1", "clerk", new Vector3(100f, 200f, 0f));
            stage.Add("first", "clerk", new Vector3(200f, 200f, 0f));
            stage.Add("second", "clerk", new Vector3(300f, 200f, 0f));
            stage.AddBody("func_wall", HERE, HERE + new Vector3(10f, 10f, 10f), ("targetname", "Gate"));
            Entity seen = stage.Add("9:2", "clerk", HERE);
            stage.Dialogs.Say("playambient fourth 0 0:0 " + names);

            Assert.That(seen.Place != Vector3.Zero, Is.EqualTo(areBoth));
        }

        [TestCase("stopscene first", "")]
        [TestCase("stopambient FIRST", "")]
        [TestCase("stopscene second", "entry 1:2")]
        [TestCase("stopscene nothing", "entry 1:2")]
        [TestCase("stopambient *", "entry 1:2")]
        [TestCase("stopscene *", "")]
        [TestCase("stopscene @one$", "")]
        [TestCase("stopambient @one$", "")]
        public void ASceneIsStopped(string line, string expected)
        {
            SceneStage stage = Stage();
            stage.Dialogs.Say("playscene first 0 0:0 null null 0 0 false");
            stage.Hear();
            stage.Dialogs.Say(line);
            stage.Tick(6);

            Assert.That(stage.Hear(), Is.EqualTo(expected));
        }

        [TestCase("stopambient *", "entry 3:2")]
        [TestCase("stopscene *", "entry 1:2; entry 2:2")]
        [TestCase("stopscene second", "entry 1:2; entry 3:2")]
        public void OfSeveralOnlyThoseThatAreMeantAreStopped(string line, string expected)
        {
            SceneStage stage = Stage();
            stage.Dialogs.Say("playambient first");
            stage.Dialogs.Say("playambient second");
            stage.Dialogs.Say("playscene third 0 0:0 null null 0 0 false");
            stage.Hear();
            stage.Dialogs.Say(line);
            stage.Tick(6);

            Assert.That(stage.Hear(), Is.EqualTo(expected));
        }

        [TestCase("chainscripts first second third")]
        [TestCase("chainscripts first & second & third")]
        [TestCase("chainscripts first, second,third")]
        [TestCase("chainscripts @one$ @two$ third")]
        [TestCase("chainscripts FIRST Second third")]
        public void ScriptsAreChained(string line)
        {
            SceneStage stage = Stage();
            stage.Dialogs.Say(line);
            stage.Dialogs.Say("playscene first 0 0:0 null null 0 0 false");
            stage.Tick(16);

            Assert.That(
                stage.Hear(), Is.EqualTo("entry 1:1; entry 1:2; entry 2:1; entry 2:2; entry 3:1; entry 3:2"));
        }

        [Test]
        public void ScriptsCanBeChainedWhileTheyPlay()
        {
            SceneStage stage = Stage();
            stage.Dialogs.Say("playambient first");
            stage.Tick(2);
            stage.Dialogs.Say("chainscripts first second");
            stage.Tick(4);

            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1; entry 1:2; entry 2:1"));
        }

        [Test]
        public void EightWordsAreReadAndNoMore()
        {
            SceneStage stage = Stage();
            stage.Dialogs.Say("chainscripts a b c d e first second third");
            stage.Dialogs.Say("playambient first");
            stage.Tick(16);
            Assert.That(stage.Hear(), Does.EndWith("entry 3:2"));

            stage = Stage();
            stage.Dialogs.Say("chainscripts a b c d e f g first second");
            stage.Dialogs.Say("playambient first");
            stage.Tick(16);
            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1; entry 1:2"));
        }

        [Test]
        public void TheFourthWordIsTheSourceAndTheFifthTheTarget()
        {
            SceneStage stage = new SceneStage().Write("fourth", new ScriptText().Stands(0, HERE).Stands(1, HERE)
                .Orders(0, (0f, "relent=source;hidden=1")).Orders(1, (0f, "relent=target")).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", HERE);
            stage.Dialogs.Say("playscene fourth 0 0:0 9:1 PlayerChar0");
            Assert.That((clerk.Look.IsHidden, stage.Leader.Look.IsHidden), Is.EqualTo((true, false)));
            Assert.That(stage.Leader.Driver, Is.EqualTo(Driver.Scene));
        }

        [TestCase("9:1 9:2 0 0", "clerk cat")]
        [TestCase("9:1 9:2 2 0", "cat cat")]
        [TestCase("9:1 9:2 0 1", "clerk clerk")]
        [TestCase("null null 1 2", "clerk cat")]
        [TestCase("null null 1 number", "clerk cat")]
        [TestCase("9:1 9:2 2048 -1", "clerk cat")]
        [TestCase("cat 9:2 0 0", "gull cat")]
        public void ANumberGoesBeforeANameAndTheMapsNameBeforeAnEntry(string words, string expected)
        {
            SceneStage stage = new SceneStage().Write("fourth", new ScriptText().Stands(1, HERE).Stands(2, HERE)
                .Orders(1, (0f, "relent=source;swapmdl=source")).Orders(2, (0f, "relent=target;hidden=1"))
                .Lasts(1f)).Enter();
            stage.Add("9:1", "clerk", HERE);
            stage.Add("9:2", "cat", HERE);
            stage.Add("cat", "dog", HERE);
            stage.Add(new Dictionary<string, string> { ["classname"] = "gull", ["targetname"] = "cat" }, HERE);
            Assert.That(stage.Level.Find(SceneCall.NUMBER).Kind.Name, Is.EqualTo("cat"));
            stage.Dialogs.Say($"playscene fourth 0 0:0 {words}");

            string source = stage.Level.Entities.Single(one => one.Look.Model == "source").Kind.Name;
            string target = stage.Level.Entities.Single(one => one.Look.IsHidden).Kind.Name;
            Assert.That($"{source} {target}", Is.EqualTo(expected));
        }

        [Test]
        public void OneNameChainsNothing()
        {
            SceneStage stage = Stage();
            stage.Dialogs.Say("chainscripts first");
            stage.Dialogs.Say("playambient first");
            stage.Tick(8);

            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1; entry 1:2"));
        }

        [Test]
        public void AnActorIsToldToLetGo()
        {
            SceneStage stage = new SceneStage().Write("first", new ScriptText().Stands(0, HERE).Stands(1, HERE)
                .Stands(2, HERE).Orders(0, (0f, "linkent=9:1;hidden=1")).Orders(1, (0f, "linkent=9:2"))
                .Orders(2, (0f, "linkent=PlayerChar0")).Lasts(1f)).Enter();
            Entity clerk = stage.Add("9:1", "clerk", HERE);
            Entity cat = stage.Add("9:2", "cat", HERE);
            stage.Dialogs.Say("playambient first");
            stage.Dialogs.Say("UnlinkEntity @one$ 0");
            stage.Dialogs.Say("UnlinkEntity First 2");
            stage.Dialogs.Say("UnlinkEntity first 70");
            stage.Dialogs.Say("UnlinkEntity nothing 1");
            stage.Tick();

            Assert.That((clerk.Driver, clerk.Look.IsHidden), Is.EqualTo((Driver.Nobody, false)));
            Assert.That((cat.Driver, stage.Leader.Driver), Is.EqualTo((Driver.Scene, Driver.Scene)));
        }

        [Test]
        public void TheConsolePlaysASceneThatGlidesBack()
        {
            SceneStage stage = Stage();
            stage.Console.Say("ui_chainscripts first second");
            stage.Console.Say("ui_playscene first");
            Assert.That(stage.Held, Is.Not.EqualTo(Things.None));
            stage.Tick(12);

            Assert.That(stage.Hear(), Is.EqualTo("entry 1:1; entry 1:2; entry 2:1; entry 2:2; center; zip"));
        }
    }
}

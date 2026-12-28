using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using Overdue.Basics;
using Overdue.Play;
using Overdue.Stories;
using Overdue.Tools.DebugMenu;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Overdue.Tests
{
    /// <summary>
    /// The debug menu over a game with a made-up party: Rho leads and Paco is with them. Grumpos has been met, and
    /// Fatima has not. Controls are found by the beginning of what they say about themselves.
    /// </summary>
    internal sealed class DebugMenuStage : IDisposable
    {
        private const string RECORDS = @"
#npc Rho
{
	classname string ""character_rho""
	desc string ""Knows it all.""
}
#npc Paco
{
	classname string ""character_paco""
}
#npc Grumpos
{
	classname string ""character_grumpos""
}
#npc Fatima
{
	classname string ""character_fatima""
}
#npc Doorman
{
	desc string ""Nobody to take along.""
}
#object Iron Kettle
{
	type string ""weapon""
	usable_by string ""rho""
	damage string ""tohit=90;hp=300.0""
}
#object Big Cell
{
	type string ""shield""
	effect string ""add_max_nrg=400;add_max_shields=20""
	current_nrg int 400
	max_nrg int 80
}
#object Block Ring
{
	type string ""aux""
	effect string ""add_block=17""
}
#object Block Band
{
	type string ""aux""
	effect string ""add_block=20""
}
#object Speed Ring
{
	type string ""aux""
	effect string ""add_beatspeed=34""
}
#object Ointment
{
	type string ""item""
	desc string ""Smells of tar.""
	effect string ""add_hp=100""
}
#object Tin Key
{
	type string ""special""
}
#object Lifeflower Petal
{
	type string ""special""
}
#object Whistle
{
	type string ""battleskill""
	owner string ""rho""
	bouge_cost int 30
}
#object Loud Whistle
{
	type string ""battleskill""
	owner string ""rho""
	bouge_cost int 70
}
#mystech Crate
{
	type string ""mystech""
	Function1a string ""open""
}
#mystech Sealed Crate
{
	type string ""mystech""
	Function1a string ""MossBug, green, yellow""
	HexNodeGreen string ""FernBug, 7""
	hardcoded int 1
}
";

        private static readonly string[] PEOPLE = { "rho", "paco", "grumpos", "fatima" };

        private readonly GameObject parent = new GameObject("DebugMenuStage");

        public DebugMenuStage()
        {
            var files = new MadeUpFiles();
            files.All["objects/things.gdb"] = GameText.ENCODING.GetBytes(RECORDS);
            files.All["models/entity.dat"] = GameText.ENCODING.GetBytes(string.Concat(PEOPLE.Select(name =>
                MadeUpTable.Line(
                    "character_" + name, "char", box: "-12|-12|0|12|12|64", gait: "60|180", speed: "6") + "\r\n")));
            var map = new MadeUpMap
            {
                Things = "{ \"classname\" \"worldspawn\" }"
                    + "{ \"classname\" \"info_player_start\" \"origin\" \"8 16 24\" }",
            };
            files.All["maps/room.bsp"] = map.ToFile();

            Parts = MadeUpParts.Of(files, _ => { }, Tables());
            Game = new Game(Parts, null);
            var story = new Story();
            foreach (string name in new[] { "Rho", "Paco", "Grumpos" })
            {
                Parts.Party.Members.Join(story.Party, name);
            }

            Parts.Party.Members.Leave(story.Party, "Grumpos");
            Game.Begin(story);
            Game.EnterMap("room");
            Wait();
            Screen = DebugMenuScreen.Create(parent.transform);
        }

        public Parts Parts { get; }

        public Game Game { get; }

        public DebugMenuScreen Screen { get; }

        public Party Party => Game.Story.Party;

        public Member Rho => Party.Find("Rho");

        public void Dispose()
        {
            Parts.Dispose();
            Object.DestroyImmediate(parent);
        }

        /// <summary>Opens the menu on a page, by what goes on in the game now or as if a battle did.</summary>
        public void Open(string page, bool isInBattle = false)
        {
            Screen.Open(isInBattle
                ? new PlayedStory(Parts, Game.Story, true, false) : DebugMenuOpener.StoryOf(Game, Parts));
            Click($"This page. Its key is {Array.IndexOf(new[] { "Characters", "Inventory", "MysTech" }, page) + 1}");
        }

        /// <summary>Saves the game, and goes on with what the save says.</summary>
        public void SaveAndGoOn()
        {
            Game.Continue(Game.Saves.Read(Game.Saves.Write(Game.Story, Game.Level, string.Empty)));
            Wait();
        }

        public void Click(string help, int number = 0)
        {
            Button button = Controls<Button>(help).ElementAtOrDefault(number);
            Assert.That(button, Is.Not.Null, $"There is no button that says \"{help}\".");
            Assert.That(button.interactable, Is.True, $"The button that says \"{help}\" is off.");
            button.onClick.Invoke();
            Show();
        }

        /// <summary>Presses a small button that goes on for as long as it is held.</summary>
        /// <param name="number">0 for less, 1 for more.</param>
        public void Hold(string help, int number)
        {
            Controls<HeldButton>(help).ElementAt(number).Step();
            Show();
        }

        /// <summary>Drags a slider so far from its left end.</summary>
        public void Drag(string help, float to)
        {
            Controls<Slider>(help).Single().value = to;
            Show();
        }

        /// <summary>Types into a box, and leaves it.</summary>
        public void Type(string help, string text)
        {
            InputField field = Controls<InputField>(help).Single();
            field.text = text;
            field.onEndEdit.Invoke(text);
            Show();
        }

        /// <summary>The controls that can be seen and say this.</summary>
        public IEnumerable<T> Controls<T>(string help)
            where T : Component =>
            parent.GetComponentsInChildren<HoverHint>()
                .Where(hint => hint.Text()?.StartsWith(help, StringComparison.Ordinal) == true)
                .Select(hint => hint.GetComponent<T>()).Where(control => control != null);

        /// <summary>Whether a text can be seen.</summary>
        public bool Says(string text) => parent.GetComponentsInChildren<Text>().Any(one => one.text == text);

        public void Wait()
        {
            Stopwatch waited = Stopwatch.StartNew();
            while (Game.IsLoading)
            {
                Assert.That(waited.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
                Game.Frame(new FrameInput(0f));
                Thread.Sleep(1);
            }
        }

        private void Show() => Screen.Step(null, 0f);

        private static MadeUpTables Tables()
        {
            var tables = new MadeUpTables();
            tables.All[MadeUpData.TABLE] = new MadeUpData().AttributeTable;
            var bugs = new MadeUpBugs();
            foreach ((string name, byte[] table) in bugs.Tables.Select(one => (one.Key, one.Value)))
            {
                tables.All[name] = table;
            }

            for (int kind = 0; kind < Bug.KINDS; kind++)
            {
                tables.Texts["BugName" + kind] = bugs.Text("BugName" + kind);
                tables.Texts["BugCode" + kind] = bugs.Text("BugCode" + kind);
            }

            return tables;
        }
    }
}

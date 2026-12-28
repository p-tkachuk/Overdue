using System.Linq;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Screens;
using Overdue.Shops;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// The page of the goals with everything around it made up. "Find a key" is a goal of Sunder and has parts, "Eat"
    /// one of Krapton, and "Live" one of no area in particular. The files with information say their own names.
    /// </summary>
    internal sealed class GoalsStage
    {
        private const string FOLDER = "gameflow/fatima/glossary";

        public GoalsStage()
        {
            Page = new GoalsPage(Painter, Painter, new PageTexts(), Machine, Files, Quests, Quests);
            foreach (string end in new[]
            {
                "0", "_anox", "_ss", "_sunder", "_demo", "_hive", "_heph", "_krapton", "_whit", "_comm", "_doren",
                "_tensil", "_ballotine", "_limbus",
            })
            {
                Tell(end, "about " + end + ".");
            }
        }

        public PagePainter Painter { get; } = new PagePainter();

        public PageMachine Machine { get; } = new PageMachine();

        public PageFiles Files { get; } = new PageFiles();

        public PageQuests Quests { get; } = new PageQuests();

        public PageDesk Desk { get; } = new PageDesk();

        public IMenuPage Page { get; }

        public PageBoard Board => Desk.Board;

        public TextBox Goals => (TextBox)Board.At(220, 50);

        public TextBox Information => (TextBox)Board.At(220, 280);

        public ListBox Areas => (ListBox)Board.At(56, 254);

        public PushButton Button => (PushButton)Board.At(218, 34);

        /// <summary>The names in the list of the areas.</summary>
        public string[] Rows => Areas.Rows.Select(row => string.Join("|", row.Cells)).ToArray();

        /// <summary>The help of both boxes, the picture of the button and its help.</summary>
        public string Looks =>
            $"{Goals.Help} {Information.Help} {Button.Picture?.Split('/').Last()} {Button.Help}";

        /// <summary>Puts a file with information there, by the end of its name.</summary>
        public void Tell(string end, string text) =>
            Files.All[FOLDER + end + ".txt"] = text.Select(letter => (byte)letter).ToArray();

        /// <summary>The party was given a quest whose record says this area.</summary>
        public Quest Give(string name, string area)
        {
            var quest = new Quest(name);
            Desk.Story.Quests.All.Add(quest);
            Quests.Record(name, area);
            return quest;
        }

        /// <summary>The goals that the class tells of. The quests in the records are of the same areas.</summary>
        /// <returns>The stage itself.</returns>
        public GoalsStage Fill()
        {
            Quests.Listed.Add((null, Of("Live")));
            Quests.Listed.Add(("Sunder", Of("Find a key", Of("Ask Bo", Of("Find Bo"), Of("Wake Bo")), Of("Dig"))));
            Quests.Listed.Add(("Krapton", Of("Eat", Of("Cook"))));
            Give("key", "Sunder");
            Give("eat", "Krapton");
            return this;
        }

        /// <summary>The menu opens and shows the page.</summary>
        /// <returns>The stage itself.</returns>
        public GoalsStage Open(int item = 0)
        {
            Page.Open(Desk);
            Page.Show(item);
            Page.Frame();
            return this;
        }

        /// <summary>The menu closes and opens again.</summary>
        public void OpenAgain()
        {
            Page.Hide();
            Open();
        }

        /// <summary>The player chooses a row of the list by its number, as with a click.</summary>
        public void Choose(int row)
        {
            Areas.Chosen = row;
            Areas.HasChosen();
        }

        /// <summary>What was heard as the player pointed at a row of the list, below 0 for none.</summary>
        public string HeardOver(int row)
        {
            Areas.PointedAt = row;
            Page.Frame();
            return Machine.Heard();
        }

        private static Goal Of(string text, params Goal[] parts) => new Goal(text.ToLowerInvariant(), text, parts);
    }
}
